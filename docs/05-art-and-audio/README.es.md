| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 5. Arte y audio

En este proyecto no hay dibujos hechos a mano ni sonidos grabados. **Todo sale del código**, y este
capítulo muestra cómo.

## Sprites dibujados por un script

```bash
pip install numpy pillow
python scripts/build-sprites.py
```

`scripts/build-sprites.py` dibuja cada figura como una lista de formas simples (elipses, cápsulas y
polígonos), de atrás hacia adelante. Cada forma recibe tres detalles, siempre medidos en la pantalla:

- un contorno;
- una sombra abajo a la derecha;
- una luz arriba a la izquierda.

Así, un jugador que gira en el aire sigue iluminado del mismo lado.

El dibujo se hace **8 veces más grande** y después se promedia. De ahí salen los bordes suaves.

El resultado va a `Content/Sprites/`: un PNG con los cuadros y un JSON que dice dónde están. Nunca
edites esos archivos: la próxima ejecución los sobrescribe.

## Un jugador, cualquier uniforme

Hay 203 equipos, y nadie quiere 203 dibujos del mismo jugador. El PNG no guarda los colores finales.
Tiene tres bandas, una sobre otra, y cada píxel es una suma:

```text
color   = band 1 + kit * band2.red + skin * band2.green + hair * band2.blue
opacity = band3.red
```

La segunda banda dice **cuánto** uniforme, piel y pelo hay en cada píxel. Un borde que es mitad camiseta
y mitad brazo recibe la mitad de cada color, así que los bordes quedan suaves con cualquier uniforme.

Los otros canales de la tercera banda guardan el lugar del número de la camiseta y el botín que puede
perderse.

`SpriteLibrary` pinta una combinación la primera vez que aparece y guarda la textura durante el resto de
la sesión.

## Uniformes que se distinguen

Rojo contra vino es mala idea en una pantalla pequeña. `Kit.Clash` mide la distancia entre dos colores en
**CIE Lab**, un espacio de color hecho para coincidir con lo que ve el ojo. En RGB, dos colores con la
misma distancia pueden parecer muy cercanos o muy distintos.

El local juega con su primer uniforme. El visitante solo cambia si los colores se confunden. Una prueba
revisa todos los partidos posibles.

## Movimiento

- **Las piernas siguen la velocidad.** La animación se acelera con el jugador, así que nadie patina.
- **La profundidad es orden.** Las figuras se dibujan de la más lejana a la más cercana.
- **El suelo no cambia.** Sus manchas y su pasto son aleatorios, pero siempre con la misma semilla: una
  cancha es un lugar, y los lugares no cambian de un día para otro.

## Trofeos

Los 32 trofeos de `Rendering/TrophyArt.cs` no son imágenes. Cada uno es una lista de cajas, óvalos y
anillos sobre la misma base de madera, que es lo que hace que una licuadora parezca un trofeo. La receta
está en el [capítulo 3](../03-how-to/README.es.md).

## Efectos de sonido

`Audio/ToneGenerator.cs` hace dos cosas:

- **Tonos** que se deslizan de una altura a otra, con onda cuadrada (arcade) o triangular (suave).
- **Ruido filtrado:** un estallido cuando es corto, una multitud cuando es largo.

Lo demás es combinación. Este es el gato, que sube y después baja:

```csharp
Add(SoundCue.Meow, Join(
    ToneGenerator.Generate(620f, 980f, 0.16f, Waveform.Triangle, 0.5f), ToneGenerator.Generate(980f, 560f, 0.42f, Waveform.Triangle, 0.5f)));
```

El ataque dura 4 ms en vez de 0. Sin él, cada sonido empezaría con un chasquido.

La altura y la posición en el estéreo cambian en cada llamada: el mismo efecto suena distinto en el lado
izquierdo de la cancha y en el derecho.

## La banda que nadie contrató

La música del menú es un bucle de 16 compases, escrito nota por nota en `Audio/Music/MenuTheme.cs`:

- **Aire de samba, 116 pulsos por minuto.** El tambor grande es más fuerte en el segundo pulso.
- **Armonía:** F, D7, Gm, C7, una de las secuencias más comunes del estilo.
- **Melodía:** solo notas de la escala de fa mayor, nunca por encima de G5, para no cansar.
- **El chiste está en un instrumento.** La trompeta llega resbalando a cada nota y no alcanza la última de
  dos partes.

`SongRenderer` convierte las notas en muestras. Lo que todavía suena al final del bucle da la vuelta y
entra en el comienzo, así que la unión no se oye.

`MusicTests` protege los chistes y los oídos: cada compás está completo, la melodía se queda en la escala
y **solo** las dos notas planeadas desafinan.

## Sin tarjeta de sonido

Si no hay dispositivo de audio, `AudioService` y `MusicService` se quedan en silencio y el juego sigue. El
sonido nunca es motivo para cerrarse.

Volver al [README](../../README.es.md)
