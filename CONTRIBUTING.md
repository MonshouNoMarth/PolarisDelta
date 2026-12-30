# Colaborar con Polaris Delta

Gracias por tu interés. El proyecto es software libre bajo la [AGPL-3.0](LICENSE-AGPL): al enviar un cambio aceptas
que se publique bajo esa misma licencia.

## Avisar de un error

Abre una [incidencia](https://github.com/MonshouNoMarth/PolarisDelta/issues) con:

- la versión (botón **Acerca de**) y tu sistema operativo;
- qué hiciste, qué esperabas y qué salió;
- si es una posición o una fecha que no coincide, el instante en UTC, el lugar, el zodiaco (y la ayanamsa), el sistema
  de casas y el valor que da la fuente con la que comparas.

**No adjuntes datos de nacimiento de personas reales** ni tu fichero `CNatales.db`: usa una fecha inventada que
reproduzca el problema. Los fallos de seguridad no van en una incidencia: mira [SECURITY.md](SECURITY.md).

## Proponer un cambio

1. Lee [CLAUDE.md](CLAUDE.md): reúne las reglas de arquitectura, precisión y rendimiento del proyecto, y valen igual
   para personas que para asistentes. [PROGRESS.md](PROGRESS.md) cuenta el estado y las limitaciones conocidas.
2. Trabaja en una rama y abre un *pull request* por bloque funcional. Documentación y mensajes de commit en español;
   identificadores de código en inglés.
3. Antes de enviarlo:
   - `dotnet test tests/PolarisDelta.Core.Tests` debe pasar entero.
   - Un cambio de cálculo se contrasta con Swiss Ephemeris al segundo de arco (test o tabla en el PR) y se pasa
     `tools/DiffFuzz/run.sh`.
   - Un cambio en el dibujo o en el bucle por frame se comprueba con `godot --headless --path . -- --verify-gc`
     (0 B por frame en todos los tramos).
   - Si cambia la interfaz, actualiza `docs/MANUAL.md` y sus capturas.
4. Toda dependencia o dato nuevo debe ser compatible con la AGPL-3.0 y quedar anotado en el apartado «Licencia» del
   README y en la ventana **Acerca de**. Un binario nuevo se anota en `SHA256SUMS` con su procedencia.

El enfoque del programa es matemático y geométrico: muestra datos y no redacta interpretaciones. Las propuestas de
textos interpretativos quedan fuera de su alcance.
