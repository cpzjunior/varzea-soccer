| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns. Duas regras valem para todas:

- Um texto novo entra em **todos** os arquivos de `Content/Lang/`: `en`, `pt-BR`, `es`, `it` e
  `de`.
- Rode `dotnet test` no final. Ele lista os textos que faltam, então dá para começar pelos dados e
  deixar os testes dizerem o resto.

## Adicionar um time

1. Adicione uma linha em `Core/Teams/TeamCatalog.cs`, junto dos outros do mesmo país: sigla, nome,
   país, primeiro uniforme, segundo uniforme e força.

```csharp
new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White, 73),
```

2. Adicione os textos: `team.TAG.about` (até 130 caracteres), `say.team.TAG.0` a `.2` para o
   narrador (até 75) e `taunt.TAG.0` a `.2` para a torcida (até 28).
3. Se ele não joga na terra, coloque a sigla em `Core/Teams/HomeGrounds.cs`.
4. Atualize os números em `There_are_203_teams_and_the_ones_of_a_country_are_together`.

A sigla tem três letras e nunca muda, porque as gravações a usam. O nome segue as
[regras de humor](../../CONTRIBUTING.pt-BR.md): nada de clubes reais.

## Adicionar um país

1. Adicione o texto `country.XX`, com o código de duas letras.
2. Adicione os times, juntos no catálogo.
3. Coloque o código nas cotas de `Core/Championships/Championship.cs`, ou os times só vão jogar
   partidas rápidas.

## Adicionar um campeonato

1. Adicione um valor em `ChampionshipId` e uma linha em `Championship.All`: nome, número de grupos,
   se termina em mata-mata e quem entra.

```csharp
new(ChampionshipId.CopaBrasil, "Copa Várzea do Brasil", 0, true, new Quota(16, "BR")),
new(ChampionshipId.Brasileiro, "Campeonato de Várzea Brasileiro", 1, false, new Quota(20, "BR")),
```

2. Adicione `champ.X.about` e `trophy.X`, e desenhe o troféu (próxima receita).
3. Adicione o tamanho em `Every_championship_has_the_agreed_size`.

Os tamanhos que funcionam são 4, 8, 16 ou 32 times no mata-mata, e um número par de times por grupo.
Se os grupos levam a um mata-mata, use 2, 4 ou 8 grupos: dois times de cada um seguem.

## Adicionar um troféu

Em `Rendering/TrophyArt.cs`, um troféu é uma lista de formas, desenhadas de trás para a frente. Y = 0
é o topo da base de madeira, e Y negativo sobe, até −180. Este é um prato:

```csharp
[ChampionshipId.Grigliata] = new[]
{
    Oval(0, -66, 78, 62, White), Oval(0, -66, 54, 42, new Color(222, 226, 226), 0f, false), Oval(0, -66, 50, 38, White, 0f, false),
    Box(0, -8, 60, 14, Wood), Shine(-34, -92, 14, 7),
},
```

`Box`, `Turned`, `Oval`, `Ring`, `Half`, `Arch` e `Shine` resolvem quase tudo.

## Adicionar uma carreira

1. O país precisa de 20 times: a liga dele tem 20.
2. Crie três campeonatos: o de abertura, com 8 times (`IsCareerOnly = true`), a copa e a liga.
3. Adicione uma linha em `CareerPath`, em `Core/Career/CareerStage.cs`.
4. Escreva a história: sete capítulos (`chapter.XX.{Championship}.title` e `.text`, mais
   `chapter.XX.End`) e cinco epílogos (`epilogue.XX.{Championship}`).

## Adicionar um campo

1. Adicione um valor em `PitchId` e uma entrada em `Pitch.All`, na **mesma ordem**.

```csharp
new Pitch(780f, 400f, 176f, 0.96f, 0.7f, 0) { Id = PitchId.Cage },
```

2. Escolha as cores em `GroundLook.Of` (`Rendering/PitchView.cs`).
3. Adicione `pitch.X` e `pitch.X.about`.
4. Dê a ele quatro falas do narrador: um valor em `Topic`, o lugar dele em `Narrator.KickoffOn`, o
   número de falas em `Narrator.LinesOf` e
   os textos.

Mantenha o gol com 176 unidades de largura, que é o tamanho do desenho. O `PitchTests` joga partidas
em todos os campos e confere se eles cabem na tela.

## Adicionar uma piada na partida

1. Adicione um valor em `GagKind` (`Core/Chaos/ChaosLevel.cs`) e em `SmallGags` ou `BigGags`, no
   `ChaosDirector`.
2. Comece a piada em `ChaosDirector.Start` e mova em `MoveCreatures`.
3. Em `MatchScene.OnGagStarted`, escolha o assunto do narrador e o som.
4. Adicione o valor em `Topic` e as falas (`say.X.0`, `say.X.1`...).
5. Desenhe com um sprite (veja o [capítulo 5](../05-art-and-audio/README.pt-BR.md)).
6. Teste em `MatchTests`, inclusive a regra de ouro: uma piada nunca faz gol.

## Adicionar uma fala do narrador

1. Adicione `say.X.N`, com o próximo número, em todos os idiomas.
2. Aumente a contagem do assunto em `Narrator.LinesOf`. Uma fala que nenhuma contagem alcança
   reprova nos testes.

Para uma manchete, faça o mesmo com `headline.X.N` e `Headlines.LinesOf`.

## Adicionar um idioma

1. Copie `Content/Lang/en.json` para `Content/Lang/{code}.json` e traduza os valores.
2. Registre em `Localization/LanguageCatalog.cs` (`All` e `FromCulture`).
3. As fontes só têm caracteres Latin-1. Para outros, adicione um `CharacterRegion` nos arquivos
   `.spritefont` de `Content/Fonts/` e use uma fonte que os contenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs`. Se ela tem limites, aplique em `Sanitize`.
2. Adicione em `Scenes/GameServices.cs` um método que muda, aplica e grava.
3. Adicione uma linha em `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` ou `ButtonItem`) e o
   texto dela.

## Adicionar uma tela

Crie uma classe derivada de `Scene` e abra com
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

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/VarzeaSoccer.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/VarzeaSoccer.Web/VarzeaSoccer.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/VarzeaSoccer.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/VarzeaSoccer.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/VarzeaSoccer.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/VarzeaSoccer.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma release](#publicar-uma-release)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma release

Escreva a mesma versão em `<Version>` (`VarzeaSoccer.csproj`) e em `GameInfo.Version`, e rode isto na raiz
do repositório (PowerShell 7.4 ou mais novo):

```powershell
./scripts/publish.ps1 -Web -Android
```

O script roda os testes e deixa os pacotes em `artifacts/release/<version>/`. Sem `-Web` e `-Android`,
ele só gera os de desktop. O `.apk` leva a assinatura deste computador: basta para instalar à mão, mas
não para a Play Store.

## Ver o final sem jogar tudo

Em compilações Debug, **F9** vence e **F10** perde a partida atual.

Próximo: [4. Caos e carreira](../04-chaos-and-career/README.pt-BR.md)
