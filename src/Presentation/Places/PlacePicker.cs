using System;
using Godot;
using PolarisDelta.Core.Geo;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Places;

/// <summary>
/// Desplegable con búsqueda sobre el <see cref="PlaceCatalog"/>: se escribe en el campo y aparece la lista de
/// coincidencias (sin acentos ni mayúsculas; «ciudad, país» filtra por país). Flechas para moverse, Intro para
/// elegir, Esc para cerrar. Modo <see cref="PlacePickerMode.City"/> (núcleos de población) o
/// <see cref="PlacePickerMode.Country"/> (países).
/// </summary>
/// <remarks>
/// La lista es un panel de nivel superior dentro de la misma ventana (no un <c>Popup</c>) para que el campo de
/// texto conserve el foco mientras se escribe. Solo trabaja en acciones del usuario: no tiene bucle por frame.
/// La búsqueda devuelve todas las coincidencias, pero las filas del <c>ItemList</c> se crean por páginas de
/// <see cref="PageSize"/> al desplazarse: una consulta de una letra coincide con decenas de miles de núcleos y
/// crearlas todas bloqueaba la interfaz en cada tecla.
/// </remarks>
public partial class PlacePicker : LineEdit
{
    private const int VisibleRows = 12;
    private const int PageSize = 200;

    // Tope de resultados por búsqueda: con el catálogo completo (5,2 millones) un búfer del tamaño del catálogo
    // costaría ~21 MB por selector. Search ya devuelve primero los más relevantes y poblados.
    private const int MaxResults = 100_000;

    private int[] _results = [];
    private int _resultCount;
    private int _loadedRows;
    private PanelContainer _dropdown = null!;
    private ItemList _list = null!;
    private PlaceCatalog? _catalog;
    private string _committedText = string.Empty;

    /// <summary>Ciudad elegida: índice en el catálogo.</summary>
    public event Action<int>? PlaceChosen;

    /// <summary>País elegido: índice en <see cref="PlaceCatalog.Countries"/>.</summary>
    public event Action<int>? CountryChosen;

    [Export] public PlacePickerMode Mode { get; set; } = PlacePickerMode.City;

    public override void _Ready()
    {
        PlaceholderText = Mode == PlacePickerMode.City ? "Buscar ciudad (p. ej. «sevilla» o «valencia, ve»)"
            : "Buscar país";
        ClearButtonEnabled = true;
        SelectAllOnFocus = true;

        _list = new ItemList
        {
            FocusMode = FocusModeEnum.None,
            AutoHeight = false,
            SelectMode = ItemList.SelectModeEnum.Single,
            AllowReselect = true,
        };
        _dropdown = new PanelContainer { TopLevel = true, Visible = false, ZIndex = 100 };
        _dropdown.AddChild(_list);
        AddChild(_dropdown);

        TextChanged += OnTextChanged;
        TextSubmitted += _ => ChooseHighlighted();
        FocusExited += () => CallDeferred(MethodName.CloseDropdown);
        _list.ItemClicked += (index, _, button) =>
        {
            if (button == (long)MouseButton.Left) Choose((int)index);
        };
        _list.GetVScrollBar().ValueChanged += OnListScrolled;
        Editable = false;
        TooltipText = "Cargando catálogo de lugares…";
    }

    /// <summary>Activa la búsqueda cuando el catálogo termina de cargarse.</summary>
    public void SetCatalog(PlaceCatalog catalog)
    {
        _catalog = catalog;
        // Al pasar al catálogo completo se conserva el búfer: los índices del principal no cambian, así que los
        // resultados abiertos siguen siendo válidos.
        int size = Math.Min(Math.Max(catalog.Count, catalog.Countries.Length), MaxResults);
        if (_results.Length < size) Array.Resize(ref _results, size);
        Editable = true;
        TooltipText = Mode == PlacePickerMode.City
            ? "GeoNames (CC BY 4.0): localidades pobladas. Escribe «localidad, país» para filtrar por país."
            : "País: se usan las coordenadas y la zona horaria de su capital.";
    }

    /// <summary>Muestra un valor ya elegido sin abrir la lista.</summary>
    public void ShowValue(string text)
    {
        _committedText = text;
        SetTextNoSearch(text);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key || !_dropdown.Visible) return;
        switch (key.Keycode)
        {
            case Key.Down:
                MoveHighlight(1);
                AcceptEvent();
                break;
            case Key.Up:
                MoveHighlight(-1);
                AcceptEvent();
                break;
            case Key.Pagedown:
                MoveHighlight(VisibleRows);
                AcceptEvent();
                break;
            case Key.Pageup:
                MoveHighlight(-VisibleRows);
                AcceptEvent();
                break;
            case Key.Escape:
                CloseDropdown();
                AcceptEvent();
                break;
        }
    }

    private void OnTextChanged(string text)
    {
        if (_catalog is null) return;
        _list.Clear();
        _loadedRows = 0;
        string query = text.Trim();
        _resultCount = Mode == PlacePickerMode.City
            ? query.Length == 0 ? 0 : _catalog.Search(query, _results)
            : _catalog.SearchCountries(query, _results);
        LoadRows(PageSize);

        if (_resultCount == 0)
        {
            CloseDropdown();
            return;
        }

        _list.Select(0);
        TooltipText = (_resultCount == _results.Length ? "Al menos " : "") + _resultCount.ToString("N0") + " resultados. Usa la rueda, las flechas o AvPág/RePág para recorrerlos.";
        OpenDropdown();
    }

    /// <summary>Crea hasta <paramref name="count"/> filas más de los resultados ya calculados.</summary>
    private void LoadRows(int count)
    {
        if (_catalog is null) return;
        int end = Math.Min(_resultCount, _loadedRows + count);
        for (int i = _loadedRows; i < end; i++)
        {
            if (Mode == PlacePickerMode.City)
            {
                ref readonly PlaceEntry p = ref _catalog[_results[i]];
                _list.AddItem(_catalog.Describe(_results[i]) + "   " + AstroText.Coordinates(p.Latitude, p.Longitude, 2));
                _list.SetItemTooltip(i, p.TimeZoneId + " · " + p.Population.ToString("N0") + " hab.");
            }
            else
            {
                CountryEntry c = _catalog.Countries[_results[i]];
                _list.AddItem(c.Name + "  (" + c.Code + ")");
            }
        }

        _loadedRows = end;
    }

    /// <summary>Al acercarse al final de las filas creadas, añade la página siguiente.</summary>
    private void OnListScrolled(double value)
    {
        if (_loadedRows >= _resultCount) return;
        ScrollBar bar = _list.GetVScrollBar();
        if (value + bar.Page >= bar.MaxValue - bar.Page) LoadRows(PageSize);
    }

    private void OpenDropdown()
    {
        float rowHeight = InstrumentTheme.Mono.GetHeight(GetThemeFontSize("font_size", "ItemList")) + 6;
        float height = Math.Min(_resultCount, VisibleRows) * rowHeight + 12;
        float width = Math.Max(Size.X, Mode == PlacePickerMode.City ? 520 : 320);
        Vector2 below = GlobalPosition + new Vector2(0, Size.Y + 2);
        Rect2 visible = GetViewportRect();
        if (below.Y + height > visible.End.Y) below.Y = GlobalPosition.Y - height - 2; // sin sitio debajo: arriba
        below.X = Math.Min(below.X, visible.End.X - width);
        _dropdown.Position = below;
        _dropdown.Size = new Vector2(width, height);
        _list.CustomMinimumSize = new Vector2(width - 2, height - 2);
        _dropdown.Visible = true;
    }

    private void CloseDropdown()
    {
        if (!IsInstanceValid(this)) return;
        _dropdown.Visible = false;
        if (!HasFocus() && Text != _committedText) SetTextNoSearch(_committedText);
    }

    private void MoveHighlight(int delta)
    {
        if (_resultCount == 0) return;
        int[] selected = _list.GetSelectedItems();
        int current = selected.Length > 0 ? selected[0] : 0;
        int next = Math.Clamp(current + delta, 0, _resultCount - 1);
        if (next >= _loadedRows) LoadRows(next - _loadedRows + PageSize);
        _list.Select(next);
        _list.EnsureCurrentIsVisible();
    }

    private void ChooseHighlighted()
    {
        if (!_dropdown.Visible || _resultCount == 0) return;
        int[] selected = _list.GetSelectedItems();
        Choose(selected.Length > 0 ? selected[0] : 0);
    }

    private void Choose(int row)
    {
        if (_catalog is null || row < 0 || row >= _loadedRows) return;
        int index = _results[row];
        _dropdown.Visible = false;
        if (Mode == PlacePickerMode.City)
        {
            ShowValue(_catalog.Describe(index));
            PlaceChosen?.Invoke(index);
        }
        else
        {
            ShowValue(_catalog.Countries[index].Name);
            CountryChosen?.Invoke(index);
        }
    }

    // Asignar Text desde código no emite text_changed en Godot 4: no relanza la búsqueda.
    private void SetTextNoSearch(string text)
    {
        Text = text;
        CaretColumn = text.Length;
    }
}
