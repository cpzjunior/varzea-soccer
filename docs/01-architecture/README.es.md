| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 1. Arquitectura

Este capítulo explica **cómo está organizado el código y por qué**. Léelo primero: los demás dan
por hecho que ya sabes dónde está cada cosa.

## La regla principal: el Core no conoce MonoGame

```mermaid
flowchart TD
    Program --> VarzeaGame
    VarzeaGame -->|creates| Services[GameServices]
    VarzeaGame --> Scenes
    Scenes --> UI
    Scenes --> Rendering
    Scenes --> Input
    Scenes --> Audio
    Scenes --> Localization
    Scenes --> Settings
    Scenes --> Core
    Rendering --> Core
    Settings --> Core
    subgraph Core [Core: pure C#, no MonoGame]
        Match
        CpuSquad
        ChaosDirector
        ChampionshipRun
        CareerProgress
        EventBus
    end
```

Todo en `Core/` es C# puro. Usa `System.Numerics.Vector2`, nunca los tipos de MonoGame. Las
flechas apuntan **hacia dentro** del Core, nunca hacia fuera.

Por qué importa:

- **Se puede probar.** Un partido entero entre dos computadoras corre dentro de una prueba
  unitaria, sin ventana (`Every_team_size_plays_a_whole_match`).
- **Se reutiliza.** El partido rápido, el campeonato y la carrera usan la misma clase `Match`. Solo
  cambian las `MatchRules`.
- **Se repite.** Todo el azar de un partido sale de una semilla. La misma semilla con los mismos
  comandos repite el mismo partido (`The_same_seed_replays_the_same_match`).

## Carpeta por carpeta

| Carpeta | Qué hay ahí | Equivalente en un sistema empresarial |
|---|---|---|
| `Core/` | Partido, pelota, jugadores, canchas, penales | Dominio |
| `Core/Ai/` | Cómo juega la computadora y cómo ayudan tus compañeros | Servicios de dominio |
| `Core/Chaos/` | El director de los chistes y sus criaturas | Servicios de dominio |
| `Core/Teams/` | Equipos, uniformes, fuerza y canchas propias | Dominio (catálogo) |
| `Core/Championships/`, `Core/Career/` | Sorteos, tablas, etapas, reputación | Dominio (otros agregados) |
| `Core/Events/` | El bus de eventos y lo que pasa en un partido | Eventos de dominio |
| `Scenes/` | Una clase por pantalla, el narrador y el periódico | Aplicación / controllers |
| `UI/` | El menú y la caja de texto | Componentes de interfaz |
| `Rendering/` | Dibujo, sprites, canchas, trofeos, temas | Infraestructura (salida) |
| `Input/` | Teclado, ratón, mando y pantalla táctil | Infraestructura (entrada) |
| `Audio/` | Sonidos y música sintetizados por código | Infraestructura |
| `Localization/` | Textos de `Content/Lang/*.json` | Infraestructura |
| `Settings/` | Partidas guardadas en JSON | Infraestructura (persistencia) |
| `Platform/` | Lo que cambia entre sistemas | Adaptadores (puertos) |
| `VarzeaGame.cs` | Crea y conecta todo | Raíz de composición (el `Program.cs` de una API) |

Hay un solo proyecto de juego. Las capas son carpetas y namespaces, no assemblies: alcanza para un
juego de este tamaño y es más simple de compilar.

## La vida de un cuadro

```mermaid
sequenceDiagram
    participant G as VarzeaGame
    participant S as MatchScene
    participant C as ISquadController
    participant M as Match
    participant B as EventBus
    G->>S: Update(1/60 s)
    S->>M: Step(1/60 s)
    M->>C: Decide(...)
    C-->>M: PlayerCommand[]
    M->>B: Publish(GoalScored)
    B-->>S: sound, narrator, camera
    G->>S: Draw(renderer)
```

El bucle corre 60 veces por segundo, con **paso fijo**. La física siempre recibe el mismo 1/60 s,
así que una computadora lenta no cambia el resultado de un tiro.

Nadie mueve a un jugador directamente. El teclado, el mando y la computadora llenan el mismo
`PlayerCommand` ("corre hacia allá, pasa ahora"), y el partido aplica los mismos límites a todos.

## Eventos: quien reacciona no molesta a quien actúa

El partido no reproduce sonidos. Publica `GoalScored`, y quien tenga interés se suscribe: el sonido,
el narrador, la cámara, la hinchada. Una reacción nueva nunca toca `Core/Match.cs`.

El bus de `Core/Events/EventBus.cs` es síncrono. Cuando `Publish` termina, todos ya reaccionaron.

## Siempre atacando hacia la derecha

En el Core, el equipo del jugador es siempre el de la izquierda y ataca hacia la derecha todo el
partido. Los equipos cambian de lado en el segundo tiempo **solo en la pantalla**: `MatchScene`
refleja lo que la persona ve, oye y pulsa. La física y la computadora nunca necesitan saber en qué
tiempo están.

## Qué cambia respecto a un sistema empresarial

| Sistema empresarial | Este juego | Por qué |
|---|---|---|
| Las peticiones van y vienen | Un **bucle** corre 60 veces por segundo | El mundo cambia aunque nadie haga clic |
| E/S asíncrona en todas partes | Un cuadro es **síncrono** | Debe terminar en unos 16 ms |
| Repositorios, ORMs | Un archivo JSON por objeto (`JsonFileStore<T>`) | Datos pequeños y locales |
| Los servicios se llaman entre sí | El partido **publica eventos** | Una reacción nueva no toca el partido |
| Contenedor de inyección de dependencias | Una **raíz de composición** escrita a mano | Son pocos servicios: conectarlos a la vista es más fácil de seguir |

## Patrones y dónde encontrarlos

| Patrón | Dónde | En una frase |
|---|---|---|
| Máquina de estados | `Scenes/SceneManager.cs`, `MatchPhase` | Un estado a la vez, con transiciones explícitas |
| Observer | `Core/Events/EventBus.cs` | Quien publica no conoce a quien escucha |
| Strategy | `ISquadController`: `HumanSquad`, `CpuSquad` | El partido no sabe quién está jugando |
| Command | `PlayerCommand` | El control dice lo que quiere; el partido decide lo que pasa |
| Raíz de composición | `VarzeaGame.LoadContent` | Los servicios nacen en un solo lugar |
| Reglas como datos | `Pitch`, `Championship`, `CareerPath`, `TeamCatalog` | Lo nuevo es una línea nueva, no código nuevo |
| Puertos y adaptadores | `Platform/IGamePlatform.cs` | La pantalla pregunta "¿puedo salir?", nunca "¿esto es Windows?" |

Hay tres adaptadores: `DesktopPlatform`, `WebPlatform` (`src/VarzeaSoccer.Web`) y `AndroidPlatform`
(`src/VarzeaSoccer.Android`). Los dos últimos proyectos compilan los mismos archivos, porque cada uno
necesita su propio paquete de MonoGame.

## Archivos guardados que nunca rompen el juego

Son cuatro: `settings.json`, `championship.json`, `career.json` y `teams.json`. `JsonFileStore<T>`
trata un archivo ausente o dañado como uno nuevo, y cada tipo tiene un `Sanitize` que corrige
valores imposibles.

El código de JSON se genera al compilar (`Settings/GameJson.cs`), porque la reflexión habitual no
sobrevive a las versiones web y Android.

## Reglas que exige la compilación

- **Los avisos son errores.**
- **Sin usings implícitos:** cada archivo lista lo que usa.
- **Tipos de referencia anulables:** el compilador señala un posible `null`.
- **Documentación XML obligatoria:** un miembro público sin `/// <summary>` no compila.

Siguiente: [2. El partido](../02-match/README.es.md)
