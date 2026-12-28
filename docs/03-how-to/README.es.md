| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 3. Recetas

Guías paso a paso para los cambios más comunes. Dos reglas valen para todas:

- Un texto nuevo va en **todos** los archivos de `Content/Lang/`: `en`, `pt-BR`, `es`, `it` y `de`.
- Ejecuta `dotnet test` al final. Lista los textos que faltan, así que puedes empezar por los datos y
  dejar que las pruebas te digan el resto.

## Agregar un equipo

1. Agrega una línea en `Core/Teams/TeamCatalog.cs`, junto a los demás del mismo país: sigla, nombre,
   país, primer uniforme, segundo uniforme y fuerza.

```csharp
new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White, 73),
```

2. Agrega sus textos: `team.TAG.about` (hasta 130 caracteres), `say.team.TAG.0` a `.2` para el
   narrador (hasta 75) y `taunt.TAG.0` a `.2` para la hinchada (hasta 28).
3. Si no juega en tierra, agrega la sigla en `Core/Teams/HomeGrounds.cs`.
4. Actualiza los números de `There_are_203_teams_and_the_ones_of_a_country_are_together`.

La sigla tiene tres letras y nunca cambia, porque los archivos guardados la usan. El nombre sigue las
[reglas de humor](../../CONTRIBUTING.es.md): nada de clubes reales.

## Agregar un país

1. Agrega el texto `country.XX`, con el código de dos letras.
2. Agrega sus equipos, juntos en el catálogo.
3. Pon el código en los cupos de `Core/Championships/Championship.cs`, o sus equipos solo jugarán
   partidos rápidos.

## Agregar un campeonato

1. Agrega un valor a `ChampionshipId` y una línea a `Championship.All`: nombre, número de grupos, si
   termina en eliminatorias y quién entra.

```csharp
new(ChampionshipId.CopaBrasil, "Copa Várzea do Brasil", 0, true, new Quota(16, "BR")),
new(ChampionshipId.Brasileiro, "Campeonato de Várzea Brasileiro", 1, false, new Quota(20, "BR")),
```

2. Agrega `champ.X.about` y `trophy.X`, y dibuja el trofeo (siguiente receta).
3. Agrega su tamaño a `Every_championship_has_the_agreed_size`.

Los tamaños que funcionan son 4, 8, 16 o 32 equipos en eliminatorias, y un número par de equipos por
grupo. Si los grupos llevan a eliminatorias, usa 2, 4 u 8 grupos: avanzan dos equipos de cada uno.

## Agregar un trofeo

En `Rendering/TrophyArt.cs`, un trofeo es una lista de formas, dibujadas de atrás hacia adelante.
Y = 0 es la parte de arriba de la base de madera, e Y negativo sube, hasta −180. Este es un plato:

```csharp
[ChampionshipId.Grigliata] = new[]
{
    Oval(0, -66, 78, 62, White), Oval(0, -66, 54, 42, new Color(222, 226, 226), 0f, false), Oval(0, -66, 50, 38, White, 0f, false),
    Box(0, -8, 60, 14, Wood), Shine(-34, -92, 14, 7),
},
```

`Box`, `Turned`, `Oval`, `Ring`, `Half`, `Arch` y `Shine` resuelven casi todo.

## Agregar una carrera

1. El país necesita 20 equipos: su liga tiene 20.
2. Crea tres campeonatos: el de apertura, con 8 equipos (`IsCareerOnly = true`), la copa y la liga.
3. Agrega una línea a `CareerPath`, en `Core/Career/CareerStage.cs`.
4. Escribe la historia: siete capítulos (`chapter.XX.{Championship}.title` y `.text`, más
   `chapter.XX.End`) y cinco epílogos (`epilogue.XX.{Championship}`).

## Agregar una cancha

1. Agrega un valor a `PitchId` y una entrada a `Pitch.All`, en el **mismo orden**.

```csharp
new Pitch(780f, 400f, 176f, 0.96f, 0.7f, 0) { Id = PitchId.Cage },
```

2. Elige sus colores en `GroundLook.Of` (`Rendering/PitchView.cs`).
3. Agrega `pitch.X` y `pitch.X.about`.
4. Dale cuatro frases del narrador: un valor en `Topic`, su lugar en `Narrator.KickoffOn`, su número
   de frases en `Narrator.LinesOf` y los textos.

Mantén el arco con 176 unidades de ancho, que es el tamaño del dibujo. `PitchTests` juega partidos en
todas las canchas y comprueba que quepan en la pantalla.

## Agregar un chiste al partido

1. Agrega un valor a `GagKind` (`Core/Chaos/ChaosLevel.cs`) y a `SmallGags` o `BigGags`, en
   `ChaosDirector`.
2. Empiézalo en `ChaosDirector.Start` y muévelo en `MoveCreatures`.
3. En `MatchScene.OnGagStarted`, elige el tema del narrador y el sonido.
4. Agrega el valor a `Topic` y sus frases (`say.X.0`, `say.X.1`...).
5. Dibújalo con un sprite (mira el [capítulo 5](../05-art-and-audio/README.es.md)).
6. Pruébalo en `MatchTests`, incluida la regla de oro: un chiste nunca mete un gol.

## Agregar una frase del narrador

1. Agrega `say.X.N`, con el número siguiente, en todos los idiomas.
2. Aumenta la cuenta del tema en `Narrator.LinesOf`. Una frase a la que ninguna cuenta llega hace
   fallar las pruebas.

Para un titular, haz lo mismo con `headline.X.N` y `Headlines.LinesOf`.

## Agregar un idioma

1. Copia `Content/Lang/en.json` a `Content/Lang/{code}.json` y traduce los valores.
2. Regístralo en `Localization/LanguageCatalog.cs` (`All` y `FromCulture`).
3. Las fuentes solo tienen caracteres Latin-1. Para otros, agrega un `CharacterRegion` a los archivos
   `.spritefont` de `Content/Fonts/` y usa una fuente que los contenga.

## Agregar una opción

1. Agrega la propiedad a `Settings/GameSettings.cs`. Si tiene límites, aplícalos en `Sanitize`.
2. Agrega a `Scenes/GameServices.cs` un método que la cambia, la aplica y la guarda.
3. Agrega una fila a `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` o `ButtonItem`) y su texto.

## Agregar una pantalla

Crea una clase derivada de `Scene` y ábrela con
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

## Generar las versiones de navegador y Android

Las dos compilan los mismos archivos del juego de escritorio; cada proyecto solo añade un punto
de entrada y una clase de plataforma. No están en la solución, porque necesitan herramientas
extra y el juego de escritorio no.

### Navegador

**Usa:** el proyecto `src/VarzeaSoccer.Web`, .NET compilado a WebAssembly y una versión preliminar
de MonoGame, la primera con soporte web.

**Instala**, solo una vez (`dotnet-serve` es un pequeño servidor web para probar):

```bash
dotnet workload restore src/VarzeaSoccer.Web/VarzeaSoccer.Web.csproj
dotnet tool install -g dotnet-serve
```

**Genera y prueba:**

```bash
dotnet publish src/VarzeaSoccer.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abre `http://localhost:8080`. Abrir `index.html` desde el disco no funciona. Para publicar, sube el
contenido de `artifacts/web/wwwroot` a itch.io o GitHub Pages tal cual. Las partidas se guardan en
el navegador del jugador.

### Android

**Usa:** el proyecto `src/VarzeaSoccer.Android`, el MonoGame estable, el Android SDK y un JDK. Visual
Studio no es necesario.

**Instala**, solo una vez. El segundo comando descarga el Android SDK y el JDK en `C:\android` y
acepta las licencias de Android; los dos últimos le dicen al build dónde están. En Linux y macOS,
cambia las carpetas y define las dos variables en tu shell.

```powershell
dotnet workload install android
dotnet build src/VarzeaSoccer.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Después, abre una terminal nueva. Si usas Visual Studio, su carga de trabajo de desarrollo de .NET
MAUI sustituye este paso.

**Genera y prueba**, con un teléfono conectado (depuración USB activada) o un emulador abierto:

```bash
dotnet build src/VarzeaSoccer.Android -t:Run
```

Para obtener un `.apk` y copiarlo al teléfono, usa `./scripts/publish.ps1 -Android`
([Publicar una release](#publicar-una-release)).

Para admitir otro sistema, implementa `Platform/IGamePlatform.cs` en un proyecto como estos.

## Publicar una release

Escribe la misma versión en `<Version>` (`VarzeaSoccer.csproj`) y en `GameInfo.Version`, y ejecuta esto
en la raíz del repositorio (PowerShell 7.4 o posterior):

```powershell
./scripts/publish.ps1 -Web -Android
```

El script corre las pruebas y deja los paquetes en `artifacts/release/<version>/`. Sin `-Web` ni
`-Android`, solo genera los de escritorio. El `.apk` lleva la firma de esta computadora: alcanza para
instalarlo a mano, pero no para la Play Store.

## Ver el final sin jugar todo

En compilaciones Debug, **F9** gana y **F10** pierde el partido actual.

Siguiente: [4. Caos y carrera](../04-chaos-and-career/README.es.md)
