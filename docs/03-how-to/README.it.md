| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 3. Ricette

Guide passo per passo per le modifiche più comuni. Due regole valgono per tutte:

- Un testo nuovo va in **tutti** i file di `Content/Lang/`: `en`, `pt-BR`, `es`, `it` e `de`.
- Esegui `dotnet test` alla fine. Elenca i testi mancanti, quindi puoi cominciare dai dati e lasciare che i
  test ti dicano il resto.

## Aggiungere una squadra

1. Aggiungi una riga in `Core/Teams/TeamCatalog.cs`, accanto alle altre dello stesso paese: sigla, nome,
   paese, prima maglia, seconda maglia e forza.

```csharp
new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White, 73),
```

2. Aggiungi i testi: `team.TAG.about` (fino a 130 caratteri), da `say.team.TAG.0` a `.2` per il telecronista
   (fino a 75) e da `taunt.TAG.0` a `.2` per i tifosi (fino a 28).
3. Se non gioca sulla terra, aggiungi la sigla in `Core/Teams/HomeGrounds.cs`.
4. Aggiorna i numeri in `There_are_203_teams_and_the_ones_of_a_country_are_together`.

La sigla ha tre lettere e non cambia mai, perché i salvataggi la usano. Il nome segue le
[regole sull'umorismo](../../CONTRIBUTING.it.md): niente club veri.

## Aggiungere un paese

1. Aggiungi il testo `country.XX`, con il codice di due lettere.
2. Aggiungi le sue squadre, insieme nel catalogo.
3. Metti il codice nelle quote di `Core/Championships/Championship.cs`, o le sue squadre giocheranno solo
   partite veloci.

## Aggiungere un campionato

1. Aggiungi un valore a `ChampionshipId` e una riga a `Championship.All`: nome, numero di gironi, se finisce
   con l'eliminazione diretta e chi partecipa.

```csharp
new(ChampionshipId.CopaBrasil, "Copa Várzea do Brasil", 0, true, new Quota(16, "BR")),
new(ChampionshipId.Brasileiro, "Campeonato de Várzea Brasileiro", 1, false, new Quota(20, "BR")),
```

2. Aggiungi `champ.X.about` e `trophy.X`, e disegna il trofeo (ricetta successiva).
3. Aggiungi la sua dimensione a `Every_championship_has_the_agreed_size`.

Le dimensioni che funzionano sono 4, 8, 16 o 32 squadre per l'eliminazione diretta, e un numero pari di
squadre per girone. Se i gironi portano all'eliminazione diretta, usa 2, 4 o 8 gironi: passano due squadre per
ciascuno.

## Aggiungere un trofeo

In `Rendering/TrophyArt.cs`, un trofeo è una lista di forme, disegnate dal fondo verso il davanti. Y = 0 è la
cima della base di legno, e Y negativo sale, fino a −180. Questo è un piatto:

```csharp
[ChampionshipId.Grigliata] = new[]
{
    Oval(0, -66, 78, 62, White), Oval(0, -66, 54, 42, new Color(222, 226, 226), 0f, false), Oval(0, -66, 50, 38, White, 0f, false),
    Box(0, -8, 60, 14, Wood), Shine(-34, -92, 14, 7),
},
```

`Box`, `Turned`, `Oval`, `Ring`, `Half`, `Arch` e `Shine` risolvono quasi tutto.

## Aggiungere una carriera

1. Il paese ha bisogno di 20 squadre: il suo campionato ne ha 20.
2. Crea tre campionati: quello di apertura, con 8 squadre (`IsCareerOnly = true`), la coppa e il campionato
   nazionale.
3. Aggiungi una riga a `CareerPath`, in `Core/Career/CareerStage.cs`.
4. Scrivi la storia: sette capitoli (`chapter.XX.{Championship}.title` e `.text`, più `chapter.XX.End`) e
   cinque epiloghi (`epilogue.XX.{Championship}`).

## Aggiungere un campo

1. Aggiungi un valore a `PitchId` e una voce a `Pitch.All`, nello **stesso ordine**.

```csharp
new Pitch(780f, 400f, 176f, 0.96f, 0.7f, 0) { Id = PitchId.Cage },
```

2. Scegli i colori in `GroundLook.Of` (`Rendering/PitchView.cs`).
3. Aggiungi `pitch.X` e `pitch.X.about`.
4. Dagli quattro battute del telecronista: un valore in `Topic`, il suo posto in `Narrator.KickoffOn`, il
   numero di battute in `Narrator.LinesOf` e i testi.

Mantieni la porta larga 176 unità, che è la misura del disegno. `PitchTests` gioca partite su tutti i campi e
controlla che entrino nello schermo.

## Aggiungere una gag alla partita

1. Aggiungi un valore a `GagKind` (`Core/Chaos/ChaosLevel.cs`) e a `SmallGags` o `BigGags`, in
   `ChaosDirector`.
2. Falla partire in `ChaosDirector.Start` e muovila in `MoveCreatures`.
3. In `MatchScene.OnGagStarted`, scegli l'argomento del telecronista e il suono.
4. Aggiungi il valore a `Topic` e le sue battute (`say.X.0`, `say.X.1`...).
5. Disegnala con uno sprite (vedi il [capitolo 5](../05-art-and-audio/README.it.md)).
6. Provala in `MatchTests`, compresa la regola d'oro: una gag non segna mai un gol.

## Aggiungere una battuta del telecronista

1. Aggiungi `say.X.N`, con il numero successivo, in tutte le lingue.
2. Aumenta il conteggio dell'argomento in `Narrator.LinesOf`. Una battuta che nessun conteggio raggiunge fa
   fallire i test.

Per un titolo di giornale, fai lo stesso con `headline.X.N` e `Headlines.LinesOf`.

## Aggiungere una lingua

1. Copia `Content/Lang/en.json` in `Content/Lang/{code}.json` e traduci i valori.
2. Registrala in `Localization/LanguageCatalog.cs` (`All` e `FromCulture`).
3. I font contengono solo caratteri Latin-1. Per altri, aggiungi una `CharacterRegion` ai file `.spritefont`
   in `Content/Fonts/` e usa un font che li contenga.

## Aggiungere un'opzione

1. Aggiungi la proprietà a `Settings/GameSettings.cs`. Se ha dei limiti, applicali in `Sanitize`.
2. Aggiungi a `Scenes/GameServices.cs` un metodo che la cambia, la applica e la salva.
3. Aggiungi una riga a `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` o `ButtonItem`) e il suo testo.

## Aggiungere una schermata

Crea una classe derivata da `Scene` e aprila con
`Services.Scenes.Switch(new MyScene(Services, this))`.

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Screen to return to.</param>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

## Vedere il finale senza giocare tutto

Nelle compilazioni Debug, **F9** vince e **F10** perde la partita in corso.

Avanti: [4. Caos e carriera](../04-chaos-and-career/README.it.md)
