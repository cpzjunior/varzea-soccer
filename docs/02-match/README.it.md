| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 2. La partita

Questo capitolo parla di `Core/Match.cs` e dei suoi vicini: la palla, i passaggi, i campi e il computer.

## Unità

Il Core misura in **unità di campo**: ognuna è un pixel dello schermo da 1280x720. L'origine è l'angolo in
alto a sinistra; X cresce verso destra e Y verso il basso. Il campo di terra misura 1100 x 520.
`Rendering/PitchView.cs` converte verso lo schermo.

La palla ha una posizione a terra **e un'altezza**. Basta per cross, colpi di testa e tiri sopra la
traversa, senza un motore 3D.

## La palla non salta mai niente

Un tiro forte percorre più di 14 unità per fotogramma, quasi la larghezza della palla. Se le percorresse in
un colpo solo, potrebbe attraversare una gamba senza toccarla (*tunneling*).

`MoveLooseBall` taglia il fotogramma in piccoli passi, mai più lunghi di 3/4 del raggio, e controlla
recinzioni, mucche e giocatori in ognuno. A una palla lenta basta un passo, a un tiro forte ne servono tre.

## Un passaggio che arriva

Il terreno frena la palla con un **attrito esponenziale**: ogni secondo perde una frazione della sua
velocità. C'è una conseguenza utile: la velocità persa dipende solo dalla distanza.

> velocità finale = velocità iniziale − attrito × distanza

Quindi la velocità iniziale che fa arrivare bene un passaggio è una sola riga:

```csharp
private float PassSpeed(float distance) => Math.Clamp(distance * CurrentDrag() + PassArrivalSpeed, 380f, 780f);
```

Il compagno sta correndo, quindi il passaggio deve andare dove **sarà**. Ma il tempo di volo dipende dal
posto, e il posto dal tempo. Tre giri di approssimazione bastano:

```csharp
var target = mate.Position;
for (var i = 0; i < 3; i++)
{
    var distance = Vector2.Distance(Ball.Position, target);
    var flight = distance / ((PassSpeed(distance) + PassArrivalSpeed) / 2f);
    target = Rules.Pitch.Clamp(mate.Position + mate.Velocity * flight, 30f);
}
```

`BestReceiver` sceglie chi lo riceve. Il voto migliore va a chi è nella direzione della levetta, vicino e
smarcato. Un avversario sulla strada costa caro.

## Tiri, cross e colpi di testa

- **Tiro:** tenere premuto il pulsante lo carica in circa 0,8 s. La carica rallenta verso la fine, e oltre
  il 92% la palla sale troppo e di solito passa sopra la traversa: la forza senza controllo ha un prezzo.
- **Aiuto alla mira:** vicino alla porta, la parte verticale della levetta sceglie l'angolo, e basta una
  leggera inclinazione. Si spegne solo se il giocatore punta all'indietro.
- **Cross:** prima viene il tempo di volo, tra 0,95 e 1,4 s. La velocità verso l'alto è
  `gravità × tempo ÷ 2`, che fa scendere la palla al momento giusto.
- **Colpo di testa:** il pulsante apre una finestra di 0,32 s. Se la palla non arriva, il giocatore colpisce
  il vento e cade.

## Recuperare la palla

| Azione | Come funziona | Prezzo |
|---|---|---|
| Stare vicino | Ruba dopo 0,42 s | Nessuno |
| Marcare (tenere il tiro) | Insegue la palla e ruba 1,6 volte più in fretta | Nessuno |
| Scivolata | Prende la palla e butta giù l'avversario | Tutta la squadra aspetta 4 s per la successiva; chi sbaglia passa 1 s a terra |

Non esistono falli.

Una finta al momento giusto batte una scivolata. Insistere con le finte senza riposo finisce a terra.

## I campi sono dati

Un campo è un `Pitch`. Le regole leggono questi numeri invece di costanti:

| Campo | Dimensioni | Rimbalzo | Attrito | Mucche |
|---|---|---|---|---|
| Terra battuta (`Dirt`) | 1100 x 520 | 0,78 | 0,85 | 1 |
| Pascolo (`Pasture`) | 1100 x 520 | 0,60 | 1,50 | 3 |
| Il Recinto (`Cage`) | 780 x 400 | 0,96 | 0,70 | 0 |
| Campo Allagato (`Flood`) | 1100 x 520 | 0,70 | 0,95 | 1 |
| Campetto di Cemento (`Concrete`) | 1040 x 490 | 0,92 | 0,50 | 0 |
| Stadio Abbandonato (`Ruin`) | 1210 x 540 | 0,55 | 1,05 | 1 |

*Rimbalzo* è la velocità che la palla conserva dopo aver colpito la recinzione. *Attrito* è quanto il
terreno la trattiene.

Il campo allagato ha anche delle **pozzanghere**, che sono ellissi. Nell'acqua la palla ha un attrito di 4,5
e le persone corrono al 68% della velocità. Chi arriva di corsa ha il 10% di probabilità di cadere.

## Come pensa il computer

`CpuSquad` gioca per una squadra intera. Ogni giocatore **pensa** poche volte al secondo e, tra un pensiero e
l'altro, continua a correre verso l'ultimo posto scelto. Quel ritardo è gran parte della difficoltà: una
mente lenta segue una palla vecchia.

- **Con la palla:** tirare, crossare, passare o correre verso la porta, in quest'ordine.
- **Senza palla:** i più vicini la inseguono, il successivo copre la strada verso la porta, e gli altri
  marcano o tengono la formazione, che scivola con la palla.
  Se ce l'ha la squadra, ognuno cerca intorno al suo posto un punto con spazio, passaggio libero e
  senza compagni vicini.
- **Portiere:** sta tra la palla e la porta, e si tuffa con un errore nella previsione, che
  diminuisce mentre la palla viaggia. Nell'area piccola non c'è tempo: sceglie un lato. Rinvia verso
  chi è almeno il 30% del campo più avanti.

Un `CpuProfile` contiene i numeri di un livello:

| | `Rookie` (facile) | `Regular` (medio) | `Legend` (difficile) |
|---|---|---|---|
| Tempo tra i pensieri | 0,38 s | 0,20 s | 0,11 s |
| Massimo errore di mira | 117 | 61 | 40 |
| Quanti inseguono la palla | 1 | 1 | 2 |
| Velocità senza palla | 81% | 94% | 98% |

`CpuProfile.At(1.3f)` mescola i due livelli più vicini. Così la carriera diventa difficile a poco a poco.

`HumanSquad` usa lo stesso `CpuSquad` per i tuoi compagni e sostituisce solo il comando del giocatore che
controlli.

Senza palla, `HumanSquad` sceglie chi controlli in base alla distanza da dove la palla **sta andando**, e
preferisce chi si trova tra lei e la tua porta. Ogni pressione passa al giocatore successivo. Il gioco cambia
anche da solo quando il tuo cade, o quando un altro è molto più vicino, ma mai subito dopo una pressione.

## Forza

Ogni squadra ha una forza da 0 a 100. La media è 60, e `Core/Teams/TeamStrength.cs` decide quanto vale:

- **Gambe e tiri:** fino al 6% più veloci o più lenti. La velocità dei passaggi non cambia.
- **Computer:** fino a 0,4 di livello più sveglio o più lento. Vale anche per i tuoi compagni.

Il corpo cambia poco di proposito: una persona deve sempre poter battere una squadra migliore.

Le partite che nessuno guarda non vengono giocate. `ScoreSimulator` sorteggia i gol con una **distribuzione di
Poisson**, che descrive eventi rari che possono capitare in qualsiasi momento. Due squadre uguali fanno in
media 1,5 gol a testa. Con 20 punti di differenza, circa 2,1 contro 1,1. La favorita di solito vince, e a
volte no.

Un'opzione spegne la forza, e allora tutti hanno 60.

Avanti: [3. Ricette](../03-how-to/README.it.md)
