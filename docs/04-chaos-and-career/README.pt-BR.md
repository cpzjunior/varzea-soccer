| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 4. Caos e carreira

O jogo tem uma regra acima das outras: se alguém joga um minuto sem rir, ele falhou. Este capítulo
mostra como o código tenta cumprir essa promessa, dentro da partida e entre as partidas.

## Um diretor em vez de dados

O jeito mais simples de ter piadas aleatórias é jogar um dado a cada quadro. Não funciona: o acaso
junta três piadas e depois traz dois minutos de nada.

O `ChaosDirector` mede o **tempo desde a última piada**. Quando o silêncio é longo demais, ele começa
outra.

| Nível | Maior tempo sem piada | Piadas grandes por partida | Maior tempo entre objetos jogados |
|---|---|---|---|
| `Serious` | Sem piadas | 0 | Ninguém joga nada |
| `Calm` | 30 s | 1 | 25 s |
| `Raiz` | 15 s | 3 | 8 s |
| `EndTimes` | 5 s | 8 | 3 s |

O limite real é sorteado entre 60% e 100% desses números, para ninguém conseguir prever.

*Raiz*, o nível padrão, é a gíria brasileira para o jeito autêntico, sem conforto nenhum.

## Regras de uma boa piada

- **Não se repete.** Nenhuma das duas piadas mais recentes pode ser escolhida, nem a última grande.
- **A grande avisa.** O narrador anuncia 1,6 s antes, o bastante para ler e correr.
- **As grandes ficam espalhadas.** A partida é dividida em fatias, com uma em cada, em um momento
  sorteado.
- **Nunca faz gol.** As criaturas pegam a bola, bloqueiam e derrubam gente. Só jogador põe a bola na
  rede.

O gato é convidado de honra: toda partida no *Raiz* tem um.

## O narrador

O `Scenes/Narrator.cs` comenta tudo com a maior seriedade. Três ideias mantêm a graça:

- **Um baralho.** Uma fala só volta depois de todas as outras do assunto (`LineDeck`). O baralho
  sobrevive à partida.
- **Prioridades.** Conversa fiada não interrompe gol.
- **A chave, não o texto.** O narrador guarda `say.Goal.3`, então trocar o idioma troca a fala que já
  está na tela.

## O jornal

Depois da partida, o `Scenes/Headlines.cs` decide qual é a notícia. Título é sempre a notícia.
Pênaltis, gol de ouro, zebra e goleada são a notícia em 60% das vezes: se fossem sempre, quem vence
de muito leria as mesmas quatro frases para sempre.

Uma zebra exige diferença de pelo menos 12 pontos de força.

## Campeonatos como dados

Um `Championship` é uma linha: os grupos, se há mata-mata e as cotas de cada país. O
`ChampionshipRun` guarda um em andamento e sabe três coisas:

- **Sorteio:** nos grupos, times do mesmo país ficam o mais separados possível.
- **Tabela:** todos jogam contra todos pelo **método do círculo**. Um time fica parado e os outros
  giram em volta dele, uma cadeira por rodada.
- **Mata-mata:** os dois times de um grupo vão para metades opostas, então só podem se encontrar de
  novo na final.

As partidas dos outros vêm do `ScoreSimulator`, que usa a força dos times (veja o
[capítulo 2](../02-match/README.pt-BR.md)). Se você é eliminado, o resto do campeonato acontece de uma vez.

## A escada da carreira

As seis etapas são iguais para os nove países. Cada linha tem o campeonato, a reputação exigida, o
multiplicador e o nível dos adversários:

```csharp
new(first, 0, 1, 0f),
new(cup, 50, 2, 0.5f),
new(league, 150, 2, 0.9f),
new(continentalCup, 400, 3, 1.3f),
new(continentalLeague, 800, 4, 1.6f),
new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
```

O nível vai de 0 (veio pelo churrasco) a 2 (quase virou profissional), e a força de cada adversário
ainda soma ou subtrai.

## A reputação nunca diminui

| O que aconteceu | Pontos |
|---|---|
| Vitória | 10 |
| Empate | 4 |
| Derrota | 2 |
| Vitória sem levar gol | +5 |
| Título | +25 |

O total é multiplicado pela etapa. **Derrota também conta**, de propósito: quem só perde ainda
avança, e ninguém fica preso.

A exceção é a última etapa. O mundial precisa de um convite, que só chega para o campeão da quinta.

O teste `Every_career_reaches_the_end_sooner_or_later` simula carreiras de jogadores bons e ruins para
provar isso.

## A história também é dado

Nenhum texto está no código. As chaves seguem o país e o campeonato:

| Chave | Quando aparece |
|---|---|
| `chapter.BR.CopaBrasil.title` e `.text` | Na primeira vez que a etapa começa |
| `epilogue.BR.CopaBrasil` | Na primeira vez que você ganha o título, ligando ao próximo capítulo |
| `chapter.BR.End.title` e `.text` | Depois do título mundial |

Assim, cada país tem a própria história, com sete capítulos, e o código que mostra todas é um só. O
`Scenes/TrophyScene.cs` cuida da cerimônia, na carreira e nos outros campeonatos.

Próximo: [5. Arte e áudio](../05-art-and-audio/README.pt-BR.md)
