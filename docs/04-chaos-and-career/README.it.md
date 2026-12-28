| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 4. Caos e carriera

Il gioco ha una regola sopra le altre: se qualcuno gioca un minuto senza ridere, ha fallito. Questo capitolo
mostra come il codice cerca di mantenere quella promessa, dentro la partita e tra una partita e l'altra.

## Un regista al posto dei dadi

Il modo più semplice di avere gag casuali è tirare un dado a ogni fotogramma. Non funziona: il caso mette
insieme tre gag e poi porta due minuti di niente.

`ChaosDirector` misura il **tempo dall'ultima gag**. Quando il silenzio è troppo lungo, ne comincia un'altra.

| Livello | Massimo tempo senza gag | Gag grandi per partita | Massimo tempo tra gli oggetti lanciati |
|---|---|---|---|
| `Serious` | Nessuna gag | 0 | Nessuno lancia niente |
| `Calm` | 30 s | 1 | 25 s |
| `Raiz` | 15 s | 3 | 8 s |
| `EndTimes` | 5 s | 8 | 3 s |

Il limite vero è sorteggiato tra il 60% e il 100% di questi numeri, così nessuno può prevederlo.

*Raiz* ("radice"), il livello predefinito, in gergo brasiliano è il modo autentico di fare le cose, senza
nessuna comodità.

## Regole di una buona gag

- **Non si ripete.** Nessuna delle due gag più recenti può essere scelta, e nemmeno l'ultima grande.
- **Quella grande avvisa.** Il telecronista la annuncia 1,6 s prima, abbastanza per leggere e scappare.
- **Quelle grandi sono distribuite.** La partita è divisa in fette, con una gag in ognuna, in un momento
  casuale.
- **Non segna mai un gol.** Le creature prendono la palla, la bloccano e buttano giù la gente. Solo i
  giocatori la mettono in rete.

Il gatto è ospite d'onore: ogni partita in *Raiz* ne ha uno.

## Il telecronista

`Scenes/Narrator.cs` commenta tutto con la massima serietà. Tre idee lo mantengono divertente:

- **Un mazzo di carte.** Una battuta torna solo dopo tutte le altre del suo argomento (`LineDeck`). Il mazzo
  sopravvive alla partita.
- **Priorità.** Le chiacchiere non interrompono un gol.
- **La chiave, non il testo.** Il telecronista conserva `say.Goal.3`, quindi cambiare lingua cambia la battuta
  già sullo schermo.

## Il giornale

Dopo la partita, `Scenes/Headlines.cs` decide qual è la notizia. Un trofeo vinto è sempre la notizia. Rigori,
golden gol, sorprese e goleade lo sono il 60% delle volte: se lo fossero sempre, chi vince largo leggerebbe per
sempre le stesse quattro frasi.

Una sorpresa richiede una differenza di almeno 12 punti di forza.

## Campionati come dati

Un `Championship` è una riga: i gironi, se c'è l'eliminazione diretta e le quote di ogni paese.
`ChampionshipRun` ne conserva uno in corso e sa tre cose:

- **Sorteggio:** nei gironi, le squadre dello stesso paese sono il più possibile separate.
- **Calendario:** tutti giocano contro tutti con il **metodo del cerchio**. Una squadra resta ferma e le altre
  le girano intorno, un posto per giornata.
- **Eliminazione diretta:** le due squadre di un girone vanno in metà opposte, quindi possono ritrovarsi solo
  in finale.

Le partite degli altri arrivano da `ScoreSimulator`, che usa la forza delle squadre (vedi il
[capitolo 2](../02-match/README.it.md)). Se vieni eliminato, il resto del campionato succede tutto insieme.

## La scala della carriera

Le sei tappe sono uguali per i nove paesi. Ogni riga ha il campionato, la reputazione richiesta, il
moltiplicatore e il livello degli avversari:

```csharp
new(first, 0, 1, 0f),
new(cup, 50, 2, 0.5f),
new(league, 150, 2, 0.9f),
new(continentalCup, 400, 3, 1.3f),
new(continentalLeague, 800, 4, 1.6f),
new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
```

Il livello va da 0 (è venuto per la grigliata) a 2 (quasi professionista), e la forza di ogni avversario
aggiunge o toglie ancora qualcosa.

## La reputazione non scende mai

| Che cosa è successo | Punti |
|---|---|
| Vittoria | 10 |
| Pareggio | 4 |
| Sconfitta | 2 |
| Vittoria senza subire gol | +5 |
| Titolo | +25 |

Il totale è moltiplicato per la tappa. **Anche le sconfitte contano**, di proposito: chi continua a perdere va
avanti lo stesso, e nessuno resta bloccato.

L'eccezione è l'ultima tappa. Il mondiale richiede un invito, che arriva solo al campione della quinta.

Il test `Every_career_reaches_the_end_sooner_or_later` simula carriere di giocatori bravi e scarsi per
dimostrarlo.

## Anche la storia è un dato

Nessun testo è nel codice. Le chiavi seguono il paese e il campionato:

| Chiave | Quando appare |
|---|---|
| `chapter.BR.CopaBrasil.title` e `.text` | La prima volta che comincia la tappa |
| `epilogue.BR.CopaBrasil` | La prima volta che vinci il titolo, per collegare il capitolo successivo |
| `chapter.BR.End.title` e `.text` | Dopo il titolo mondiale |

Così ogni paese ha la sua storia, con sette capitoli, e il codice che le mostra è uno solo.
`Scenes/TrophyScene.cs` si occupa della cerimonia, nella carriera e negli altri campionati.

Avanti: [5. Arte e audio](../05-art-and-audio/README.it.md)
