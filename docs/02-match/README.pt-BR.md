| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 2. A partida

Este capítulo é sobre o `Core/Match.cs` e seus vizinhos: a bola, os passes, os campos e o
computador.

## Unidades

O Core mede em **unidades de campo**: cada uma é um pixel da tela de 1280x720. A origem é o canto
superior esquerdo; X cresce para a direita e Y para baixo. O campo de terra tem 1100 x 520.
`Rendering/PitchView.cs` converte para a tela.

A bola tem uma posição no chão **e uma altura**. Isso basta para cruzamentos, cabeceios e chutes
por cima do gol, sem motor 3D.

## A bola nunca pula por cima de nada

Um chute forte anda mais de 14 unidades por quadro, quase a largura da bola. Se ela andasse tudo
de uma vez, poderia atravessar uma perna sem encostar (*tunneling*).

O `MoveLooseBall` corta o quadro em passos pequenos, nunca maiores que 3/4 do raio, e testa
alambrado, vacas e jogadores em cada um. Uma bola lenta precisa de um passo, e um chute forte, de
três.

## Um passe que chega

O chão freia a bola com **arrasto exponencial**: ela perde uma fração da velocidade por segundo.
Isso traz uma consequência útil: a velocidade perdida depende só da distância.

> velocidade no fim = velocidade inicial − arrasto × distância

Então a velocidade inicial que faz um passe chegar bem é uma linha só:

```csharp
private float PassSpeed(float distance) => Math.Clamp(distance * CurrentDrag() + PassArrivalSpeed, 380f, 780f);
```

O companheiro está correndo, então o passe precisa ir para onde ele **vai estar**. Mas o tempo de
voo depende do lugar, e o lugar, do tempo. Três rodadas de palpite resolvem:

```csharp
var target = mate.Position;
for (var i = 0; i < 3; i++)
{
    var distance = Vector2.Distance(Ball.Position, target);
    var flight = distance / ((PassSpeed(distance) + PassArrivalSpeed) / 2f);
    target = Rules.Pitch.Clamp(mate.Position + mate.Velocity * flight, 30f);
}
```

O `BestReceiver` escolhe quem recebe. A melhor nota é de quem está na direção do direcional, perto
e livre. Um adversário no caminho custa caro.

## Chutes, cruzamentos e cabeceios

- **Chute:** segurar o botão carrega em cerca de 0,8 s. A carga fica mais lenta perto do fim e, acima de
  92%, a bola sobe demais e costuma passar por cima do gol: força sem controle tem preço.
- **Ajuda na mira:** perto do gol, a parte vertical do direcional escolhe o canto, e uma inclinação leve
  basta. Ela só desliga se o jogador aponta para trás.
- **Cruzamento:** o tempo de voo vem primeiro, entre 0,95 e 1,4 s. A velocidade para cima é
  `gravidade × tempo ÷ 2`, que faz a bola cair na hora certa.
- **Cabeceio:** o botão abre uma janela de 0,32 s. Se a bola não vem, o jogador cabeceia o vento
  e cai.

## Recuperar a bola

| Ação | Como funciona | Preço |
|---|---|---|
| Ficar perto | Rouba depois de 0,42 s | Nenhum |
| Marcar (segurar o chute) | Persegue a bola e rouba 1,6 vez mais rápido | Nenhum |
| Carrinho | Toma a bola e derruba o adversário | O time inteiro espera 4 s pelo próximo; quem erra passa 1 s no chão |

Não existe falta.

Um corte na hora certa vence um carrinho. Insistir nos cortes sem descanso acaba no chão.

## Campos são dados

Um campo é um `Pitch`. As regras leem estes números em vez de constantes:

| Campo | Tamanho | Quique | Arrasto | Vacas |
|---|---|---|---|---|
| Terrão (`Dirt`) | 1100 x 520 | 0,78 | 0,85 | 1 |
| Pasto (`Pasture`) | 1100 x 520 | 0,60 | 1,50 | 3 |
| Cercadinho (`Cage`) | 780 x 400 | 0,96 | 0,70 | 0 |
| Campo da Enchente (`Flood`) | 1100 x 520 | 0,70 | 0,95 | 1 |
| Quadra de Cimento (`Concrete`) | 1040 x 490 | 0,92 | 0,50 | 0 |
| Estádio Abandonado (`Ruin`) | 1210 x 540 | 0,55 | 1,05 | 1 |

*Quique* é a velocidade que a bola mantém depois de bater no alambrado. *Arrasto* é quanto o chão
segura a bola.

O campo alagado também tem **poças**, que são elipses. Na água, a bola tem arrasto de 4,5 e as
pessoas correm a 68% da velocidade. Quem chega correndo tem 10% de chance de cair.

## Como o computador pensa

O `CpuSquad` joga por um time inteiro. Cada jogador **pensa** algumas vezes por segundo e, entre um
pensamento e outro, continua correndo para o último lugar que escolheu. Esse atraso é a maior parte
da dificuldade: uma cabeça lenta segue uma bola velha.

- **Com a bola:** chutar, cruzar, passar ou correr para o gol, nessa ordem.
- **Sem a bola:** os mais próximos perseguem, o seguinte cobre o caminho do gol, e os outros marcam
  ou mantêm a formação, que desliza com a bola.
  Com a posse do time, cada um procura em volta do seu lugar um ponto com espaço, passe livre e sem
  colega por perto.
- **Goleiro:** fica entre a bola e o gol e pula com um erro no palpite, que diminui enquanto a
  bola viaja. Na pequena área não dá tempo: ele escolhe um lado. Chuta para quem está pelo menos 30%
  do campo à frente.

Um `CpuProfile` guarda os números de um nível:

| | `Rookie` (fácil) | `Regular` (médio) | `Legend` (difícil) |
|---|---|---|---|
| Tempo entre pensamentos | 0,38 s | 0,20 s | 0,11 s |
| Maior erro de mira | 117 | 61 | 40 |
| Quantos perseguem a bola | 1 | 1 | 2 |
| Velocidade sem a bola | 81% | 94% | 98% |

`CpuProfile.At(1.3f)` mistura os dois níveis mais próximos. É assim que a carreira fica difícil aos
poucos.

O `HumanSquad` usa o mesmo `CpuSquad` para os seus companheiros e troca só o comando do jogador que
você controla.

Sem a bola, o `HumanSquad` escolhe quem você controla pela distância até onde a bola **vai chegar**, e
prefere quem está entre ela e o seu gol. Cada aperto passa para o próximo jogador. O jogo também troca
sozinho quando o seu cai, ou quando outro está bem mais perto, mas nunca logo depois de um aperto.

## Força

Cada time tem uma força de 0 a 100. A média é 60, e `Core/Teams/TeamStrength.cs` decide quanto ela
vale:

- **Pernas e chutes:** até 6% mais rápidos ou mais lentos. A velocidade dos passes não muda.
- **Computador:** até 0,4 de um nível mais esperto ou mais lento. Vale também para os seus
  companheiros.

O corpo muda pouco de propósito: uma pessoa sempre precisa ter chance contra um time melhor.

As partidas que ninguém vê não são jogadas. O `ScoreSimulator` sorteia os gols com uma
**distribuição de Poisson**, que descreve eventos raros que podem acontecer a qualquer momento. Dois
times iguais fazem em média 1,5 gol cada. Com 20 pontos de diferença, cerca de 2,1 contra 1,1. O
favorito costuma vencer, e às vezes não vence.

Uma opção desliga a força, e aí todos ficam com 60.

Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
