# Cómo es una pelea y cómo la haremos (1 de diciembre de 2026)

Fuentes: **V** = visto en cuadros de [este video](https://www.youtube.com/watch?v=sK0raw8w6sk), **G** = guías, **P** = propuesta nuestra.

## 1. Secuencia completa

1. Selección de personaje, con los dos peleadores grandes a los lados (V).
2. Contra la CPU: ventana de dificultad (V).
3. Selección de escenario en fila (V).
4. Pantalla roja "NOMBRE vs NOMBRE" con letras de brocha (V).
5. Presentación de los peleadores con cámara de cine (V).
6. "READY" y empieza la ronda (V). La voz dice el número de ronda y "Fight" (P, no escuché el audio).
7. K.O. en letras grandes, con cámara lenta (V el letrero, P la cámara lenta).
8. Al final: ganador en primer plano y menú Revancha, Elegir personaje, Elegir escenario, Selección rápida, Menú principal (V).

## 2. Pantalla de pelea

- Barras de vida arriba, retrato y nombre a cada lado (V).
- Cronómetro de 60 al centro (V).
- 3 marcas por lado: gana quien consigue 3 rondas (V). El número será configurable (P).
- Barra de súper que se llena al pegar y recibir golpes (P, pedido del proyecto).
- Rage con 25 % de vida o menos, y Heat de 10 s una vez por ronda (G).

## 3. Movimiento

| Acción | Cómo es | Fuente |
|---|---|---|
| Caminar | Adelante y atrás; atrás es más lento | G |
| Dash y backdash | Dos toques | G |
| Paso lateral | Toque arriba o abajo; mantener para rodear | G |
| Salto | Mantener arriba. Salto normal, sin doble salto ni voltereta obligatoria | G (doble salto: no vi ninguno) |
| Agacharse | Mantener abajo | G |
| Guardia | Atrás bloquea altos y medios; abajo-atrás bloquea bajos | P, regla clásica por confirmar |
| Levantarse | Quedarse, rodar o pararse | G |

Las volteretas y patadas giratorias son **golpes de ciertos personajes**, no el salto normal.

## 4. Golpes

- Cuatro botones: puño izquierdo, puño derecho, patada izquierda, patada derecha (G).
- Alturas: alto, medio, bajo (P por confirmar el detalle).
- El jab sale en 10 cuadros a 60 FPS (G).
- Patada lanzadora (hopkick): arriba-adelante + 4, cerca de 15 cuadros, levanta al rival para el combo (G).
- Llaves: 1+3 o 2+4, y se pueden escapar (G).
- Power crush: golpe que aguanta altos y medios (G).

## 5. Animaciones por peleador (primera versión, P)

| Grupo | Animaciones |
|---|---|
| Moverse | espera, caminar adelante y atrás, dash, backdash, paso lateral, agacharse, saltar |
| Defensa | guardia alta, guardia baja |
| Ataque | jab izquierdo, recto derecho, patada media, patada alta, patada baja, hopkick, golpe fuerte, llave |
| Recibir | golpe alto, medio, bajo, volar por el aire, caída, levantarse, ser agarrado |
| Cine | presentación, victoria, derrota, súper ataque |

Tripo ya trae espera, caminar, salto, patadas frontales, boxeo, reacciones y caída. Guardia, agacharse, paso lateral, llaves y súper hay que generarlos por texto o sacarlos de otra fuente.

## 6. Sensación de golpe (P)

Pausa de unos cuadros al impactar, chispas, sacudida de cámara, sonido seco y cámara lenta en el K.O.

## 7. Controles (P)

| | Mando | Teclado |
|---|---|---|
| Moverse | Cruceta o palanca | WASD |
| 1, 2, 3, 4 | X, Y, A, B | U, I, J, K |
| Súper | RB | O |
| Llave | LB | L |

## 8. Voces y música

No usaremos audio de Tekken (es de Bandai Namco). Grabamos las nuestras: "Ronda 1", "Ronda 2", "Ronda final", "¡Pelea!", "K.O.", "Perfecto", "Tiempo", "Ganador". Una voz grave de un compañero o de un ingeniero queda muy bien. Cada peleador puede tener sus gritos y su frase de victoria.

## 9. Orden de trabajo (P)

1. Un peleador: modelo parecido y con huesos.
2. Moverse, jab y patada con impacto, contra un muñeco.
3. Vida, tiempo, rondas y K.O.
4. Resto de golpes, súper y segundo peleador.
5. Bots, presentaciones, voces y música.

## Fuentes de guías

- [Movimiento (Hotspawn)](https://www.hotspawn.com/tekken/guide/tekken-8-beginner-series-movement-and-how-to-cancel-it)
- [Frame data (esports.gg)](https://esports.gg/guides/tekken-8/tekken-8-frame-data-beginners-guide/)
- [Técnicas básicas y saltos](https://ampersanders.github.io/LearnTekken/basic_tech.html)
- [Terminología (Tekken Wiki)](https://tekken.fandom.com/wiki/Move_Terminology)
- [Interfaz y rondas (Bandai Namco)](https://en.bandainamcoent.eu/node/8637)
