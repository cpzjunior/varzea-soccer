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
  relator y las cargadas de cualquier equipo.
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

El [.NET 10 SDK](https://dotnet.microsoft.com/download). MonoGame (DesktopGL 3.8.6.1) viene con
la compilación. Para grabar vídeo, [ffmpeg](https://ffmpeg.org) debe estar en el PATH.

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

| Dónde | Qué vas a aprender |
|---|---|
| [`Core/Match.cs`](src/VarzeaSoccer/Core/Match.cs) | Las reglas y la física del partido, en C# puro que no conoce MonoGame |
| [`Core/Ai`](src/VarzeaSoccer/Core/Ai) | Cómo decide la computadora y cómo ayudan tus compañeros |
| [`Core/Chaos`](src/VarzeaSoccer/Core/Chaos) | Un director que programa las bromas, para que siempre venga una |
| [`Core/Championships`](src/VarzeaSoccer/Core/Championships) | Campeonatos como datos: formatos, sorteo, tabla y cuadro |
| [`Core/Career`](src/VarzeaSoccer/Core/Career) | Etapas, reputación y reglas de desbloqueo |
| [`Scenes`](src/VarzeaSoccer/Scenes) | Una clase por pantalla y cómo se cambia de pantalla |
| [`Content/Lang`](src/VarzeaSoccer/Content/Lang) | Todos los textos del juego, un archivo por idioma |
| [`Audio`](src/VarzeaSoccer/Audio) | Sonidos y música sintetizados sin archivos |
| [`scripts/build-sprites.py`](scripts/build-sprites.py) | Sprites dibujados por código, pintados con cualquier camiseta |
| [`tests`](tests/VarzeaSoccer.Tests) | Cómo se protegen las reglas, las partidas guardadas y las traducciones |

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
