| 🇺🇸 [en](CONTRIBUTING.md) | 🇪🇸 [es](CONTRIBUTING.es.md) | 🇮🇹 [it](CONTRIBUTING.it.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|---|---|

# Contribuir

Las contribuciones a Varzea Soccer son bienvenidas.

Este es un juego didáctico, así que el código está hecho para leerse tanto como para jugarse.
Las contribuciones pueden incluir correcciones de errores, bromas, ideas de jugabilidad,
ajustes de equilibrio, equipos, traducciones, mejoras en la documentación y código más claro.

## Issues

Usa las issues para informar de errores, proponer ideas o discutir cambios importantes.

Para un error, indica cuando sea posible:

* Versión del juego (visible en el menú principal) y sistema operativo
* Control usado (teclado o gamepad)
* Pasos para reproducirlo, qué ocurrió y qué esperabas

Para una idea, explica la motivación y cómo cambia la forma de jugar.

## Pull Requests

Mantén los pull requests enfocados y explica qué se cambió y por qué.

Para cambios importantes (nuevos modos, nuevos campeonatos, cambios de arquitectura), abre
primero una issue para discutir la propuesta.

Antes de abrir un pull request:

* Ejecuta `dotnet build` y `dotnet test`. Los warnings son errores, así que el build debe
  quedar limpio.
* Juega el cambio al menos una vez: las pruebas no muestran si algo es gracioso.

## Pautas de Código

Las contribuciones deben:

* Mantener `Core/` libre de MonoGame: las reglas del juego siguen siendo testeables sin
  ventana.
* Comunicarse mediante eventos (`EventBus`) en lugar de llamadas directas entre sistemas.
* Documentar cada miembro público con `/// <summary>`; el build falla sin ello.
* Escribir cada `using` explícitamente (los implicit usings están desactivados).
* Añadir o actualizar pruebas en `tests/` para cambios en `Core/`.
* Escribir los comentarios del código en inglés y explicar el porqué, no solo el qué: hay
  gente aprendiendo de ellos.
* Mantener los cambios de física en `Core/Match.cs` y `Core/Ball.cs`, cubiertos por pruebas
  en `MatchTests`.
* Respaldar los cambios de equilibrio con números, por ejemplo una simulación de muchos
  partidos.

## Humor

* La broma es sobre la situación, el equipo o la vaca, nunca sobre quién es una persona. Nada
  de bromas sobre raza, religión, género, orientación sexual, discapacidad o tragedias.
* No uses nombres, escudos ni marcas de clubes, jugadores o empresas reales. El juego de
  palabras debe sostenerse solo.
* Un equipo tiene que ser gracioso para su propio país y para quien nunca oyó hablar de él:
  si hace falta, la descripción explica la palabra.

## Traducciones

El juego y su documentación están disponibles en inglés, español, italiano, portugués de
Brasil y alemán (solo el juego).

* Un texto nuevo necesita su clave en todos los archivos de
  `src/VarzeaSoccer/Content/Lang/`.
* Los textos solo pueden usar caracteres Latin-1 (el rango incluido en las fuentes) y deben
  ser cortos, porque las filas del menú tienen ancho fijo.
* Los límites de los equipos son 130 caracteres para la descripción, 75 para cada frase del
  relator y 28 para cada cargada.
* Adapta las bromas en lugar de traducirlas palabra por palabra.
* Un cambio en la documentación debe llegar a todos los idiomas. Si no puedes traducirlo,
  cambia la versión en inglés e indícalo en el pull request.
* Los hablantes nativos son especialmente bienvenidos para revisar las traducciones
  existentes.

## Recursos

Los sprites los dibuja `scripts/build-sprites.py`, y todos los sonidos y la música se
sintetizan por código. Cambia el script, nunca los archivos generados. No añadas imágenes,
sonidos, música ni fuentes que no tengas derecho a compartir. Las fuentes nuevas deben tener
una licencia que permita la redistribución, como la SIL Open Font License.

## Discusiones

Las distintas perspectivas son bienvenidas. Critica ideas y código, no personas, y mantén
las discusiones constructivas.

## Licencia

Al contribuir, aceptas que tus contribuciones puedan distribuirse bajo la
[licencia MIT](LICENSE) del proyecto.
