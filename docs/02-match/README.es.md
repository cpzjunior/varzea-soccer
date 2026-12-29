| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 2. El partido

Este capítulo trata de `Core/Match.cs` y sus vecinos: la pelota, los pases, las canchas y la
computadora.

## Unidades

El Core mide en **unidades de cancha**: cada una es un píxel de la pantalla de 1280x720. El origen es
la esquina superior izquierda; X crece hacia la derecha e Y hacia abajo. La cancha de tierra mide
1100 x 520. `Rendering/PitchView.cs` convierte a la pantalla.

La pelota tiene una posición en el suelo **y una altura**. Eso alcanza para centros, cabezazos y
tiros por encima del arco, sin un motor 3D.

## La pelota nunca salta por encima de nada

Un tiro fuerte recorre más de 14 unidades por cuadro, casi el ancho de la pelota. Si las recorriera
de golpe, podría atravesar una pierna sin tocarla (*tunneling*).

`MoveLooseBall` corta el cuadro en pasos pequeños, nunca mayores que 3/4 del radio, y revisa vallas,
vacas y jugadores en cada uno. Una pelota lenta necesita un paso, y un tiro fuerte, tres.

## Un pase que llega

El suelo frena la pelota con **arrastre exponencial**: pierde una fracción de su velocidad por
segundo. Esto tiene una consecuencia útil: la velocidad perdida depende solo de la distancia.

> velocidad al final = velocidad inicial − arrastre × distancia

Así, la velocidad inicial que hace llegar bien un pase es una sola línea:

```csharp
private float PassSpeed(float distance) => Math.Clamp(distance * CurrentDrag() + PassArrivalSpeed, 380f, 780f);
```

El compañero está corriendo, así que el pase debe ir a donde **va a estar**. Pero el tiempo de vuelo
depende del lugar, y el lugar, del tiempo. Tres rondas de aproximación bastan:

```csharp
var target = mate.Position;
for (var i = 0; i < 3; i++)
{
    var distance = Vector2.Distance(Ball.Position, target);
    var flight = distance / ((PassSpeed(distance) + PassArrivalSpeed) / 2f);
    target = Rules.Pitch.Clamp(mate.Position + mate.Velocity * flight, 30f);
}
```

`BestReceiver` elige quién lo recibe. La mejor nota es para quien está en la dirección del stick,
cerca y sin marca. Un rival en el camino cuesta caro.

## Tiros, centros y cabezazos

- **Tiro:** mantener el botón lo carga en unos 0,8 s. La carga se frena cerca del final, y por encima
  del 92% la pelota sube demasiado y suele pasar sobre el arco: la fuerza sin control tiene un precio.
- **Ayuda de puntería:** cerca del arco, la parte vertical del stick elige el rincón, y basta una
  inclinación leve. Solo se apaga si el jugador apunta hacia atrás.
- **Centro:** primero va el tiempo de vuelo, entre 0,95 y 1,4 s. La velocidad hacia arriba es
  `gravedad × tiempo ÷ 2`, que hace caer la pelota en el momento justo.
- **Cabezazo:** el botón abre una ventana de 0,32 s. Si la pelota no llega, el jugador le pega al
  viento y se cae.

## Recuperar la pelota

| Acción | Cómo funciona | Precio |
|---|---|---|
| Estar cerca | Roba después de 0,42 s | Ninguno |
| Marcar (mantener el tiro) | Persigue la pelota y roba 1,6 veces más rápido | Ninguno |
| Barrida | Quita la pelota y derriba al rival | Todo el equipo espera 4 s para la siguiente; quien falla pasa 1 s en el suelo |

No hay faltas.

Un recorte en el momento justo vence a una barrida. Insistir con los recortes sin descanso termina en
el suelo.

## Las canchas son datos

Una cancha es un `Pitch`. Las reglas leen estos números en lugar de constantes:

| Cancha | Tamaño | Rebote | Arrastre | Vacas |
|---|---|---|---|---|
| Potrero de tierra (`Dirt`) | 1100 x 520 | 0,78 | 0,85 | 1 |
| Pastizal (`Pasture`) | 1100 x 520 | 0,60 | 1,50 | 3 |
| El Corralito (`Cage`) | 780 x 400 | 0,96 | 0,70 | 0 |
| Campo Inundado (`Flood`) | 1100 x 520 | 0,70 | 0,95 | 1 |
| Cancha de Cemento (`Concrete`) | 1040 x 490 | 0,92 | 0,50 | 0 |
| Estadio Abandonado (`Ruin`) | 1210 x 540 | 0,55 | 1,05 | 1 |

*Rebote* es la velocidad que la pelota conserva después de pegar en la valla. *Arrastre* es cuánto la
frena el suelo.

El campo inundado también tiene **charcos**, que son elipses. En el agua, la pelota tiene un arrastre
de 4,5 y la gente corre al 68% de su velocidad. Quien llega corriendo tiene un 10% de probabilidad de
caerse.

## Cómo piensa la computadora

`CpuSquad` juega por un equipo entero. Cada jugador **piensa** unas pocas veces por segundo y, entre
un pensamiento y otro, sigue corriendo hacia el último lugar que eligió. Ese retraso es la mayor
parte de la dificultad: una mente lenta persigue una pelota vieja.

- **Con la pelota:** tirar, centrar, pasar o correr al arco, en ese orden.
- **Sin la pelota:** los más cercanos la persiguen, el siguiente cubre el camino al arco, y los demás
  marcan o mantienen la formación, que se desliza con la pelota.
  Si la tiene el equipo, cada uno busca alrededor de su lugar un punto con espacio, pase libre y sin
  compañeros cerca.
- **Arquero:** se queda entre la pelota y el arco, y se tira con un error en el cálculo, que se
  achica mientras la pelota viaja. En el área chica no hay tiempo: elige un lado. Saca hacia alguien
  que esté al menos un 30% de la cancha más adelante.

Un `CpuProfile` guarda los números de un nivel:

| | `Rookie` (fácil) | `Regular` (medio) | `Legend` (difícil) |
|---|---|---|---|
| Tiempo entre pensamientos | 0,38 s | 0,20 s | 0,11 s |
| Mayor error de puntería | 117 | 61 | 40 |
| Cuántos persiguen la pelota | 1 | 1 | 2 |
| Velocidad sin la pelota | 81% | 94% | 98% |

`CpuProfile.At(1.3f)` mezcla los dos niveles más cercanos. Así la carrera se vuelve difícil poco a
poco.

`HumanSquad` usa el mismo `CpuSquad` para tus compañeros y reemplaza solo el comando del jugador que
controlas.

Sin la pelota, `HumanSquad` elige a quién controlas por la distancia a donde la pelota **va a llegar**, y
prefiere a quien está entre ella y tu arco. Cada pulsación pasa al jugador siguiente. El juego también
cambia solo cuando el tuyo se cae, o cuando otro está mucho más cerca, pero nunca justo después de una
pulsación.

## Fuerza

Cada equipo tiene una fuerza de 0 a 100. El promedio es 60, y `Core/Teams/TeamStrength.cs` decide
cuánto vale:

- **Piernas y tiros:** hasta un 6% más rápidos o más lentos. La velocidad de los pases no cambia.
- **Computadora:** hasta 0,4 de un nivel más lista o más lenta. También vale para tus compañeros.

El cuerpo cambia poco a propósito: una persona siempre debe poder ganarle a un equipo mejor.

Los partidos que nadie ve no se juegan. `ScoreSimulator` sortea los goles con una **distribución de
Poisson**, que describe eventos raros que pueden pasar en cualquier momento. Dos equipos iguales
promedian 1,5 goles cada uno. Con 20 puntos de diferencia, unos 2,1 contra 1,1. El favorito suele
ganar, y a veces no.

Una opción apaga la fuerza, y entonces todos tienen 60.

Siguiente: [3. Recetas](../03-how-to/README.es.md)
