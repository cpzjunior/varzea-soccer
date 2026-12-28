| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# Varzea Soccer: Inglourious Ballers

Un gioco di calcio arcade pieno di gag, fatto con MonoGame (C#/.NET). Porta una squadra di
quartiere dalla grigliata della domenica al titolo mondiale, su un campo di terra, con una
mucca in mezzo e nessun arbitro in vista.

Questo è un **gioco didattico**, fatto con la skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): il
codice è tutto documentato, e [questa tabella](#impara-dal-codice) mostra da dove cominciare.

## Che cos'è la várzea?

La **várzea** è la terra piatta lungo il fiume, quella che si allaga quando piove. Su campi
così, più di cent'anni fa, è cresciuto il calcio di quartiere in Brasile, e il nome è rimasto.
È il nostro *campetto*: terra battuta, squadra di amici, domenica, grigliata e nessuno
responsabile di niente.

## Caratteristiche

- **Calcio arcade:** passaggi, cross, colpi di testa, tiri caricati, scivolate, dribbling e
  veli, da 3 a 7 giocatori per squadra. Non ci sono falli: ci sono lezioni di vita.
- **Una mucca:** abita lì. Blocca i tiri, e le si può fare un tunnel.
- **Caos in quattro livelli:** un cane che ruba la palla, una mandria in fuga, un portiere al
  telefono, la ciabatta della mamma, le api, un'anguria al posto della palla, un'ambulanza
  senza freni e altro.
- **Sei campi:** terra battuta, un pascolo con tre mucche, un recinto tra due case, un campo
  allagato, uno di cemento e uno stadio abbandonato. Nei campionati, ogni squadra ha il suo.
- **203 squadre di 24 paesi:** ognuna con la sua battuta, le frasi del cronista, gli sfottò
  e una **forza** da 0 a 100, che si può disattivare.
- **Carriera con una storia:** nove paesi (Brasile, Argentina, Italia, Inghilterra, Spagna,
  Portogallo, Francia, Germania e Olanda), con sei tappe ciascuno, dalla grigliata del
  quartiere al mondiale. Guadagna **reputazione** per aprire la tappa successiva; contano anche
  le sconfitte.
- **23 campionati:** coppe, campionati, gironi con eliminazione diretta, golden gol e rigori.
  Ognuno ha il suo trofeo, da un frullatore a un secchio.
- **Editor delle squadre:** cambia nome, divise, forza, descrizione, frasi del cronista e sfottò di
  qualsiasi squadra. Limiti, in caratteri: nome 32, sigla 3, descrizione 130, frase del cronista 75,
  sfottò 28.
- **Preferiti:** la squadra del cuore e il rivale di sempre, già scelti quando apri una partita veloce.
- **Opzioni:** 5 lingue (English, Português, Español, Italiano, Deutsch), volumi, schermo
  intero, 4 temi di colore e interruttori per gli effetti di movimento e per gli sfottò.
- **Nessun file audio:** effetti e musica del menu sono sintetizzati nel codice.

Le squadre sono parodie e giochi di parole. Il gioco non ha legami con nessun club reale.

## Screenshot

Le schermate sono in inglese; il gioco è anche in italiano.

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principale"><br><sub>Menu principale</sub></td>
<td align="center"><img src="docs/media/images/stampede.png" alt="La mandria in fuga"><br><sub>La mandria in fuga</sub></td>
<td align="center"><img src="docs/media/images/drone.png" alt="Un drone con un messaggio"><br><sub>Un drone con un messaggio</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/keeper-on-the-phone.png" alt="Portiere al telefono"><br><sub>Portiere al telefono</sub></td>
<td align="center"><img src="docs/media/images/goal.png" alt="Gol, e lo striscione dei tifosi"><br><sub>Gol, e lo striscione dei tifosi</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Risultato della partita"><br><sub>Risultato della partita</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/career.png" alt="Carriera"><br><sub>Carriera</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="Campionato"><br><sub>Campionato</sub></td>
<td align="center"><img src="docs/media/images/team-editor.png" alt="Editor delle squadre"><br><sub>Editor delle squadre</sub></td>
</tr>
</table>

## Video

> **Nota:** i video non hanno audio. MonoGame non espone l'uscita audio già mixata, quindi il registratore del gioco (F3) cattura solo l'immagine.

Fai clic su un'immagine per aprire il video.

<table>
<tr>
<td align="center"><a href="docs/media/videos/chaos.mp4"><img src="docs/media/images/video-chaos.png" alt="Un'ambulanza senza freni"></a><br><sub>▶ Un'ambulanza senza freni</sub></td>
<td align="center"><a href="docs/media/videos/goal.mp4"><img src="docs/media/images/video-goal.png" alt="Un gol, puntualissimo"></a><br><sub>▶ Un gol, puntualissimo</sub></td>
<td align="center"><a href="docs/media/videos/career.mp4"><img src="docs/media/images/video-career.png" alt="Carriera: capitolo 2"></a><br><sub>▶ Carriera: capitolo 2</sub></td>
</tr>
</table>

## Requisiti

Il gioco desktop richiede solo il [.NET 10 SDK](https://dotnet.microsoft.com/download). Le altre
versioni sono facoltative:

| Versione | Progetto | MonoGame | Cosa installare oltre a .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/VarzeaSoccer` | DesktopGL 3.8.6.1 | Niente |
| Browser | `src/VarzeaSoccer.Web` | WebGL2 3.8.7-preview.1 (un'anteprima) | Workload `wasm-tools` |
| Android 9 o successivo | `src/VarzeaSoccer.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e un JDK |

I comandi sono in [Generare le versioni browser e Android](docs/03-how-to/README.it.md#generare-le-versioni-browser-e-android).

Per registrare video, [ffmpeg](https://ffmpeg.org) deve essere nel PATH.

## Esecuzione

```bash
dotnet run --project src/VarzeaSoccer
dotnet test
```

La prima compilazione ripristina gli strumenti di contenuto di MonoGame
(`.config/dotnet-tools.json`) e genera i font.

## Come si gioca

| | Tastiera | Gamepad |
|---|---|---|
| Correre | Frecce | Levetta sinistra o croce direzionale |
| Passare / cambiare giocatore | S | A |
| Tirare (tieni premuto per la potenza) / colpo di testa / marcare | D | B |
| Cross / scivolata | A | X |
| Dribbling | Z | Y |
| Velo (lasciar sfilare la palla) | X | LB |
| Menu | Frecce, Invio, Esc o il mouse | Croce, A, B |
| Pausa | Esc o P | Start |
| Schermo intero | F11 o Alt+Invio | — |
| Screenshot | F2 | — |
| Registrare un video (serve ffmpeg, senza audio) | F3 | — |

Per fare un tunnel alla mucca, premi il passaggio davanti a lei, con la palla.

Nelle build Debug, **F9** vince e **F10** perde la partita in corso, comodo per esplorare gli
ultimi capitoli della carriera.

## Impara dal codice

| Capitolo | Che cosa imparerai |
|---|---|
| [1. Architettura](docs/01-architecture/README.it.md) | Come è organizzato il codice, la vita di un fotogramma, eventi e pattern |
| [2. La partita](docs/02-match/README.it.md) | Fisica della palla, passaggi, campi, come pensa il computer e la forza delle squadre |
| [3. Ricette](docs/03-how-to/README.it.md) | Passo per passo: una squadra, un campionato, un campo, una gag, una lingua... |
| [4. Caos e carriera](docs/04-chaos-and-career/README.it.md) | Il regista delle gag, il telecronista, sorteggi, reputazione e la storia come dati |
| [5. Arte e audio](docs/05-art-and-audio/README.it.md) | Sprite, trofei, suoni e musica fatti con il codice |

Regole garantite dalla compilazione: i warning sono errori, niente implicit usings,
nullable reference types e **documentazione XML obbligatoria** per ogni membro pubblico.

## Release

`scripts/publish.ps1` (PowerShell 7.4 o successivo) esegue i test e genera un pacchetto autonomo
per sistema in `artifacts/release/<versione>/`.

## Contributi e licenza

I contributi sono benvenuti: vedi il [CONTRIBUTING](CONTRIBUTING.it.md). Il codice è sotto la
[licenza MIT](LICENSE).

## Crediti

Font: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), entrambi sotto la SIL Open Font License (vedi `src/VarzeaSoccer/Content/Fonts`).
Sprite, musica ed effetti sonori: originali, generati dal codice.
