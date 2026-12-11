# Tekken Univalle: investigación (1 de diciembre de 2026)

## 1. Menú de Tekken 8 (visto en video)

**Menú principal**
- Pestañas arriba: Story, Offline, Online, Customization, Replay.
- Lista de modos a la izquierda, con el seleccionado resaltado en rojo.
- Un personaje 3D grande de fondo, animado.
- Fila de iconos abajo: Options, Community, Accessibility, Play Data, News, Shop, Quit.
- Línea que describe el modo y guía de botones.

**Selección de personaje**
- Jugador 1 grande a la izquierda y jugador 2 grande a la derecha, en 3D.
- Cuadrícula de retratos al centro.
- Ficha de cada uno: nombre, estilo de pelea, nacionalidad y medidas.

## 2. Pelea

**Pantalla (visto en video)**
- Retrato, nombre y barra de vida de cada jugador arriba.
- Cronómetro al centro (rondas de 60 s) y marcadores de rondas ganadas (3 por lado).
- Contador de golpes del combo y daño a un costado.
- Cámara lateral que sigue a los dos peleadores.
- Escenario tipo jaula con público y luces de neón.

**Mecánicas (según guías)**
- 4 botones: puño izquierdo, puño derecho, patada izquierda, patada derecha.
- Paso lateral (sidestep) para moverse en 3D.
- Llaves: 1+3 y 2+4, y se pueden escapar.
- Combos aéreos (juggle): lanzador, relleno y remate; choque contra la pared.
- Rage: se activa con 25 % de vida o menos y habilita el Rage Art.
- Heat: potencia de unos 10 s, una vez por ronda.
- Vida recuperable.

## 3. Primera versión propuesta

| Incluye | Queda para después |
|---|---|
| Menú: VS, Práctica, Opciones, Salir | Historia, online, repeticiones |
| Selección de personaje | Personalización |
| 2 peleadores y 1 escenario de Univalle | Más peleadores y escenarios |
| 4 botones, sidestep, guardia alta/baja, llaves | Listas largas de golpes |
| Un lanzador con combo aéreo y un Rage Art | Heat, paredes y suelos rompibles |
| 2 jugadores locales y un rival simple de CPU | IA avanzada |

## 4. Tecnología

**Recomendación: Unity 6 con URP, versión para Windows.**
- Unity 6000.5.5f1 ya está instalado en esta PC.
- Su sistema Humanoid permite reutilizar la misma animación en distintos personajes (conocimiento propio, falta probarlo con un modelo de Tripo).
- Alternativa: Three.js en navegador. Carga rápido y corre sin instalar, pero animación, colisiones y controles se programan casi desde cero.
- No encontré pruebas de rendimiento de juegos de pelea 3D en PCs modestas. Hay que medirlo.

**Meta de rendimiento:** 60 FPS en una Intel Iris Xe (la de esta PC) a 1080p, con opción de calidad baja. "Cualquier computadora" no se puede garantizar para equipos muy antiguos.

**Buenos gráficos con poco costo:** un solo escenario con luz horneada, 2 personajes bien hechos, posprocesado ligero y efectos de impacto.

## 5. Personajes y animaciones

- Tripo: foto o imagen de referencia, modelo 3D y rigging. La calidad del parecido y de la deformación al golpear no está probada.
- Animaciones: Mixamo permite usarlas dentro de un juego según foros de Adobe; no distribuir los archivos sueltos. Confirmar en sus términos.
- Licencia de Tripo: las fuentes se contradicen sobre el plan gratis. Revisar el plan de la cuenta antes de publicar.
- El permiso de la universidad cubre su imagen y a los ingenieros, no la marca de Bandai Namco: no usar sus personajes, logos ni música, y evaluar el nombre "Tekken" si se publica.

## 6. Primer paso

Probar con **un solo ingeniero**: fotos, modelo en Tripo, rigging, y que dé un puñetazo y una patada en Unity. Si eso se ve bien, el resto es construir sobre ello.

Se necesita: fotos de frente, perfil y espalda a cuerpo entero, en pose A (brazos algo separados) y con buena luz.

## Fuentes

- [Video: menú principal y selección de personaje](https://www.youtube.com/watch?v=3dWN2hTpjuk)
- [Video: partida clasificatoria](https://www.youtube.com/watch?v=M2oV9Qr47lw)
- [Modos de Tekken 8 (SI)](https://www.si.com/esports/tekken/tekken-8-modes-explained)
- [Controles (Bandai Namco)](https://en.bandainamcoent.eu/node/8490)
- [Sistema Heat (Dexerto)](https://dexerto.com/tekken/tekken-8-heat-system-explained-2231285)
- [Rage Art (Dexerto)](https://dexerto.com/tekken/tekken-8-rage-art-system-explained-2231190)
- [Combos aéreos (Hotspawn)](https://www.hotspawn.com/tekken/guide/tekken-8-beginner-series-how-to-juggle-combo)
- [Three.js vs Unity en web (Utsubo)](https://www.utsubo.com/blog/threejs-vs-unity-web-comparison)
- [Uso de Mixamo (foro de Adobe)](https://community.adobe.com/t5/mixamo-discussions/commercial-use-of-mixamo-characters/td-p/13313085)
- [Uso comercial de modelos Tripo](https://www.tripo3d.ai/help/privacy-policy/can-i-use-models-commercially)
