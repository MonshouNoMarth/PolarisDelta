# Manual de uso de Polaris Delta

Este manual explica cómo manejar el programa desde cero. No hace falta saber programar. Para instalarlo, sigue los pasos
del [README](../README.md#instalación): hay paquetes para Windows, macOS y Linux.

**Contenido**

1. [La ventana](#la-ventana)
2. [Tu primera carta natal](#tu-primera-carta-natal)
3. [Cómo leer la rueda](#cómo-leer-la-rueda)
4. [Cómo leer la tabla](#cómo-leer-la-tabla)
5. [Resaltar un planeta](#resaltar-un-planeta)
6. [Mover el tiempo](#mover-el-tiempo)
7. [Los siete módulos](#los-siete-módulos)
8. [Vista Ciclos](#vista-ciclos)
9. [Vista Eclipses](#vista-eclipses)
10. [Vista Mapa](#vista-mapa)
11. [Vista Estrellas](#vista-estrellas)
12. [Zodiaco, casas y tema](#zodiaco-casas-y-tema)
13. [Exportar](#exportar)
14. [Atajos de teclado y ratón](#atajos-de-teclado-y-ratón)
15. [Tus datos y copias de seguridad](#tus-datos-y-copias-de-seguridad)
16. [Problemas frecuentes](#problemas-frecuentes)
17. [Símbolos y glosario](#símbolos-y-glosario)
18. [Acerca de y licencia](#acerca-de-y-licencia)

## La ventana

![Partes de la ventana](img/00-partes.png)

| N.º | Zona | Qué hace |
|---|---|---|
| 1 | Módulos | Elige qué cielo quieres ver: Mundial, País, Ciudad, Natal, Tránsitos, Revoluciones (solar y lunar) o Progresiones |
| 2 | Cálculo | Zodiaco tropical o sideral, ayanamsa y sistema de casas |
| 3 | Tema, Exportar y Acerca de | Colores de la ventana, guardar como imagen o tabla, y licencia y fuentes |
| 4 | Contexto y vista | Lugar o carta del módulo, y qué se muestra a la derecha: Carta, Ciclos, Eclipses, Mapa o Estrellas |
| 5 | Rueda | La carta dibujada |
| 6 | Panel derecho | Los datos en cifras, o la vista elegida |
| 7 | Mensajes | Qué se está calculando y los avisos de error (en rojo) |
| 8 | Tiempo | Fecha mostrada y controles para moverla |

Deja el ratón quieto sobre casi cualquier botón y aparecerá una explicación con su atajo de teclado. La separación entre
la rueda y el panel derecho se puede arrastrar.

Si en la línea de mensajes aparece «No calculado: Eris…», falta el fichero `ephe/ast136/s136199.se1`: copia de nuevo la
carpeta `ephe` completa, con sus subcarpetas. No afecta a ningún otro cuerpo.

## Tu primera carta natal

1. Pulsa **Natal**. La primera vez verás una carta de ejemplo que no está guardada.
2. Pulsa **Nueva** y rellena el formulario:

![Formulario de carta natal](img/07-carta-nueva.png)

| Campo | Qué escribir |
|---|---|
| Nombre | El que quieras para reconocer la carta |
| Fecha | `1990-06-15` (año-mes-día) o `15/06/1990` |
| Calendario | Déjalo sin marcar salvo que la fecha esté en calendario juliano (documentos anteriores a la reforma gregoriana). Con él marcado, la fecha se escribe solo como `AAAA-MM-DD` |
| Hora civil | La hora del reloj en el lugar de nacimiento: `14:30` o `14:30:15`. No la conviertas a UTC |
| Ciudad · país | Escribe el nombre y elige de la lista. Rellena sola las coordenadas y la zona horaria |
| Latitud y longitud | Solo si quieres corregirlas. Grados decimales: norte y este positivos, sur y oeste negativos |
| Altitud (m) | Opcional; `0` si no la sabes |
| Zona IANA | La rellena la ciudad (`Europe/Madrid`). Escribe `LMT` para usar la hora local media, propia de épocas sin hora oficial |

3. Comprueba la línea inferior: muestra la hora convertida a **UTC** con el desfase que regía ese día, incluido el
   horario de verano histórico. Si falta algún dato, ahí mismo dice cuál.
4. Pulsa **Guardar**. La carta aparece en la rueda y queda en la lista **Carta** para otras veces.

**Si la hora se repite.** Cuando los relojes se atrasan en otoño, una hora ocurre dos veces. Si naciste en ella aparece
un campo más, **Hora repetida**: elige horario de verano (la primera vez) o estándar (la segunda).

**Editar** abre la carta elegida para corregirla. **Eliminar** la borra tras pedir confirmación, y no se puede deshacer.

### Buscar una ciudad

![Búsqueda de una ciudad](img/08-buscar-ciudad.png)

- No importan las mayúsculas ni los acentos: `malaga` encuentra Málaga.
- Añade una coma y el país para afinar: `valencia, venezuela` o `valencia, ve`.
- Recorre la lista con las flechas, `Re Pág` y `Av Pág` o la rueda del ratón. Elige con `Intro` o con un clic.
- `Esc` cierra la lista sin cambiar nada.

El catálogo tiene más de 5 millones de localidades. Las que tienen población registrada están disponibles casi al
momento; las aldeas más pequeñas aparecen unos segundos después de abrir el programa. Muchas ciudades figuran con su nombre
local o inglés («Rome · Italia»), aunque se encuentren también por el español.

## Cómo leer la rueda

![Carta natal](img/04-natal.png)

De fuera hacia dentro:

- **Anillo de signos**, con una escala graduada de grado en grado.
- **Planetas**, cada uno con sus grados y minutos dentro del signo. La marca junto a la escala señala la posición exacta;
  si varios están muy juntos, los símbolos se separan y una línea fina los une a su marca.
- **Números 1 a 12**: las casas.
- **Líneas del centro**: los aspectos.

El **ascendente (AC)** queda siempre a la izquierda y el **medio cielo (MC)**, en la parte superior. En Mundial no hay casas y
a la izquierda está 0° de Aries.

| Lo que ves | Significado |
|---|---|
| Símbolo ámbar con ℞ | Planeta retrógrado |
| Línea roja | Cuadratura u oposición |
| Línea azul | Trígono o sextil |
| Punto en el borde del círculo central | Conjunción |
| Línea continua | Aspecto aplicativo: se está acercando a ser exacto |
| Línea discontinua | Aspecto separativo: ya se está alejando |
| Línea más gruesa e intensa | Aspecto más cercano a ser exacto |
| ⊗ | Parte de la Fortuna |

**Rueda doble.** En Tránsitos, y en País con una carta fundacional, hay dos anillos de planetas: dentro, la carta fija;
fuera y en azul, el cielo de la fecha mostrada. Las casas son las de la carta fija y las líneas unen cada tránsito con el
punto natal que toca. Los retrógrados siguen en ámbar en los dos anillos.

## Cómo leer la tabla

La cabecera muestra la fecha en tiempo universal (UT), el día juliano (JD), el zodiaco y la hora local del lugar.

**Posiciones**

| Columna | Significado |
|---|---|
| Signo ° ' " | Posición dentro del signo |
| Casa | Casa que ocupa (I a XII); vacía en Mundial |
| Long.360° | Longitud eclíptica completa, de 0° a 360° |
| Latitud | Distancia a la eclíptica (+ norte, − sur) |
| Declin. | Declinación: distancia al ecuador celeste |
| Vel.°/día | Grados que avanza al día; negativa si retrocede |
| Mv | `D` directo, `Rx` retrógrado |
| Dig | Dignidad: `Dom` domicilio, `Exa` exaltación, `Det` detrimento, `Caí` caída |
| Sol | `Caz` cazimi (a 17' o menos del Sol), `Cmb` combusto (a 8°30' o menos). Solo la Luna y de Mercurio a Saturno |

En una rueda doble la tabla lista los planetas **en tránsito**, situados en las casas de la carta fija.

**Cúspides.** Comienzo de cada casa, el Vértex y el ARMC (ascensión recta del medio cielo).

**Estrellas** (solo en Natal). Las cuatro Estrellas Reales de Persia, con la letra del punto cardinal que se les atribuía
(E, N, O, S), y al lado Algol y Spica. Si alguna está a 1° o menos de un planeta, aparece ☌ con el planeta y la distancia.

**Aspectos.** Los dos cuerpos, la distancia a la exactitud y si es aplicativo o separativo. Van de menor a mayor orbe. Si no
caben, la última casilla dice cuántos faltan («+12 con más orbe»): resalta un planeta para ver todos los suyos.

Orbes máximos: conjunción y oposición 8°, cuadratura y trígono 7°, sextil 5°. Son fijos. Participan los planetas del Sol a
Plutón y el Nodo Norte verdadero; el nodo medio, Lilith y Eris se muestran sin aspectos.

## Resaltar un planeta

![Saturno fijado en Tránsitos](img/06-planeta-fijado.png)

- **Pasa el ratón** por un planeta, en la rueda o en su fila de la tabla: se resalta en los dos sitios, sus aspectos quedan
  intensos y los demás se atenúan. La lista de aspectos muestra solo los suyos.
- **Haz clic** para dejarlo fijado y poder mover el tiempo sin perderlo.
- **Suéltalo** con otro clic encima, un clic en una zona vacía o `Esc`.

En la rueda doble puedes señalar también los planetas del anillo interior; los aspectos listados son entonces los que
recibe ese punto natal. Con el ratón quieto sobre un símbolo de la rueda aparece su nombre y su posición.

## Mover el tiempo

La barra inferior funciona en todos los módulos menos en Natal, donde la fecha es la del nacimiento.

| Control | Qué hace |
|---|---|
| **Ahora** | Vuelve al momento actual |
| **−1 d, −1 h, +1 h, +1 d** | Saltos de un día o una hora |
| **▶ y ◀** | Reproducen hacia delante o hacia atrás; el botón en marcha se convierte en pausa |
| Velocidad | Siete, de 1 minuto a 30 días por segundo |
| Deslizador | Arrástralo para recorrer 30 días antes y después |
| Fecha e **Ir** | Escribe una fecha y pulsa `Intro` o **Ir** |

La fecha se puede escribir como `2026-12-22 13:00`, `2026-12-22`, `22/12/2026 13:00` o `22/12/2026`. **Es la hora local del
lugar del módulo**: la de la capital, la ciudad o la carta natal, y UTC en Mundial. Vale cualquier fecha entre principios
de 1201 y finales de 2399, siempre en calendario gregoriano.

También puedes usar la **rueda del ratón sobre la carta** (una hora por paso) y el [teclado](#atajos-de-teclado-y-ratón).

## Los siete módulos

### Mundial

![Mundial](img/01-mundial.png)

El cielo visto desde el centro de la Tierra, igual para todo el planeta. No tiene lugar ni casas. Vistas: Carta,
[Ciclos](#vista-ciclos), [Eclipses](#vista-eclipses) y [Estrellas](#vista-estrellas).

### País

![País con una carta fundacional](img/02-pais-fundacion.png)

Elige el país en el buscador. En **Fundación** hay dos posibilidades:

- **— cielo actual en la capital**: el cielo de la fecha mostrada con las casas de la capital.
- **Una carta fundacional**: rueda doble con esa fecha dentro y los tránsitos fuera. Se activa además la vista
  [Ciclos](#vista-ciclos).

Hay 44 cartas de 41 países, con la fecha de un documento oficial. **La hora no consta**, así que se usa el mediodía de la
hora local media: toma las casas, el ascendente, el medio cielo y la Luna solo como orientación. Si conoces una hora
documentada, crea la carta en Natal con esos datos y úsala en Tránsitos. Los demás países muestran «Sin cartas en la
biblioteca».

### Ciudad

![Ciudad](img/03-ciudad.png)

El cielo visto desde un punto concreto de la superficie, no desde el centro de la Tierra. La diferencia se nota sobre todo
en la Luna, hasta alrededor de 1°. Busca la localidad por su nombre o elígela en la [vista Mapa](#vista-mapa).

### Natal

La carta de nacimiento elegida en la lista **Carta**. Cómo crearla:
[Tu primera carta natal](#tu-primera-carta-natal).

### Tránsitos

El cielo de la fecha mostrada sobre la carta natal elegida. Para saber **cuándo** será exacto un tránsito, usa la vista
Ciclos.

### Revoluciones: solar y lunar

![Revolución solar](img/20-revolucion-solar.png)

El botón **Revoluc.** abre las dos revoluciones. **Sol** y **Luna**, a la izquierda de la segunda fila, eligen cuál.

**Revolución solar.** La carta del instante en que el Sol vuelve a ocupar exactamente la longitud que tenía al nacer. Ocurre una vez al año,
cerca del cumpleaños (el mismo día, el anterior o el siguiente), y el programa lo busca al segundo. Es una carta fija, como
la natal: los controles de tiempo quedan apagados.

- **Año**: escribe el año y pulsa `Intro`, o usa `◀` y `▶` para pasar de un cumpleaños al siguiente. El título de la tabla
  da la fecha y la hora local del retorno, y la línea de mensajes, la hora UTC y el número de la revolución (la edad que se
  cumple).
- **Relocalizada**: levanta la carta en otra ciudad, que eliges en el buscador que aparece al activarlo. El instante es el
  mismo en todo el mundo; cambian las casas, el ascendente y el medio cielo. Sin activar, se usa el lugar de nacimiento.
- **Sobre natal**: rueda doble con la natal dentro y la revolución fuera. Las casas pasan a ser las natales y los aspectos,
  los de la revolución a la natal (el primero siempre es Sol conjunción Sol, con orbe 0).

![Revolución solar sobre la natal](img/21-revolucion-sobre-natal.png)

Con el zodiaco **sideral** el retorno es otro: el Sol vuelve a la misma posición respecto de las estrellas, y eso ocurre
unos 20 minutos más tarde por cada año de edad (a los 36 años, medio día después). No es un error: son dos definiciones
distintas, y cada una va con su zodiaco. El sistema de casas es el elegido en la barra superior. Para crear o editar
cartas, vuelve a Natal.

**Revolución lunar.** Lo mismo con la Luna, que vuelve a su longitud natal cada 27,3 días (entre 26,8 y 27,9): unas trece
cartas al año, que se leen como el mes que empieza.

![Revolución lunar](img/23-revolucion-lunar.png)

- Al pulsar **Luna** se muestra la revolución en curso en la fecha que tenías en pantalla.
- **Fecha**: `◀` y `▶` pasan a la revolución anterior y a la siguiente. Si escribes una fecha (`AAAA-MM-DD`) y pulsas
  `Intro`, se muestra la revolución en curso ese día, es decir, la última que empezó antes de que acabara. El recuadro
  enseña siempre la fecha de la que se está viendo.
- El título da el número de la revolución (las vueltas que la Luna ha dado desde el nacimiento) y su hora local.
- **Relocalizada** y **Sobre natal** funcionan igual; sobre la natal, el primer aspecto es Luna conjunción Luna con orbe 0.
- Con el zodiaco sideral el instante se retrasa unos 7 segundos por cada vuelta (hora y media a los 60 años).

### Progresiones

![Progresiones secundarias](img/22-progresiones.png)

Las **progresiones secundarias** hacen corresponder cada día posterior al nacimiento con un año de vida: el cielo de 30 días
después de nacer es la carta progresada de los 30 años. Es una rueda doble, como Tránsitos, con la natal dentro y el cielo
progresado fuera.

- **La fecha que eliges es la real.** Los controles de tiempo funcionan igual que en Tránsitos, pero la rueda exterior avanza
  365 veces más despacio: un año de tu fecha mueve el cielo progresado un día (el Sol, alrededor de 1°; la Luna, unos 13°).
  Para verlo moverse, usa las velocidades de 30 días/s o 1 año/s.
- La cabecera de la tabla da la fecha real y, en azul, el **día progresado**: el instante del cielo que se está mostrando.
- **AC y MC progresados** aparecen en el borde de la rueda y al final de la tabla de posiciones. El medio cielo avanza lo
  mismo que el Sol progresado (*arco solar en longitud*) y el ascendente es el que corresponde a ese medio cielo en la
  latitud de nacimiento.
- Las casas y cúspides son las natales, y los aspectos, los del cielo progresado a la natal.
- La equivalencia usada es un día por año trópico (365,24219 días). Otros programas usan variantes (arco solar en
  ascensión recta, casas por la hora sidérea diaria) que dan ángulos algo distintos; las posiciones de los planetas son las
  mismas en todas.

La vista [Estrellas](#vista-estrellas) lista aquí las estrellas del día progresado. Sirve para fechas entre cuatro años
antes del nacimiento y 160 después.

## Vista Ciclos

Busca las fechas exactas en que se forman los aspectos dentro de un periodo. Está en Mundial, en Tránsitos y en País con una
carta fundacional.

![Ciclos en Tránsitos](img/10-ciclos-transitos.png)

1. Marca los planetas **en tránsito** y los puntos **natales**, incluidos `AC` y `MC`. **Todos** y **Ninguno** ahorran clics.
   En País no hay `AC` ni `MC`, porque la hora no se conoce.
2. Marca los **aspectos**.
3. Escribe el periodo en **Desde** y **Hasta**. Admite un máximo de 200 años.
4. Pulsa **Buscar**. Mientras busca, el mismo botón sirve para cancelar.
5. Haz clic en una fila, o en un punto del mapa inferior, y la rueda saltará a ese instante.

Opciones:

- **+ entre sí** añade los aspectos de los planetas en tránsito entre ellos.
- **Est. 1°, 2° o 3°** incluye las veces en que un planeta se detiene cerca del aspecto sin llegar a formarlo.

| Columna | Significado |
|---|---|
| Fecha / hora UT | Instante exacto, en tiempo universal |
| Tráns., Asp., Ref. | Planeta que se mueve, aspecto con su ángulo de 0° a 360°, y punto que toca (`n` = natal) |
| Fase | `crec.` creciente, `meng.` menguante |
| Pas. | Pasada: `2/3` es la segunda de tres, por retrogradación. `est.` es una estación sin contacto exacto |
| Tránsito, Mv, Referencia | Posición de ambos y si el planeta va directo o retrógrado |
| Vel.°/d | Velocidad del planeta. En una estación, la distancia que le faltó para ser exacto |

En el **mapa de eventos** cada fila es una pareja y el tiempo va de izquierda a derecha. Los puntos unidos son pasadas del
mismo tránsito y los círculos huecos, estaciones. La línea discontinua marca la fecha de la rueda.

### Ciclos en Mundial

![Ciclos en Mundial](img/09-ciclos-mundial.png)

Compara los planetas entre sí. Las **preselecciones** marcan todo y buscan con un solo clic:

| Botón | Busca |
|---|---|
| Gran conj. | Conjunciones de Júpiter y Saturno, cada 20 años aproximadamente |
| Lentos | Conjunciones, cuadraturas y oposiciones de Júpiter a Plutón |
| Transpers. | Todos los aspectos entre Urano, Neptuno y Plutón |
| Marte–Plutón | Conjunciones y oposiciones de Marte a Plutón |
| Ingresiones | Sol en 0° de Aries, Cáncer, Libra y Capricornio (equinoccios y solsticios en el zodiaco tropical) |

El desplegable de **ingresiones** añade la entrada de cada planeta elegido en los signos cardinales o en los doce.

## Vista Eclipses

![Eclipses](img/11-eclipses.png)

En **Mundial → Eclipses**, elige solares, lunares o ambos, el periodo (máximo 200 años) y pulsa **Buscar**.

La tabla da el máximo en UT, el tipo, la magnitud, el Saros (serie/número dentro de ella), las posiciones del Sol y la Luna,
la latitud de la Luna (β) y, en los solares, el punto de la Tierra donde es máximo. En los eclipses penumbrales la magnitud
es la penumbral.

Haz clic en uno para llevar la rueda a su máximo y ver debajo las horas de cada fase. Con la tabla activa, `↑` y `↓` pasan
al anterior y al siguiente. Las horas son globales, no las de tu ciudad.

Para ver el recorrido de un eclipse solar, cambia después a **Ciudad → Mapa**: la fecha se conserva.

## Vista Mapa

![Mapa de astrocartografía](img/12-mapa.png)

En **Ciudad → Mapa**:

- **Clic**: elige la localidad más poblada cerca del puntero.
- **Rueda del ratón**, o **+** y **−**: ampliar y reducir, hasta 32 veces.
- **Arrastrar**: desplazar el mapa ampliado.
- **1:1**: ver el mundo entero.

Abajo a la izquierda se leen las coordenadas del puntero.

| Botón | Líneas |
|---|---|
| ☉ … ♇ | Mostrar u ocultar cada planeta |
| MC/IC | Azul. Lugares donde el planeta está en el medio cielo (MC) o en el fondo del cielo (IC, más tenue) |
| AC/DC | Ámbar. Lugares donde el planeta está saliendo (AC) o poniéndose (DC, más tenue) |
| EL | Violeta. Espacio Local: la dirección de cada planeta desde la ciudad. Empieza desactivado |
| Eclipse | Blanco. Línea central del eclipse solar, si hay uno a menos de 15 días de la fecha |

Con el mapa entero hay muchas líneas a la vez: desactiva planetas o amplía la zona. Las líneas se mueven con el tiempo.

![Eclipse del 12 de agosto de 2026](img/13-mapa-eclipse.png)

**Ejemplo: el eclipse total del 12 de agosto de 2026.** Elige Madrid, escribe `2026-08-12 20:28` en la fecha y pulsa
`Intro`. Abre el mapa y amplía España: el punto rojo es la sombra. Reproduce a 10 min/s para verla avanzar. De un eclipse
parcial solo se marca el lugar del máximo.

## Vista Estrellas

![Lista de estrellas fijas](img/14-estrellas.png)

Disponible en todos los módulos. Muestra 1 117 estrellas y objetos con su magnitud (cuanto menor, más brillante), posición y
conjunciones de 1° o menos.

- **Orden**: por longitud, magnitud o nombre.
- **☌ Solo conjunciones**: deja solo las que tocan un planeta de la carta.
- **Buscar**: por nombre (`Sirius`), designación (`α Tau`, `alTau`) o catálogo (`M31`).
- **Clic** en una fila: todos sus nombres y datos, debajo de la tabla.

En la rueda doble hay tres columnas de conjunciones:

| Columna | Compara |
|---|---|
| ☌ tráns | Las estrellas de la fecha mostrada con los planetas en tránsito |
| ☌ n.hoy | Las estrellas de la fecha mostrada con la carta natal |
| ☌ n.nac | Las estrellas del día del nacimiento con la carta natal |

Mientras el tiempo corre, las posiciones se quedan como estaban y se recalculan al parar; la tabla lo avisa en ámbar.

## Zodiaco, casas y tema

![La misma carta en sideral](img/15-sideral.png)

- **Tropical / Sideral** (tecla `T`). El tropical empieza en el equinoccio de primavera; el sideral se refiere a las
  estrellas. Cambia la rueda, la tabla y las búsquedas.
- **Ayanamsa** (la lista junto a «Sideral»): la distancia entre ambos zodiacos. Hay 19; la inicial es Lahiri. Solo tiene
  efecto en sideral, y su valor aparece en la cabecera de la tabla.
- **Casas**: Placidus, Koch, signos enteros, iguales, Regiomontanus, Campanus, Porfirio, topocéntrico, Alcabitius y Morinus.
  En Mundial está desactivado.
- **Tema** (lista desplegable): Oscuro, Claro (para sitios con mucha luz) o Noche.

| Claro | Noche |
|---|---|
| ![Tema claro](img/17-tema-claro.png) | ![Tema noche](img/18-tema-noche.png) |

El programa recuerda el tema, el país, la carta fundacional, la ciudad y la carta natal. El zodiaco, la ayanamsa y las casas
vuelven a Tropical, Lahiri y Placidus cada vez que se abre.

## Exportar

![Menú Exportar](img/16-exportar.png)

- **Imagen PNG de la ventana**: lo que ves, al tamaño de la ventana. Agrándala antes para tener más detalle.
- **Tabla CSV de la vista**: los datos de la vista abierta (carta, Ciclos, Eclipses o Estrellas) para una hoja de cálculo.
  En Mapa se exporta la carta de la ciudad.

Se abre en tu carpeta Documentos; después recuerda la última que elijas mientras el programa siga abierto.

El CSV separa las columnas con comas y usa punto decimal. Si en Excel en español sale todo en una columna, no lo abras con
doble clic: usa **Datos → Obtener datos → Desde el texto/CSV** e indica la coma como delimitador.

## Atajos de teclado y ratón

| Tecla | Acción |
|---|---|
| `1` `2` `3` `4` `5` `6` `7` | Mundial, País, Ciudad, Natal, Tránsitos, Revoluciones, Progresiones |
| `T` | Tropical o sideral |
| `Espacio` | Reproducir o pausar |
| `R` | Invertir el sentido de la reproducción |
| `+` `−` | Subir o bajar la velocidad |
| `←` `→` | Una hora atrás o adelante |
| `Mayús` + `←` `→` | Un día |
| `Ctrl` + `←` `→` | Un minuto |
| `Re Pág` `Av Pág` | 30 días atrás o adelante |
| `Inicio` | Momento actual |
| `Esc` | Soltar el planeta fijado |

| Ratón | Acción |
|---|---|
| Rueda sobre la carta | Una hora; con `Mayús`, un día; con `Ctrl`, un minuto. Hacia arriba avanza |
| Clic en un planeta | Fijarlo o soltarlo |
| Rueda sobre el mapa | Ampliar o reducir |
| Rueda sobre una tabla larga | Desplazarla |

Si estás escribiendo en un campo de texto, las teclas van a ese campo: **haz clic en la rueda** para recuperar los atajos.
Tras hacer clic en una tabla de Ciclos, Eclipses o Estrellas, `↑`, `↓`, `Re Pág` y `Av Pág` recorren sus filas.

## Tus datos y copias de seguridad

Todo se guarda en tu ordenador, en la carpeta `PolarisDelta` de tu usuario:

| Sistema | Carpeta |
|---|---|
| Windows | `C:\Users\TuNombre\PolarisDelta` |
| macOS | `/Users/tunombre/PolarisDelta` |
| Linux | `/home/tunombre/PolarisDelta` |

- `CNatales.db`: tus cartas natales. **Para hacer una copia de seguridad, cierra el programa y copia este fichero.** Para
  pasarlas a otro ordenador, ponlo en la misma carpeta de allí.
- `settings.cfg`: tema y últimas elecciones. Si lo borras, vuelven los valores iniciales.

Los ficheros no van cifrados. En macOS y Linux solo puede leerlos tu usuario; en Windows los protege la carpeta de tu perfil.
**No compartas `CNatales.db`**: contiene los datos de nacimiento de todas tus cartas. Tampoco publiques la imagen o el CSV de una
carta natal si no quieres que se deduzcan la fecha y la hora de nacimiento. Más detalles en [Seguridad](../SECURITY.md).

Actualizar o borrar la carpeta del programa no afecta a tus cartas.

## Problemas frecuentes

| Qué ocurre | Qué hacer |
|---|---|
| Windows dice «Windows protegió su PC» | El paquete no lleva firma de pago. Pulsa **Más información → Ejecutar de todas formas** |
| macOS dice que no puede abrirlo o que no se puede verificar | Cierra el aviso, ve a **Ajustes del Sistema → Privacidad y seguridad** y pulsa **Abrir igualmente** (antes de macOS 15: botón derecho sobre la aplicación → **Abrir**) |
| «No se pudo inicializar Swiss Ephemeris» o no hay localidades ni mapa | Faltan las carpetas `ephe` o `data` junto al ejecutable: descomprime de nuevo el paquete entero y no saques el ejecutable de su carpeta |
| Godot no abre el proyecto o no compila | Comprueba que es Godot **4.8** en versión **.NET** y que está instalado el **SDK** de .NET 10. Reinicia Godot después de instalarlo |
| «Contiene vistas o disparadores» o «Datos no válidos en la carta» | `CNatales.db` está dañado o alguien lo ha modificado. Cierra el programa y recupera tu copia de seguridad |
| Los atajos no responden | El teclado está en un campo de texto: haz clic en la rueda |
| La barra de tiempo está gris | Estás en Natal, que tiene fecha fija. Usa Tránsitos |
| No puedo escribir en el buscador de lugares | El catálogo se está cargando; espera unos segundos |
| No aparece mi pueblo | Espera a que termine la carga completa (unos 10 segundos, según el equipo). Prueba también el nombre oficial o local |
| «Fecha no válida» | Escribe `AAAA-MM-DD HH:mm`, por ejemplo `2026-12-22 13:00` |
| «Fuera del rango de las efemérides instaladas» | Solo hay datos entre 1201 y 2399 |
| La posición no coincide con otro programa | Compara zodiaco, ayanamsa y hora UTC. En Ciudad las posiciones son topocéntricas y la Luna puede variar cerca de 1° |
| Las casas de mi carta no coinciden | Compara el sistema de casas, la hora UTC del formulario y las coordenadas |
| La rueda se queda parada al reproducir en Ciudad | A 30 días por segundo el cálculo puede no llegar a tiempo: baja la velocidad |
| Faltan símbolos o salen cuadrados | La letra y los símbolos van con el programa: cierra Godot, borra la carpeta `.godot` del proyecto y vuelve a abrirlo para que los importe. Los nombres de lugar en otras escrituras (árabe, tailandés…) sí dependen de las fuentes del sistema |

## Símbolos y glosario

| Planetas y puntos | | Signos | | Aspectos | |
|---|---|---|---|---|---|
| ☉ Sol | ♅ Urano | ♈︎ Aries | ♎︎ Libra | ☌ Conjunción | 0° |
| ☽ Luna | ♆ Neptuno | ♉︎ Tauro | ♏︎ Escorpio | ⚹ Sextil | 60° |
| ☿ Mercurio | ♇ Plutón | ♊︎ Géminis | ♐︎ Sagitario | □ Cuadratura | 90° |
| ♀ Venus | ☊ Nodo Norte | ♋︎ Cáncer | ♑︎ Capricornio | △ Trígono | 120° |
| ♂ Marte | ⚸ Lilith | ♌︎ Leo | ♒︎ Acuario | ☍ Oposición | 180° |
| ♃ Júpiter | ⊗ Fortuna | ♍︎ Virgo | ♓︎ Piscis | | |
| ♄ Saturno | ⯰ Eris | | | | |

- **AC / DC**: ascendente y descendente, donde la eclíptica corta el horizonte al este y al oeste.
- **MC / IC**: medio cielo y fondo del cielo, donde la eclíptica corta el meridiano.
- **Ayanamsa**: ángulo entre el zodiaco tropical y el sideral.
- **Cúspide**: comienzo de una casa.
- **Día juliano (JD)**: cuenta continua de días que usa la astronomía.
- **Estación**: momento en que un planeta parece detenerse antes de cambiar de sentido.
- **Geocéntrico / topocéntrico**: visto desde el centro de la Tierra o desde un punto de su superficie.
- **Hora local media (LMT)**: la hora según la longitud del lugar, usada antes de las zonas horarias.
- **Ingresión**: entrada de un planeta en un signo.
- **Nodo Norte medio y verdadero**: el punto donde la órbita de la Luna cruza la eclíptica hacia el norte, promediado o
  instantáneo. Lilith media y osculadora se distinguen del mismo modo.
- **Orbe**: distancia entre un aspecto y su valor exacto.
- **Retrógrado**: movimiento aparente hacia atrás.
- **Saros**: serie de eclipses similares separados unos 18 años y 11 días.
- **UT / UTC**: hora de referencia mundial, sin zonas ni horario de verano.

## Acerca de y licencia

![Ventana Acerca de](img/19-acerca-de.png)

El botón **Acerca de**, arriba a la derecha, muestra la licencia del programa, el enlace a su código fuente y de dónde salen
los datos. Los enlaces se abren en el navegador. Las otras tres pestañas contienen los textos completos de las licencias.
Se cierra con **Cerrar** o `Esc`.

Polaris Delta es software libre bajo la [GNU AGPL versión 3](../LICENSE-AGPL) y se entrega sin ninguna garantía. Las
licencias de Swiss Ephemeris, GeoNames y el resto de componentes están en el [README](../README.md#licencia).
