# Qué se ha demostrado en ejecución real

Todo lo de esta página se ha ejecutado, no deducido leyendo el código. Fecha: 28-12-2026 (apartados 1, 2 y 3 repetidos el 30-12-2026 tras las dos últimas correcciones), Linux x86-64, .NET 10, Godot 4.8,
Swiss Ephemeris C 2.10.03 (código oficial de Astrodienst, tomado del paquete fuente de `pyswisseph` 2.10.3.2 con su SHA-256
comprobado). No se ha probado en Windows ni en macOS.

**Resultado:** antes de este trabajo no pasaba. Los 296 tests que había estaban en verde y, aun así, las entradas aleatorias
encontraron ocho fallos, uno de ellos de 176°. Están corregidos, cada uno con su test, y el mismo fuzzing ya no encuentra
ninguna diferencia por encima de la tolerancia.

## 1. Fallos encontrados y corregidos

| Fallo | Error que daba | Cuándo aparecía |
|---|---|---|
| Ayanamsa True Citra o True Revati después de pedir una estrella fija | 176° en silencio, o «star Spica not found» | Cambiar de ayanamsa tras abrir una carta natal o la vista Estrellas |
| Zodiaco J2000 en la rueda y la tabla | 449" en el Ascendente, 295" en latitud | Al elegir J2000, más cuanto más lejos del año 2000: el precálculo restaba un ángulo en vez de cambiar de eclíptica |
| Placidus en latitudes altas | 6" a 64°, 512" junto al círculo polar | Cúspides II, III, XI y XII: la biblioteca se detenía antes de converger |
| Horas civiles históricas | Hasta 28 s de hora (7' en el Ascendente) y algún cambio de hora mal situado | Zonas con desfases con segundos (Ámsterdam hasta 1937, Madrid antes de 1901) y transiciones antiguas |
| Constantes de ayanamsa de una versión anterior | De Luce 22", Aldebarán 15 Tau 1,8", el resto < 1" | Siempre |
| Signos enteros en J2000 | Cúspides que no caían en comienzo de signo | Siempre en J2000. La biblioteca en C hace lo mismo; aquí se sigue la definición del sistema |
| Ayanamsas basadas en estrellas al calcular solo casas | Según el orden de las llamadas | Calcular casas sin haber calculado antes posiciones en esa época |
| Alcabitius en el polo geográfico (cierre, 30-12-2026) | Cúspides II, III, V, VI, VIII, IX, XI y XII en NaN | Latitud exacta de ±90°, en algunos instantes: el coseno del semiarco se sale de [−1, 1] por redondeo y la biblioteca no lo acota, como sí hace C |
| Rueda, tabla y mapa cuando un planeta pasa por detrás del Sol (cierre, 30-12-2026) | Hasta 8,5" en longitud durante unas horas (Urano 1901, Neptuno 2002) | Conjunción con el Sol: Swiss Ephemeris aplica la desviación gravitatoria de la luz, que cambia 3,5" en horas, y el precálculo muestreaba cada 2 días. El cálculo directo (cartas fijas) siempre fue correcto |
| Instantes imposibles (NaN, infinito, 10³⁰⁰) | Devolvía NaN sin declarar error | No alcanzable desde la interfaz, que limita las fechas |

De los 22 tests nuevos que se pueden compilar contra el código anterior, 19 fallan en él y todos pasan ahora.

## 2. El núcleo frente a Swiss Ephemeris C

`tools/DiffFuzz` genera entradas al azar entre 1201 y 2399 (con más peso en 1900–2050 y en el cambio de fichero de 1800), las
mezcla sobre un único servicio, como en la aplicación, y compara cada resultado con un programa en C que no comparte código con
PolarisDelta. Pasada final, cuatro semillas, 172 896 consultas a C, **0 fallos**:

| Qué se compara | Casos | Diferencia máxima | Tolerancia |
|---|---:|---|---|
| Posiciones (15 cuerpos, geo y topocéntrico, tropical y 19 ayanamsas) | 32 000 | longitud 0,48", latitud 0,04", declinación 0,15" | 1" |
| Casas (10 sistemas, hasta los polos) | 24 000 | cúspides 0,01", ASC 0,009" | 1" |
| Ayanamsas | 4 000 | < 0,001" | 1" |
| Estrellas fijas | 3 200 | 0,18" | 1" |
| Tiempo sidéreo | 4 000 | < 0,001" | 1" |
| UTC a día juliano | 8 000 | < 0,001 s | 1 s (0,05 s en 1972–2027) |
| Calendario gregoriano y juliano | 32 000 | exacto al segundo | 0,5 s de redondeo |
| Aspectos (tipo, orbe, aplicativo o separativo) | 32 000 | idénticos | — |
| Carta completa de País y Ciudad (valores) | 20 400 | longitud 0,48", Fortuna 0,002"; mismas casas | 1" |
| Precálculo que dibuja la rueda | 4 608 | longitud 0,53", ASC 0,04" | 3" y 1" |
| Ciclos frente a un barrido por fuerza bruta (eventos) | 2 108 | mismos eventos; 0,004" | 1" |
| Eclipses | 320 | máximo 0,01 s, lugar 0,34 km | 1 s, 10 km |
| Línea central de los eclipses (puntos) | 320 | 1,08 km | 10 km |
| Astrocartografía (altura en la línea) | 4 000 | 1,13" | 2" |
| Espacio Local (altura) | 4 000 | 1,72" | 2" |
| Cuatro hilos a la vez frente a uno | 32 000 | 0,02" | 0,1" |
| Hora civil a UTC, frente a Python | 16 002 | idéntica al segundo | 0 s |

**Revoluciones (PR #37).** Dominio nuevo, `revoluciones`: tres de cada cuatro casos son una revolución solar completa
(`PersonalModule.SolarReturn`: carta natal al azar de 1201 a 2398, edad 0 a 120, tropical o cualquiera de las ayanamsas, en el
lugar natal o en otro) y el resto, un retorno de la Luna (`ReturnSearch`). La referencia es `swe_solcross_ut` o
`swe_mooncross_ut` y la carta de C en ese instante. Tres semillas, 36 000 consultas, **0 fallos**:

| Qué se compara | Casos | Diferencia máxima | Tolerancia |
|---|---:|---|---|
| Instante del retorno | 36 000 | 0,008 s | 0,02 s |
| Longitud del Sol o la Luna en ese instante | 36 000 | 0,00002" | 1" |
| Medio cielo | 36 000 | 0,12" | 1" |
| Ascendente (hasta 60° de latitud) | 30 553 | 0,40" | 1" |

El instante amplifica cualquier diferencia de longitud: un segundo de arco del Sol son 24 s, y de la Luna, 1,8 s. Los 8 ms
son de los retornos lunares (la Luna de SwissEphNet se aparta de la de C hasta 0,004"); en los solares la diferencia queda por
debajo de 1 ms. Por encima de 60° de latitud el Ascendente puede girar miles de segundos de arco por segundo de tiempo y no se
compara aquí (lo cubre el dominio de casas).

La primera pasada dio una diferencia de 0,07 s en un retorno de febrero de 1800, y **el desviado era C**: `swe_solcross_ut`
empezaba la búsqueda en el fichero `sepl_12` y la terminaba en `sepl_18`, y con los dos leídos su Sol se desplaza 0,003". La
aplicación, que reabre la efeméride al cambiar de bloque, coincide con C recién abierto. El oráculo afina ahora el resultado
con la biblioteca abierta en el bloque del retorno, y el caso queda fijado en `SolarReturnTests`
(`Return_just_after_the_1800_file_switch…`). Además, `sepl_18` declara DE431 y `sepl_12`, DE441: C toma la aceleración de
marea del primer fichero que lee, y en 1820 eso son 0,22 s de ΔT (3" en el Ascendente). La aplicación usa la de DE441 en
todo el rango, y la tabla de referencia de los tests y el oráculo también.

**Progresiones (PR #38).** Dominio nuevo, `progresiones`: una carta natal al azar de 1201 a 2270 (10 sistemas de casas,
tropical o cualquiera de las ayanamsas, cualquier latitud) y una edad de −2 a 125 años. La referencia calcula por su cuenta el
día progresado, el Sol y la Luna con `swe_calc_ut`, el medio cielo natal más el arco solar y las casas con `swe_houses_armc`.
Tres semillas, 36 000 consultas, **0 fallos**:

| Qué se compara | Casos | Diferencia máxima | Tolerancia |
|---|---:|---|---|
| Día progresado | 36 000 | 0 s | 0,0001 s |
| Sol y Luna progresados | 72 000 | 0,004" | 1" |
| Medio cielo | 36 000 | 0,0005" | 1" |
| Ascendente (todas las latitudes) | 36 000 | 0,13" | 1" |
| Cúspides I–XII | 432 000 | 0,13" | 1" |

Lo que encontró por el camino:

- **Un segundo de más el 16 de septiembre de 2033.** La carta progresada se calculaba pasando el día progresado a UTC y de
  vuelta a día juliano. Ese viaje no era exacto durante ocho horas de esa tarde: la ΔT que Swiss Ephemeris extrapola deja ahí
  de seguir los segundos intercalares y `swe_jdut1_to_utc` y `swe_utc_to_jd` discrepan en 1 s (0,54" en la Luna).
  `JulianDayUtToUtc` corrige ahora el resultado hasta que vuelve al mismo día juliano, y la carta progresada se calcula
  directamente en el día juliano. Fijado en `FuzzingRegressionTests.Progressed_day_does_not_go_through_the_calendar`. Afectaba
  también a una revolución solar que cayera en esas horas.
- **Medio cielo polar.** Dentro de los círculos polares, C devuelve en Regiomontano, Campano y Topocéntrico el punto opuesto al
  que culmina cuando este queda bajo el horizonte. Sumar el arco solar a ese valor daba una carta girada 180°. Ahora el arco se
  suma al meridiano real y el resultado se expresa con la convención de C (el ascendente, al este del meridiano), tanto en la
  carta exacta como en el bucle por frame.
- **El desviado era C, otra vez por 1800.** En la pasada completa, Plutón topocéntrico del 27 de enero de 1800 difería 0,63" y
  6·10⁻⁵ ua. La aplicación coincidía con C recién abierto: la consulta anterior del oráculo (Eris, seis horas después del cambio
  de fichero) había dejado leídos los dos ficheros. El oráculo reabre ahora la biblioteca también en la consulta siguiente a una
  cercana al cambio.

### Cierre (30-12-2026): las diferencias que quedaban

Las pasadas completas de PR #37 y #38 dejaron anotadas 10 diferencias que ya estaban en `master`: 9 con la semilla 2 (8 en
las cúspides de Alcabitius y 1 de 2,29" en la altura de la línea AC/DC de Neptuno) y 1 con la semilla 1 (altura de Júpiter en
Espacio Local, 2,8"). Eran dos fallos de la aplicación, ya corregidos:

- **Alcabitius en el polo.** Las 8 diferencias eran las ocho cúspides intermedias de un solo caso, a latitud −90° exactos, y
  no eran una diferencia sino NaN. El sistema divide en tres el semiarco diurno del Ascendente, cos SA = −tan φ · tan δ. En el
  polo la biblioteca aparta la latitud 10⁻¹⁰ grados, tan φ vale ~10¹¹ y δ ~10⁻¹⁰ grados: el producto solo se conoce con cuatro
  cifras y unas veces queda en 0,9999 y otras en 1,0001. Swiss Ephemeris 2.10 lo acota a ±1 (semiarco de 0° o 180°);
  SwissEphNet 2.8 no, y el arco coseno daba NaN. `EphemerisService` detecta el NaN y da las cúspides del caso acotado
  (`Alcabitius`), tanto con `swe_houses_ex` como con `swe_houses_armc`. La ayanamsa no intervenía: la semilla eligió Ushashashi.
  Doce semillas del dominio `casas` (360 000 cartas): 0 fallos.
- **La luz junto al Sol.** Las dos diferencias de altura venían del precálculo interpolado, no de la geometría del mapa. Cuando
  un planeta pasa por detrás del Sol, Swiss Ephemeris aplica la desviación gravitatoria de la luz: 1,75" hacia fuera en el
  limbo, que cambian de signo en las horas que tarda en cruzar el disco. Neptuno, el 30 de enero de 1839, pasa de 156"/día a
  −39"/día y vuelve en cinco horas. Con una muestra cada 2 días la curva interpolada se apartaba 3,8" ese día, y hasta 8,5" en
  otras conjunciones (Urano en 1901, Neptuno en 2002; Mercurio, 1,4"). Lo que la documentación atribuía a «saltos de los
  ficheros `.se1` entre segmentos» era esto mismo (los 0,24" de Neptuno en 1850: conjunción a 0,7° del Sol el 22 de febrero). `BodySeries` vuelve a muestrear cada 45 minutos
  los intervalos en los que el planeta está a menos de 2° del Sol (más lo que puede acercarse dentro del intervalo): error
  máximo medido en 56 ventanas de 120 días con conjunciones de los nueve cuerpos, 0,13" (geocéntrico y topocéntrico). Coste:
  unos 16 ms más por ventana de 120 días que contenga conjunciones, en el hilo de fondo; el bucle por frame sigue sin
  asignar. La Luna, el Sol, los nodos y Lilith no se afinan: no pasan por detrás del Sol o no llevan desviación.

Pasadas completas después de las dos correcciones: semillas 1, 2 y 3, 666 600 consultas a C, **0 fallos** (antes, 1 y 9 con las dos primeras).

También se corrigió el informe del propio fuzzing: un fallo cuyo error era NaN salía sin ejemplo («p. ej.» vacío).

Además, sin referencia externa: 800 instantes imposibles (siempre error declarado, y el cálculo siguiente sale bien), 16 000 ficheros de ajustes dañados (ninguna excepción), 16 000 tablas CSV y 1 600 cartas guardadas con texto arbitrario (ida y vuelta idéntica), 80 000 ángulos convertidos a ° ' " y 16 000 repartos de glifos sin solapes.

## 3. La aplicación en marcha

`tools/DiffFuzz/app.py` arranca la aplicación real en Godot en un instante al azar (Mundial o Ciudad, tropical o sideral), le
hace exportar su tabla a CSV y compara lo que el usuario ve con C: pasa por el precálculo interpolado y por la interfaz.
**208 arranques (semillas 1 y 2), 17 155 valores, 0 fallos** (30-12-2026, con las dos correcciones del cierre).

| Valor de la tabla | Error máximo |
|---|---:|
| Longitud | 0,48" |
| Latitud | 0,04" |
| Declinación | 0,11" |
| Signo y ° ' " tal como se leen (redondeo incluido) | 0,96" |
| Cúspides | 0,001" |
| Orbe de los aspectos | 0,48" |

También se comprueba el sentido (D/Rx) y, en Ciudad, la casa de cada cuerpo.

`--verify-gc`: **0 B por frame en los 18 tramos** (reproducción, arrastre, mapa, Ciclos, Eclipses, Estrellas, revoluciones solar y lunar y progresiones), sin frames en espera.

## 4. Memoria: ASan, UBSan y AFL++

PolarisDelta es C#: sus accesos a memoria los comprueba .NET, así que los sanitizadores se aplican a la referencia en C, que es de lo
que depende la comparación.

- **Un desbordamiento real en Swiss Ephemeris C 2.10.03** (`get_new_segment`, `sweph.c:4396`): reserva el búfer de coeficientes con
  el tamaño del primer fichero `.se1` y no lo amplía al pasar de `sepl_18` a `sepl_12` (escribe 984 bytes en 624). ASan lo señala en
  esa instrucción; sin él, el programa seguía o abortaba más tarde. La aplicación no lo sufre: usa la adaptación a .NET,
  donde sería una excepción y no memoria corrupta, y además reabre los ficheros en ese cambio.
- Corregida esa reserva en una copia, **14 240 consultas válidas de todos los dominios con ASan y UBSan: 0 avisos**.
- **AFL++** con los dos sanitizadores, con entradas arbitrarias: 10 minutos, 29 748 ejecuciones, ningún error de memoria ni bloqueo. Los 62 casos que guardó son números
  desmesurados (del orden de 10²⁵) convertidos a entero, que la biblioteca en C no valida; en la aplicación el mismo tipo de entrada da
  un error declarado (apartado 2). Es una pasada corta, no una campaña de días.

## 5. ¿Detectan los tests un fallo? Mutación

Stryker.NET cambia el código (un `<` por `<=`, un signo, una condición) y ejecuta los tests: si ninguno falla, el mutante sobrevive
y hay un hueco. Puntuación sobre los mutantes comprobables de cada parte:

| Parte de `src/Core` | Mutantes | Detectados antes de reforzar | Detectados ahora |
|---|---:|---:|---:|
| `Astro` (ángulos, aspectos, tiempo, zonas, calendario) | 447 | 80 % | **90 %** |
| `AstroMap`, `Layout`, `Modules` | 314 | 74 % | **84 %** |
| `Eclipses`, `Stars`, `Export` | 414 | 65 % | **74 %** |
| `Storage/SettingsFile` | 61 | sin medir | **77 %** |
| `Ephemeris` | 414 | sin medir | **58 %** |

«Antes» ya incluye los tests del fuzzing. Las cifras son un mínimo: para que cada mutante no tarde minutos quedan fuera los tests más
largos (catálogos, precálculo completo y, en `Ephemeris`, también Ciclos y Estrellas).

Lo que sobrevive, revisado uno a uno en `Astro` y en `AstroMap`, `Layout` y `Modules`, son sobre todo textos de mensajes de error y cambios
que no alteran el resultado (`<` por `<=` en un punto exacto). En `Ephemeris` la nota es baja por el código defensivo: la reapertura de
ficheros junto a 1800, los errores que la biblioteca no llega a dar y los valores iniciales. Ahí un cambio puede pasar inadvertido para los
tests; quien toque esa parte debe pasar además `tools/DiffFuzz/run.sh`.

La mutación destapó huecos con consecuencias, ya cubiertos: ningún test habría notado que la línea del descendente se dibujase en el lado
contrario ni que los tránsitos de una carta sideral se calculasen en tropical (el código estaba bien en los dos casos).

## 6. Lo que no se ha demostrado

- Windows y macOS.
- `Timeline`, `Cycles`, `Geo` y la base de datos de cartas no se han mutado (cada mutante tarda minutos); sí están cubiertos por los
  tests y, salvo `Geo`, por el fuzzing.
- La interfaz no se ha fuzzeado con clics ni teclas al azar; se ha comprobado su salida.
- Las horas civiles anteriores a 1970 valen lo que vale la base IANA, que es la mejor fuente pública pero no infalible.
- El cambio de fichero de 1800: Plutón salta 0,63" entre `sepl_12` y `sepl_18` (igual en C) y la rueda interpolada no puede
  seguir ese salto durante el intervalo que lo contiene. El cálculo directo coincide.
- La revolución lunar (30-12-2026) se ha comparado con `swe_mooncross_ut` en 30 cartas de referencia y en ~9 000 casos
  aleatorios (0 fallos, instante ≤ 0,008 s) y su interfaz se ha probado con clics reales; no se ha mutado.

## 7. Repetirlo

```bash
tools/DiffFuzz/run.sh 1 0.25                  # núcleo frente a C: semilla y escala
SANITIZE=1 tools/DiffFuzz/run.sh 1 0.05       # lo mismo con ASan y UBSan en la referencia
tools/DiffFuzz/afl.sh 600                     # AFL++, 10 minutos
GODOT=/ruta/godot python3 tools/DiffFuzz/app.py 80   # la aplicación en marcha
tools/mutation.sh "**/Astro/*.cs"             # mutación de una carpeta
```

Una muestra fija de las comparaciones (1 674 consultas y 600 horas civiles) está en la suite normal: `dotnet test`.
