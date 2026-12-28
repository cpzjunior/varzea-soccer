| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 1. Arquitetura

Este capítulo explica **como o código está organizado e por quê**. Leia primeiro: os outros
supõem que você já sabe onde as coisas ficam.

## A regra principal: o Core não conhece o MonoGame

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

Tudo em `Core/` é C# puro. Ele usa `System.Numerics.Vector2`, nunca os tipos do MonoGame.
As setas apontam **para dentro** do Core, nunca para fora.

Por que isso importa:

- **Testável.** Uma partida inteira entre dois computadores roda dentro de um teste de unidade,
  sem janela (`Every_team_size_plays_a_whole_match`).
- **Reutilizável.** Jogo rápido, campeonato e carreira usam a mesma classe `Match`. Só as
  `MatchRules` mudam.
- **Repetível.** Toda a sorte de uma partida sai de uma semente. A mesma semente com os mesmos
  comandos repete a mesma partida (`The_same_seed_replays_the_same_match`).

## Pasta por pasta

| Pasta | O que mora ali | Equivalente em um sistema comercial |
|---|---|---|
| `Core/` | Partida, bola, jogadores, campos, pênaltis | Domínio |
| `Core/Ai/` | Como o computador joga e como seus companheiros ajudam | Serviços de domínio |
| `Core/Chaos/` | O diretor das piadas e suas criaturas | Serviços de domínio |
| `Core/Teams/` | Times, uniformes, força e campos de casa | Domínio (catálogo) |
| `Core/Championships/`, `Core/Career/` | Sorteios, tabelas, etapas, reputação | Domínio (outros agregados) |
| `Core/Events/` | O barramento de eventos e o que acontece na partida | Eventos de domínio |
| `Scenes/` | Uma classe por tela, narrador e jornal | Aplicação / controllers |
| `UI/` | O menu e a caixa de texto | Componentes de interface |
| `Rendering/` | Desenho, sprites, campos, troféus, temas | Infraestrutura (saída) |
| `Input/` | Teclado, mouse, controle e toque | Infraestrutura (entrada) |
| `Audio/` | Sons e música sintetizados por código | Infraestrutura |
| `Localization/` | Textos de `Content/Lang/*.json` | Infraestrutura |
| `Settings/` | Gravações em JSON | Infraestrutura (persistência) |
| `Platform/` | O que muda entre sistemas | Adaptadores (portas) |
| `VarzeaGame.cs` | Cria e conecta tudo | Raiz de composição (o `Program.cs` de uma API) |

Há um só projeto de jogo. As camadas são pastas e namespaces, não assemblies: basta para um jogo
deste tamanho e é mais simples de compilar.

## A vida de um quadro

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

O laço roda 60 vezes por segundo, com **passo fixo**. A física sempre recebe o mesmo 1/60 s, então
um computador lento não muda o resultado de um chute.

Ninguém move um jogador diretamente. O teclado, o controle e o computador preenchem o mesmo
`PlayerCommand` ("corra para lá, passe agora"), e a partida aplica os mesmos limites a todos.

## Eventos: quem reage não incomoda quem age

A partida não toca sons. Ela publica `GoalScored`, e quem se interessa assina: o som, o narrador,
a câmera, a torcida. Uma reação nova nunca mexe em `Core/Match.cs`.

O barramento em `Core/Events/EventBus.cs` é síncrono. Quando o `Publish` retorna, todos já
reagiram.

## Sempre atacando para a direita

No Core, o time do jogador é sempre o da esquerda e ataca para a direita a partida inteira. Os
times trocam de lado no segundo tempo **só na tela**: a `MatchScene` espelha o que a pessoa vê,
ouve e aperta. A física e o computador nunca precisam saber em que tempo estão.

## O que muda em relação a um sistema comercial

| Sistema comercial | Este jogo | Por quê |
|---|---|---|
| Requisições vêm e vão | Um **laço** roda 60 vezes por segundo | O mundo muda mesmo sem ninguém clicar |
| E/S assíncrona em tudo | Um quadro é **síncrono** | Ele precisa terminar em cerca de 16 ms |
| Repositórios, ORMs | Um arquivo JSON por objeto (`JsonFileStore<T>`) | Dados pequenos e locais |
| Serviços chamam uns aos outros | A partida **publica eventos** | Uma reação nova não mexe na partida |
| Contêiner de injeção de dependência | Uma **raiz de composição** escrita à mão | São poucos serviços: ligar às claras é mais fácil de seguir |

## Padrões e onde encontrá-los

| Padrão | Onde | Em uma frase |
|---|---|---|
| Máquina de estados | `Scenes/SceneManager.cs`, `MatchPhase` | Um estado por vez, com transições explícitas |
| Observer | `Core/Events/EventBus.cs` | Quem publica não conhece quem ouve |
| Strategy | `ISquadController`: `HumanSquad`, `CpuSquad` | A partida não sabe quem está jogando |
| Command | `PlayerCommand` | O controle diz o que quer; a partida decide o que acontece |
| Raiz de composição | `VarzeaGame.LoadContent` | Os serviços nascem em um só lugar |
| Regras como dados | `Pitch`, `Championship`, `CareerPath`, `TeamCatalog` | Novidade é uma linha nova, não código novo |
| Portas e adaptadores | `Platform/IGamePlatform.cs` | A tela pergunta "posso fechar?", nunca "isto é Windows?" |

São três adaptadores: `DesktopPlatform`, `WebPlatform` (`src/VarzeaSoccer.Web`) e `AndroidPlatform`
(`src/VarzeaSoccer.Android`). Os dois últimos projetos compilam os mesmos arquivos, porque cada um precisa
do próprio pacote do MonoGame.

## Gravações que nunca quebram o jogo

São quatro arquivos: `settings.json`, `championship.json`, `career.json` e `teams.json`. O
`JsonFileStore<T>` trata um arquivo ausente ou corrompido como novo, e cada tipo tem um `Sanitize`
que corrige valores impossíveis.

O código de JSON é gerado na compilação (`Settings/GameJson.cs`), porque a reflexão de sempre não
sobrevive às versões web e Android.

## Regras cobradas pela compilação

- **Avisos são erros.**
- **Sem usings implícitos:** cada arquivo lista o que usa.
- **Tipos de referência anuláveis:** o compilador aponta um possível `null`.
- **Documentação XML obrigatória:** um membro público sem `/// <summary>` não compila.

Próximo: [2. A partida](../02-match/README.pt-BR.md)
