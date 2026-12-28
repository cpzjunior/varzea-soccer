| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 4. Caos y carrera

El juego tiene una regla por encima de las demás: si alguien juega un minuto sin reírse, fracasó. Este
capítulo muestra cómo el código intenta cumplir esa promesa, dentro del partido y entre partidos.

## Un director en vez de dados

La forma más simple de tener chistes al azar es tirar un dado en cada cuadro. No funciona: el azar
junta tres chistes y después trae dos minutos de nada.

`ChaosDirector` mide el **tiempo desde el último chiste**. Cuando el silencio es demasiado largo,
empieza otro.

| Nivel | Mayor tiempo sin chistes | Chistes grandes por partido | Mayor tiempo entre objetos lanzados |
|---|---|---|---|
| `Serious` | Sin chistes | 0 | Nadie lanza nada |
| `Calm` | 30 s | 1 | 25 s |
| `Raiz` | 15 s | 3 | 8 s |
| `EndTimes` | 5 s | 8 | 3 s |

El límite real se sortea entre el 60% y el 100% de estos números, para que nadie pueda predecirlo.

*Raiz* ("raíz"), el nivel predeterminado, es la jerga brasileña para la manera auténtica de hacer las
cosas, sin ninguna comodidad.

## Reglas de un buen chiste

- **No se repite.** No se puede elegir ninguno de los dos chistes más recientes, ni el último grande.
- **El grande avisa.** El narrador lo anuncia 1,6 s antes, lo suficiente para leer y correr.
- **Los grandes se reparten.** El partido se divide en tramos, con uno en cada tramo, en un momento al
  azar.
- **Nunca mete un gol.** Las criaturas toman la pelota, la bloquean y derriban gente. Solo los
  jugadores la meten en la red.

El gato es invitado de honor: todo partido en *Raiz* tiene uno.

## El narrador

`Scenes/Narrator.cs` comenta todo con la mayor seriedad. Tres ideas mantienen la gracia:

- **Un mazo de cartas.** Una frase solo vuelve después de todas las otras de su tema (`LineDeck`). El
  mazo sobrevive al partido.
- **Prioridades.** La charla no interrumpe un gol.
- **La clave, no el texto.** El narrador guarda `say.Goal.3`, así que cambiar el idioma cambia la frase
  que ya está en la pantalla.

## El periódico

Después del partido, `Scenes/Headlines.cs` decide cuál es la noticia. Un título siempre es la noticia.
Los penales, el gol de oro, la sorpresa y la goleada lo son el 60% de las veces: si lo fueran siempre,
quien gana por mucho leería las mismas cuatro frases para siempre.

Una sorpresa exige una diferencia de al menos 12 puntos de fuerza.

## Campeonatos como datos

Un `Championship` es una línea: los grupos, si hay eliminatorias y los cupos de cada país.
`ChampionshipRun` guarda uno en curso y sabe tres cosas:

- **Sorteo:** en los grupos, los equipos del mismo país quedan lo más separados posible.
- **Calendario:** todos juegan contra todos con el **método del círculo**. Un equipo se queda quieto y
  los demás giran a su alrededor, un asiento por fecha.
- **Eliminatorias:** los dos equipos de un grupo van a mitades opuestas, así que solo pueden volver a
  encontrarse en la final.

Los partidos de los demás salen de `ScoreSimulator`, que usa la fuerza de los equipos (mira el
[capítulo 2](../02-match/README.es.md)). Si quedas eliminado, el resto del campeonato ocurre de una vez.

## La escalera de la carrera

Las seis etapas son iguales para los nueve países. Cada línea tiene el campeonato, la reputación que
exige, el multiplicador y el nivel de los rivales:

```csharp
new(first, 0, 1, 0f),
new(cup, 50, 2, 0.5f),
new(league, 150, 2, 0.9f),
new(continentalCup, 400, 3, 1.3f),
new(continentalLeague, 800, 4, 1.6f),
new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
```

El nivel va de 0 (vino por el asado) a 2 (casi llega a profesional), y la fuerza de cada rival todavía
suma o resta.

## La reputación nunca baja

| Qué pasó | Puntos |
|---|---|
| Victoria | 10 |
| Empate | 4 |
| Derrota | 2 |
| Victoria sin recibir goles | +5 |
| Título | +25 |

El total se multiplica por la etapa. **Las derrotas también cuentan**, a propósito: quien solo pierde
igual avanza, y nadie se queda atascado.

La excepción es la última etapa. El mundial necesita una invitación, que solo le llega al campeón de la
quinta.

La prueba `Every_career_reaches_the_end_sooner_or_later` simula carreras de jugadores buenos y malos
para demostrarlo.

## La historia también son datos

Ningún texto está en el código. Las claves siguen el país y el campeonato:

| Clave | Cuándo aparece |
|---|---|
| `chapter.BR.CopaBrasil.title` y `.text` | La primera vez que empieza la etapa |
| `epilogue.BR.CopaBrasil` | La primera vez que ganas el título, enlazando con el capítulo siguiente |
| `chapter.BR.End.title` y `.text` | Después del título mundial |

Así, cada país tiene su propia historia, con siete capítulos, y el código que las muestra es uno solo.
`Scenes/TrophyScene.cs` se ocupa de la ceremonia, en la carrera y en los demás campeonatos.

Siguiente: [5. Arte y audio](../05-art-and-audio/README.es.md)
