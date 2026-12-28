| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# Varzea Soccer: Inglourious Ballers

Um jogo de futebol arcade pastelão feito com MonoGame (C#/.NET). Leve um time de bairro do
churrasco de domingo ao título mundial, em campo de terra, com uma vaca no meio e nenhum juiz
à vista.

Este é um **jogo didático**, feito com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): o
código é todo documentado, e [esta tabela](#aprenda-com-o-código) mostra por onde começar a ler.

## O que é várzea?

**Várzea** é a terra plana na beira do rio, aquela que alaga quando chove. Foi em campos assim,
há mais de cem anos, que o futebol de bairro cresceu no Brasil, e o nome ficou. Futebol de
várzea é campo de terra, time de amigos, domingo, churrasco e ninguém responsável por nada.

Na gíria, "virou várzea" é quando ninguém mais manda em nada. O jogo honra os dois sentidos.

## Recursos

- **Futebol arcade:** passe, cruzamento, cabeçada, chute com força, carrinho, corte e
  corta-luz, com 3 a 7 jogadores por lado. Não tem falta: tem lição de vida.
- **Uma vaca:** ela mora ali. Bloqueia chute e pode levar caneta.
- **Caos em quatro níveis:** cachorro que rouba a bola, estouro da boiada, goleiro no telefone,
  chinelada de mãe, abelhas, melancia no lugar da bola, ambulância sem freio e mais.
- **Seis campos:** terrão, pasto com três vacas, cercadinho entre duas casas, campo da enchente,
  quadra de cimento e estádio abandonado. Nos campeonatos, cada time tem o seu.
- **203 times de 24 países:** cada um com a sua piada, falas do narrador, provocações e uma
  **força** de 0 a 100, que pode ser desligada.
- **Carreira com história:** nove países (Brasil, Argentina, Itália, Inglaterra, Espanha,
  Portugal, França, Alemanha e Holanda), seis etapas em cada um, do churrasco do bairro ao
  mundial. Ganhe **reputação** para abrir a próxima etapa; até derrota conta.
- **23 campeonatos:** copas, ligas, grupos com mata-mata, gol de ouro e pênaltis. Cada um
  tem o seu troféu, de um liquidificador a um balde.
- **Editor de times:** mude nome, uniformes, força, descrição, falas do narrador e provocações de
  qualquer time. Limites, em caracteres: nome 32, sigla 3, descrição 130, fala do narrador 75,
  provocação 28.
- **Favoritos:** o time do coração e o freguês, já escolhidos ao abrir uma partida rápida.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch), volumes, tela cheia,
  4 temas de cores e chaves para os efeitos de movimento e para as provocações.
- **Sem arquivos de som:** efeitos e música do menu são sintetizados em código.

Os times são paródias e trocadilhos. O jogo não tem ligação com nenhum clube real.

## Screenshots

As telas estão em inglês; o jogo também está em português.

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/stampede.png" alt="Estouro da boiada"><br><sub>Estouro da boiada</sub></td>
<td align="center"><img src="docs/media/images/drone.png" alt="Drone com recado"><br><sub>Drone com recado</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/keeper-on-the-phone.png" alt="Goleiro no telefone"><br><sub>Goleiro no telefone</sub></td>
<td align="center"><img src="docs/media/images/goal.png" alt="Gol, e a faixa da torcida"><br><sub>Gol, e a faixa da torcida</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Resultado da partida"><br><sub>Resultado da partida</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/career.png" alt="Carreira"><br><sub>Carreira</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="Campeonato"><br><sub>Campeonato</sub></td>
<td align="center"><img src="docs/media/images/team-editor.png" alt="Editor de times"><br><sub>Editor de times</sub></td>
</tr>
</table>

## Vídeos

> **Nota:** os vídeos não têm som. O MonoGame não expõe a saída de áudio já mixada, então o gravador do jogo (F3) captura só a imagem.

Clique em uma imagem para abrir o vídeo.

<table>
<tr>
<td align="center"><a href="docs/media/videos/chaos.mp4"><img src="docs/media/images/video-chaos.png" alt="Uma ambulância sem freio"></a><br><sub>▶ Uma ambulância sem freio</sub></td>
<td align="center"><a href="docs/media/videos/goal.mp4"><img src="docs/media/images/video-goal.png" alt="Um gol, na hora certa"></a><br><sub>▶ Um gol, na hora certa</sub></td>
<td align="center"><a href="docs/media/videos/career.mp4"><img src="docs/media/images/video-career.png" alt="Carreira: capítulo 2"></a><br><sub>▶ Carreira: capítulo 2</sub></td>
</tr>
</table>

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/VarzeaSoccer` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/VarzeaSoccer.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/VarzeaSoccer.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

Para gravar vídeo, o [ffmpeg](https://ffmpeg.org) precisa estar no PATH.

## Executar

```bash
dotnet run --project src/VarzeaSoccer
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`)
e gera as fontes.

## Como jogar

| | Teclado | Gamepad |
|---|---|---|
| Correr | Setas | Analógico esquerdo ou direcional |
| Passar / trocar de jogador | S | A |
| Chutar (segure para dar força) / cabecear / marcar | D | B |
| Cruzar / carrinho | A | X |
| Corte | Z | Y |
| Corta-luz (deixar o passe seguir) | X | LB |
| Menus | Setas, Enter, Esc ou o mouse | Direcional, A, B |
| Pausa | Esc ou P | Start |
| Tela cheia | F11 ou Alt+Enter | — |
| Screenshot | F2 | — |
| Gravar vídeo (precisa do ffmpeg, sem som) | F3 | — |

Para dar uma caneta na vaca, aperte o passe de frente para ela, com a bola.

Em builds Debug, **F9** vence e **F10** perde a partida atual, útil para explorar os capítulos
finais da carreira.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Como o código está organizado, a vida de um quadro, eventos e padrões |
| [2. A partida](docs/02-match/README.pt-BR.md) | Física da bola, passes, campos, como o computador pensa e a força dos times |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Passo a passo: um time, um campeonato, um campo, uma piada, um idioma... |
| [4. Caos e carreira](docs/04-chaos-and-career/README.pt-BR.md) | O diretor das piadas, o narrador, sorteios, reputação e a história como dados |
| [5. Arte e áudio](docs/05-art-and-audio/README.pt-BR.md) | Sprites, troféus, sons e música feitos por código |

Regras garantidas pelo build: warnings são erros, sem implicit usings, nullable reference
types e **documentação XML obrigatória** em todo membro público.

## Release

`scripts/publish.ps1` (PowerShell 7.4 ou mais novo) roda os testes e gera um pacote autocontido
por sistema em `artifacts/release/<versão>/`.

## Contribuição e licença

Contribuições são bem-vindas: veja o [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob
a [licença MIT](LICENSE).

## Créditos

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), ambas sob a SIL Open Font License (veja `src/VarzeaSoccer/Content/Fonts`).
Sprites, música e efeitos sonoros: originais, gerados por código.
