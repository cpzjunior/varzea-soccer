| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 5. Arte e audio

In questo progetto non ci sono disegni fatti a mano né suoni registrati. **Tutto nasce dal codice**, e questo
capitolo mostra come.

## Sprite disegnati da uno script

```bash
pip install numpy pillow
python scripts/build-sprites.py
```

`scripts/build-sprites.py` disegna ogni figura come una lista di forme semplici (ellissi, capsule e poligoni),
dal fondo verso il davanti. Ogni forma riceve tre dettagli, sempre misurati sullo schermo:

- un contorno;
- un'ombra in basso a destra;
- una luce in alto a sinistra.

Così un giocatore che gira in aria resta illuminato dallo stesso lato.

Il disegno è fatto **8 volte più grande** e poi ridotto con una media. Da lì vengono i bordi morbidi.

Il risultato va in `Content/Sprites/`: un PNG con i fotogrammi e un JSON che dice dove sono. Non modificare mai
questi file: la prossima esecuzione li sovrascrive.

## Un giocatore, qualsiasi maglia

Le squadre sono 203, e nessuno vuole 203 disegni dello stesso giocatore. Il PNG non contiene i colori finali. Ha
tre fasce, una sopra l'altra, e ogni pixel è una somma:

```text
color   = band 1 + kit * band2.red + skin * band2.green + hair * band2.blue
opacity = band3.red
```

La seconda fascia dice **quanta** maglia, pelle e capelli ci sono in ogni pixel. Un bordo metà maglia e metà
braccio riceve metà di ogni colore, quindi i bordi restano morbidi con qualsiasi maglia.

Gli altri canali della terza fascia contengono il posto del numero di maglia e lo scarpino che può perdersi.

`SpriteLibrary` dipinge una combinazione la prima volta che appare e conserva la texture per il resto della
sessione.

## Maglie che si distinguono

Rosso contro vinaccia è una cattiva idea su uno schermo piccolo. `Kit.Clash` misura la distanza tra due colori
in **CIE Lab**, uno spazio colore fatto per corrispondere a ciò che vede l'occhio. In RGB, due colori con la
stessa distanza possono sembrare vicinissimi o diversissimi.

La squadra di casa gioca con la prima maglia. Gli ospiti cambiano solo se i colori si confondono. Un test
controlla tutte le partite possibili.

## Movimento

- **Le gambe seguono la velocità.** L'animazione accelera con il giocatore, quindi nessuno pattina.
- **La profondità è ordine.** Le figure sono disegnate dalla più lontana alla più vicina.
- **Il terreno non cambia.** Macchie ed erba sono casuali, ma sempre con lo stesso seme: un campo è un luogo, e
  i luoghi non cambiano da un giorno all'altro.

## Trofei

I 32 trofei di `Rendering/TrophyArt.cs` non sono immagini. Ognuno è una lista di scatole, ovali e anelli sulla
stessa base di legno, che è ciò che fa sembrare un trofeo anche un frullatore. La ricetta è nel
[capitolo 3](../03-how-to/README.it.md).

## Effetti sonori

`Audio/ToneGenerator.cs` fa due cose:

- **Toni** che scivolano da un'altezza all'altra, con onda quadra (sala giochi) o triangolare (morbida).
- **Rumore filtrato:** uno scoppio quando è corto, una folla quando è lungo.

Il resto è combinazione. Questo è il gatto, che sale e poi scende:

```csharp
Add(SoundCue.Meow, Join(
    ToneGenerator.Generate(620f, 980f, 0.16f, Waveform.Triangle, 0.5f), ToneGenerator.Generate(980f, 560f, 0.42f, Waveform.Triangle, 0.5f)));
```

L'attacco dura 4 ms invece di 0. Senza, ogni suono comincerebbe con uno schiocco.

L'altezza e la posizione stereo cambiano a ogni chiamata: lo stesso effetto suona diverso sul lato sinistro del
campo e su quello destro.

## La banda che nessuno ha ingaggiato

La musica del menu è un ciclo di 16 battute, scritto nota per nota in `Audio/Music/MenuTheme.cs`:

- **Andamento di samba, 116 pulsazioni al minuto.** Il tamburo grande è più forte sul secondo movimento.
- **Armonia:** F, D7, Gm, C7, una delle sequenze più comuni dello stile.
- **Melodia:** solo note della scala di fa maggiore, mai sopra il G5, così non stanca.
- **Lo scherzo è in uno strumento.** La tromba arriva scivolando su ogni nota e non raggiunge l'ultima di due
  parti.

`SongRenderer` trasforma le note in campioni. Ciò che suona ancora alla fine del ciclo rientra all'inizio, quindi
la giunzione non si sente.

`MusicTests` protegge gli scherzi e le orecchie: ogni battuta è completa, la melodia resta nella scala e **solo**
le due note previste sono stonate.

## Senza scheda audio

Se non c'è un dispositivo audio, `AudioService` e `MusicService` restano in silenzio e il gioco continua. Il
suono non è mai un motivo per chiudersi.

Torna al [README](../../README.it.md)
