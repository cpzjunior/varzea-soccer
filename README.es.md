| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# Varzea Soccer: Inglourious Ballers

Un juego de fútbol arcade lleno de payasadas, hecho con MonoGame (C#/.NET). Lleva a un equipo
de barrio del asado del domingo al título mundial, en cancha de tierra, con una vaca en el
medio y ningún árbitro a la vista.

Este es un **juego didáctico**, hecho con la skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): el
código está todo documentado, y [esta tabla](#aprende-del-código) muestra por dónde empezar.

## ¿Qué es la várzea?

La **várzea** es la tierra llana junto al río, la que se inunda cuando llueve. En canchas así,
hace más de cien años, creció el fútbol de barrio en Brasil, y el nombre quedó. Es lo que en
Argentina se llama *potrero* y en España se juega en el *descampado*: cancha de tierra, equipo
de amigos, domingo, asado y nadie responsable de nada.

## Características

- **Fútbol arcade:** pases, centros, cabezazos, tiros con potencia, barridas, enganches y
  amagues, con 3 a 7 jugadores por equipo. No hay faltas: hay lecciones de vida.
- **Una vaca:** vive ahí. Bloquea tiros y se le puede hacer un caño.
- **Caos en cuatro niveles:** un perro que roba la pelota, una estampida, un arquero al
  teléfono, la chancla de una madre, abejas, una sandía como pelota, una ambulancia sin frenos
  y más.
- **Seis canchas:** tierra, un pastizal con tres vacas, un corralito entre dos casas, un campo
  inundado, una de cemento y un estadio abandonado. En los campeonatos, cada equipo tiene la suya.
- **203 equipos de 24 países:** cada uno con su broma, sus frases del relator, sus cargadas
  y una **fuerza** de 0 a 100, que se puede desactivar.
- **Carrera con historia:** nueve países (Brasil, Argentina, Italia, Inglaterra, España,
  Portugal, Francia, Alemania y Países Bajos), con seis etapas cada uno, del asado del barrio
  al mundial. Gana **reputación** para abrir la siguiente etapa; hasta las derrotas cuentan.
- **23 campeonatos:** copas, ligas, grupos con eliminatorias, gol de oro y penales. Cada uno
  tiene su trofeo, de una licuadora a un balde.
- **Editor de equipos:** cambia el nombre, las camisetas, la fuerza, la descripción, las frases del
  relator y las cargadas de cualquier equipo. Límites, en caracteres: nombre 32, sigla 3,
  descripción 130, frase del relator 75, cargada 28.
- **Favoritos:** el equipo del corazón y su rival de siempre, ya elegidos al abrir un partido rápido.
- **Opciones:** 5 idiomas (English, Português, Español, Italiano, Deutsch), volúmenes, pantalla
  completa, 4 temas de color e interruptores para los efectos de movimiento y las cargadas.
- **Sin archivos de sonido:** los efectos y la música del menú se sintetizan en código.

Los equipos son parodias y juegos de palabras. El juego no tiene relación con ningún club real.

## Capturas de pantalla

Las pantallas están en inglés; el juego también está en español.

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menú principal"><br><sub>Menú principal</sub></td>
<td align="center"><img src="docs/media/images/stampede.png" alt="Estampida"><br><sub>Estampida</sub></td>
<td align="center"><img src="docs/media/images/drone.png" alt="Un dron con un mensaje"><br><sub>Un dron con un mensaje</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/keeper-on-the-phone.png" alt="Arquero al teléfono"><br><sub>Arquero al teléfono</sub></td>
<td align="center"><img src="docs/media/images/goal.png" alt="Gol, y la bandera de la hinchada"><br><sub>Gol, y la bandera de la hinchada</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Resultado del partido"><br><sub>Resultado del partido</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/career.png" alt="Carrera"><br><sub>Carrera</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="Campeonato"><br><sub>Campeonato</sub></td>
<td align="center"><img src="docs/media/images/team-editor.png" alt="Editor de equipos"><br><sub>Editor de equipos</sub></td>
</tr>
</table>

## Vídeos

> **Nota:** los vídeos no tienen sonido. MonoGame no expone la salida de audio ya mezclada, así que el grabador del juego (F3) solo captura la imagen.

Haz clic en una imagen para abrir el vídeo.

<table>
<tr>
<td align="center"><a href="docs/media/videos/chaos.mp4"><img src="docs/media/images/video-chaos.png" alt="Una ambulancia sin frenos"></a><br><sub>▶ Una ambulancia sin frenos</sub></td>
<td align="center"><a href="docs/media/videos/goal.mp4"><img src="docs/media/images/video-goal.png" alt="Un gol, puntual"></a><br><sub>▶ Un gol, puntual</sub></td>
<td align="center"><a href="docs/media/videos/career.mp4"><img src="docs/media/images/video-career.png" alt="Carrera: capítulo 2"></a><br><sub>▶ Carrera: capítulo 2</sub></td>
</tr>
</table>

## Requisitos

El juego de escritorio solo necesita el [.NET 10 SDK](https://dotnet.microsoft.com/download). Las
otras versiones son opcionales:

| Versión | Proyecto | MonoGame | Qué instalar además de .NET |
|---|---|---|---|
| Escritorio (Windows, Linux, macOS) | `src/VarzeaSoccer` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/VarzeaSoccer.Web` | WebGL2 3.8.7-preview.1 (versión preliminar) | Workload `wasm-tools` |
| Android 9 o posterior | `src/VarzeaSoccer.Android` | Android 3.8.6.1 | Workload `android`, Android SDK y un JDK |

Los comandos están en [Generar las versiones de navegador y Android](docs/03-how-to/README.es.md#generar-las-versiones-de-navegador-y-android).

Para grabar vídeo, [ffmpeg](https://ffmpeg.org) debe estar en el PATH.

## Ejecutar

```bash
dotnet run --project src/VarzeaSoccer
dotnet test
```

La primera compilación restaura las herramientas de contenido de MonoGame
(`.config/dotnet-tools.json`) y genera las fuentes.

## Cómo jugar

| | Teclado | Mando |
|---|---|---|
| Correr | Flechas | Stick izquierdo o cruceta |
| Pasar / cambiar de jugador | S | A |
| Tirar (mantén para dar potencia) / cabecear / marcar | D | B |
| Centrar / barrerse | A | X |
| Enganche | Z | Y |
| Dejar pasar la pelota | X | LB |
| Menús | Flechas, Enter, Esc o el ratón | Cruceta, A, B |
| Pausa | Esc o P | Start |
| Pantalla completa | F11 o Alt+Enter | — |
| Captura de pantalla | F2 | — |
| Grabar vídeo (requiere ffmpeg, sin sonido) | F3 | — |

Para hacerle un caño a la vaca, pulsa el pase de frente a ella, con la pelota.

En las compilaciones Debug, **F9** gana y **F10** pierde el partido actual, útil para explorar
los últimos capítulos de la carrera.

## Aprende del código

| Capítulo | Qué vas a aprender |
|---|---|
| [1. Arquitectura](docs/01-architecture/README.es.md) | Cómo está organizado el código, la vida de un cuadro, eventos y patrones |
| [2. El partido](docs/02-match/README.es.md) | Física de la pelota, pases, canchas, cómo piensa la computadora y la fuerza de los equipos |
| [3. Recetas](docs/03-how-to/README.es.md) | Paso a paso: un equipo, un campeonato, una cancha, un chiste, un idioma... |
| [4. Caos y carrera](docs/04-chaos-and-career/README.es.md) | El director de los chistes, el narrador, sorteos, reputación y la historia como datos |
| [5. Arte y audio](docs/05-art-and-audio/README.es.md) | Sprites, trofeos, sonidos y música hechos con código |

Reglas garantizadas por la compilación: los warnings son errores, sin implicit usings,
nullable reference types y **documentación XML obligatoria** en todo miembro público.

## Release

`scripts/publish.ps1` (PowerShell 7.4 o posterior) ejecuta las pruebas y genera un paquete
autocontenido por sistema en `artifacts/release/<versión>/`.

## Contribución y licencia

Las contribuciones son bienvenidas: consulta el [CONTRIBUTING](CONTRIBUTING.es.md). El código
está bajo la [licencia MIT](LICENSE).

## Créditos

Fuentes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) y Anonymous Pro
(Mark Simonson), ambas bajo la SIL Open Font License (ver `src/VarzeaSoccer/Content/Fonts`).
Sprites, música y efectos de sonido: originales, generados por código.
