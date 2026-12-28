| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 5. Arte e áudio

Não há desenho feito à mão nem som gravado neste projeto. **Tudo sai de código**, e este capítulo
mostra como.

## Sprites desenhados por um script

```bash
pip install numpy pillow
python scripts/build-sprites.py
```

O `scripts/build-sprites.py` desenha cada figura como uma lista de formas simples (elipses, cápsulas
e polígonos), de trás para a frente. Cada forma ganha três detalhes, sempre medidos na tela:

- um contorno;
- uma sombra embaixo, à direita;
- uma luz em cima, à esquerda.

Assim, um jogador que gira no ar continua iluminado do mesmo lado.

O desenho é feito **8 vezes maior** e depois vira uma média. É daí que vêm as bordas suaves.

O resultado vai para `Content/Sprites/`: um PNG com os quadros e um JSON que diz onde eles estão.
Nunca edite esses arquivos: a próxima execução escreve por cima.

## Um jogador, qualquer uniforme

São 203 times, e ninguém quer 203 desenhos do mesmo jogador. O PNG não guarda as cores finais. Ele tem
três faixas, uma em cima da outra, e cada pixel é uma soma:

```text
color   = band 1 + kit * band2.red + skin * band2.green + hair * band2.blue
opacity = band3.red
```

A segunda faixa diz **quanto** de uniforme, pele e cabelo há em cada pixel. Uma borda que é metade
camisa e metade braço recebe metade de cada cor, então as bordas ficam suaves com qualquer uniforme.

Os outros canais da terceira faixa guardam o lugar do número da camisa e a chuteira que pode se
perder.

O `SpriteLibrary` pinta uma combinação na primeira vez que ela aparece e guarda a textura pelo resto
da sessão.

## Uniformes que não se confundem

Vermelho contra vinho é má ideia em uma tela pequena. O `Kit.Clash` mede a distância entre duas cores
no **CIE Lab**, um espaço de cores feito para combinar com o que o olho vê. No RGB, duas cores com a
mesma distância podem parecer muito próximas ou muito diferentes.

O time da casa joga com o primeiro uniforme. O visitante só troca se as cores se confundem. Um teste
confere todos os confrontos possíveis.

## Movimento

- **As pernas seguem a velocidade.** A animação acelera com o jogador, então ninguém patina.
- **Profundidade é ordem.** As figuras são desenhadas da mais distante para a mais próxima.
- **O chão não muda.** Manchas e mato são aleatórios, mas sempre com a mesma semente: um campo é um
  lugar, e lugares não mudam de um dia para o outro.

## Troféus

Os 32 troféus de `Rendering/TrophyArt.cs` não são imagens. Cada um é uma lista de caixas, ovais e
anéis sobre a mesma base de madeira, que é o que faz um liquidificador parecer troféu. A receita está
no [capítulo 3](../03-how-to/README.pt-BR.md).

## Efeitos sonoros

O `Audio/ToneGenerator.cs` faz duas coisas:

- **Tons** que deslizam de uma altura para outra, com onda quadrada (fliperama) ou triangular (suave).
- **Ruído filtrado:** um estouro quando é curto, uma torcida quando é longo.

O resto é combinação. Este é o gato, que sobe e depois desce:

```csharp
Add(SoundCue.Meow, Join(
    ToneGenerator.Generate(620f, 980f, 0.16f, Waveform.Triangle, 0.5f), ToneGenerator.Generate(980f, 560f, 0.42f, Waveform.Triangle, 0.5f)));
```

O ataque dura 4 ms em vez de 0. Sem ele, cada som começaria com um estalo.

A altura e a posição no estéreo mudam a cada chamada: o mesmo efeito soa diferente no lado esquerdo e
no direito do campo.

## A banda que ninguém contratou

A música do menu é um laço de 16 compassos, escrito nota por nota em `Audio/Music/MenuTheme.cs`:

- **Levada de samba, 116 batidas por minuto.** O surdo é mais forte no segundo tempo.
- **Harmonia:** F, D7, Gm, C7, uma das sequências mais comuns do estilo.
- **Melodia:** só notas da escala de fá maior, nunca acima do G5, para não cansar.
- **A piada está em um instrumento.** O trompete chega escorregando em cada nota e não alcança a
  última de duas partes.

O `SongRenderer` transforma as notas em amostras. O que ainda soa no fim do laço dá a volta e entra no
começo, então a emenda não se ouve.

O `MusicTests` protege as piadas e os ouvidos: todo compasso está completo, a melodia fica na escala e
**só** as duas notas planejadas desafinam.

## Sem placa de som

Se não há dispositivo de áudio, o `AudioService` e o `MusicService` ficam em silêncio e o jogo
continua. Som nunca é motivo para fechar.

Voltar ao [README](../../README.pt-BR.md)
