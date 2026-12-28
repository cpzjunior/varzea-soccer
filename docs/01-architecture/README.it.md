| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 1. Architettura

Questo capitolo spiega **come è organizzato il codice e perché**. Leggilo per primo: gli altri danno
per scontato che tu sappia dove si trovano le cose.

## La regola principale: il Core non conosce MonoGame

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

Tutto in `Core/` è C# puro. Usa `System.Numerics.Vector2`, mai i tipi di MonoGame. Le frecce puntano
**verso l'interno** del Core, mai verso l'esterno.

Perché è importante:

- **Si può testare.** Una partita intera tra due computer gira dentro un test unitario, senza finestra
  (`Every_team_size_plays_a_whole_match`).
- **Si riutilizza.** Partita veloce, campionato e carriera usano la stessa classe `Match`. Cambiano solo
  le `MatchRules`.
- **Si ripete.** Tutto il caso di una partita nasce da un seme. Lo stesso seme con gli stessi comandi
  ripete la stessa partita (`The_same_seed_replays_the_same_match`).

## Cartella per cartella

| Cartella | Che cosa contiene | Equivalente in un gestionale |
|---|---|---|
| `Core/` | Partita, palla, giocatori, campi, rigori | Dominio |
| `Core/Ai/` | Come gioca il computer e come aiutano i tuoi compagni | Servizi di dominio |
| `Core/Chaos/` | Il regista delle gag e le sue creature | Servizi di dominio |
| `Core/Teams/` | Squadre, maglie, forza e campi di casa | Dominio (catalogo) |
| `Core/Championships/`, `Core/Career/` | Sorteggi, classifiche, tappe, reputazione | Dominio (altri aggregati) |
| `Core/Events/` | Il bus degli eventi e ciò che accade in partita | Eventi di dominio |
| `Scenes/` | Una classe per schermata, il telecronista e il giornale | Applicazione / controller |
| `UI/` | Il menu e la casella di testo | Componenti di interfaccia |
| `Rendering/` | Disegno, sprite, campi, trofei, temi | Infrastruttura (uscita) |
| `Input/` | Tastiera, mouse, gamepad e tocco | Infrastruttura (ingresso) |
| `Audio/` | Suoni e musica sintetizzati dal codice | Infrastruttura |
| `Localization/` | Testi da `Content/Lang/*.json` | Infrastruttura |
| `Settings/` | Salvataggi in JSON | Infrastruttura (persistenza) |
| `Platform/` | Ciò che cambia tra i sistemi | Adattatori (porte) |
| `VarzeaGame.cs` | Crea e collega tutto | Radice di composizione (il `Program.cs` di un'API) |

C'è un solo progetto di gioco. I livelli sono cartelle e namespace, non assembly: basta per un gioco di
queste dimensioni ed è più semplice da compilare.

## La vita di un fotogramma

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

Il ciclo gira 60 volte al secondo, a **passo fisso**. La fisica riceve sempre lo stesso 1/60 s, quindi un
computer lento non cambia il risultato di un tiro.

Nessuno muove un giocatore direttamente. La tastiera, il gamepad e il computer riempiono lo stesso
`PlayerCommand` ("corri là, passa adesso"), e la partita applica a tutti gli stessi limiti.

## Eventi: chi reagisce non disturba chi agisce

La partita non riproduce suoni. Pubblica `GoalScored`, e chi è interessato si iscrive: il suono, il
telecronista, la telecamera, i tifosi. Una nuova reazione non tocca mai `Core/Match.cs`.

Il bus in `Core/Events/EventBus.cs` è sincrono. Quando `Publish` ritorna, tutti hanno già reagito.

## Sempre all'attacco verso destra

Nel Core, la squadra del giocatore è sempre quella di sinistra e attacca verso destra per tutta la partita.
Le squadre cambiano campo nel secondo tempo **solo sullo schermo**: `MatchScene` specchia ciò che la
persona vede, sente e preme. La fisica e il computer non devono mai sapere in quale tempo sono.

## Che cosa cambia rispetto a un gestionale

| Gestionale | Questo gioco | Perché |
|---|---|---|
| Le richieste vanno e vengono | Un **ciclo** gira 60 volte al secondo | Il mondo cambia anche se nessuno clicca |
| I/O asincrono ovunque | Un fotogramma è **sincrono** | Deve finire in circa 16 ms |
| Repository, ORM | Un file JSON per oggetto (`JsonFileStore<T>`) | Dati piccoli e locali |
| I servizi si chiamano tra loro | La partita **pubblica eventi** | Una nuova reazione non tocca la partita |
| Contenitore di dependency injection | Una **radice di composizione** scritta a mano | Pochi servizi: collegarli in chiaro è più facile da seguire |

## Pattern e dove trovarli

| Pattern | Dove | In una frase |
|---|---|---|
| Macchina a stati | `Scenes/SceneManager.cs`, `MatchPhase` | Uno stato alla volta, con transizioni esplicite |
| Observer | `Core/Events/EventBus.cs` | Chi pubblica non conosce chi ascolta |
| Strategy | `ISquadController`: `HumanSquad`, `CpuSquad` | La partita non sa chi sta giocando |
| Command | `PlayerCommand` | Il controllo dice che cosa vuole; la partita decide che cosa succede |
| Radice di composizione | `VarzeaGame.LoadContent` | I servizi nascono in un solo posto |
| Regole come dati | `Pitch`, `Championship`, `CareerPath`, `TeamCatalog` | Una novità è una riga nuova, non codice nuovo |
| Porte e adattatori | `Platform/IGamePlatform.cs` | La schermata chiede "posso uscire?", mai "è Windows?" |

Gli adattatori sono tre: `DesktopPlatform`, `WebPlatform` (`src/VarzeaSoccer.Web`) e `AndroidPlatform`
(`src/VarzeaSoccer.Android`). Gli ultimi due progetti compilano gli stessi file, perché ognuno richiede il
proprio pacchetto MonoGame.

## Salvataggi che non rompono mai il gioco

I file sono quattro: `settings.json`, `championship.json`, `career.json` e `teams.json`.
`JsonFileStore<T>` tratta un file mancante o rovinato come uno nuovo, e ogni tipo ha un `Sanitize` che
corregge i valori impossibili.

Il codice JSON è generato in compilazione (`Settings/GameJson.cs`), perché la solita reflection non
sopravvive alle versioni web e Android.

## Regole imposte dalla compilazione

- **Gli avvisi sono errori.**
- **Niente using impliciti:** ogni file elenca ciò che usa.
- **Tipi di riferimento nullable:** il compilatore segnala un possibile `null`.
- **Documentazione XML obbligatoria:** un membro pubblico senza `/// <summary>` non compila.

Avanti: [2. La partita](../02-match/README.it.md)
