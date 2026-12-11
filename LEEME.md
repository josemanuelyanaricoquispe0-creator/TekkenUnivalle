# Tekken Univalle (Unity 6000.5.5f1, URP)

**Este es el proyecto real.** Abrir `TekkenUnivalle` en Unity Hub: carga la escena `Assets/Escenas/Menu.unity` y se da Play.
`_respaldo_Juego` es la copia anterior (con el ejecutable viejo) y ya no se usa.

## Jugar

`Build\TekkenUnivalle.exe`

| | Teclado (J1) | Mando | Teclado (J2 sin mando) |
|---|---|---|---|
| Moverse | WASD | cruceta o palanca | flechas |
| Puño izquierdo / derecho | U / I | X / Y | numpad 4 / 5 |
| Patada / patada alta | J / K | A / B | numpad 1 / 2 |
| Llave | L | LB | numpad 6 |
| Especial (barra llena) | O | RB | numpad 3 |
| Pausa | Esc | Start | |

En la selección de peleador de Versus, Tab o Select intercambia los controles.

## Qué hay

- Peleadores: Erick y German Rico.
- Modos: Arcade (3 combates, German Rico de jefe), Versus y Práctica.
- 3 escenarios, selección de peleador, dificultad, pantalla VS, presentación, rondas, reloj, K.O., súper, furia, combos, pausa con lista de golpes.
- Voz del locutor (voz en español de Windows, agravada), efectos y música generados con `sonidos.py`.

## Qué falta

- Probar con mandos reales y escuchar el audio con parlantes.
- Los dos peleadores comparten los golpes; solo cambian poses y el final del súper.
- Las llaves no se pueden escapar. No hay Heat ni paredes rompibles.
- Las animaciones son poses programadas (`Assets/Scripts/Cuerpo.cs`), no capturas de movimiento.
- Grabar voces reales y gritos de cada peleador.

## Medido el 1 de diciembre de 2026 (Intel Iris Xe, 1920x1080, calidad alta, dos peleadores)

Informática 56 a 58 FPS, Tecnología 61 a 66, Entrada 51 a 56.

## Desarrollo

- Recompilar: menú del editor **Tekken Univalle > Armar escena y compilar** (rehace `Assets/Escenas` y `Assets/Generado`).
- Pruebas automáticas: `TekkenUnivalle.exe -pruebas resultado.txt` (16 comprobaciones).
- Demostración y FPS: `TekkenUnivalle.exe -demo carpeta`.
- Nuevo peleador: foto de cuerpo entero, modelo y rig en Tripo (`biped`), `..\Peleadores\preparar.py`, y agregar su ficha en `Assets/Editor/Construir.cs`. La selección ya admite más de dos, pero Arcade y las voces nombran a Erick y German.

## Actualización: controles y animaciones

- Saltar: Espacio o mantener W / arriba. Paso lateral: Q y E, toque de W o S, o palanca derecha. Correr: dos toques adelante y mantener.
- Práctica muestra en pantalla los botones pulsados y la acción.
- Música: Opciones o Pausa > Música. Canciones propias en `Build\TekkenUnivalle_Data\StreamingAssets\Musica` (mp3, ogg, wav).
- Voces en inglés: `sonidos2.py` (voz Zira de Windows agravada). `sonidos.py` es la versión anterior en español; no volver a ejecutarlo.
- Animaciones de Tripo: clips en `..\Peleadores\animaciones`, conversión con `convertir.py`. Siguen programadas: agacharse, guardia, barrido, llave, caminar, caída y súper.

## Cambio del 1 de diciembre (tarde): probar solo desde Unity

- El usuario pidió no generar ejecutable todavía. `Build\` quedó con la versión anterior.
- Probar: abrir el proyecto en Unity (carga la escena Menu) y dar Play.
- Menú del editor **Tekken Univalle > Armar escena** rehace la escena sin compilar.
- Pruebas en el editor: `Unity.exe -projectPath Juego -executeMethod Probar.Correr -pruebas salida.txt`.
- Peleadores: `..\Peleadores\hornear.py` (animaciones completas y expresiones `boca`, `ojos`, `ceno`). `preparar.py` solo sirve para retratos.
- Público y edificios: `Assets\Editor\Ambientar.cs`.

## Voz del locutor

- Ahora es Piper, voz neuronal `en_US-ryan-high`: `..\herramientas\piper-env\Scripts\python.exe voces_piper.py`.
- Licencia de la voz: CC BY-NC-SA 4.0 (uso no comercial, citar la fuente: dataset RyanSpeech, modelo de rhasspy/piper-voices).
- Muestra anterior (voz de Windows) en `..\herramientas\voz_anterior`. No volver a ejecutar `sonidos2.py` con `SOLO_EFECTOS = False`.

## Mandos

- Funciona con Xbox, PlayStation y genéricos USB. Si algún botón no responde: Opciones > Configurar mando, que pide cada botón uno por uno.
- Herramientas: `herramientasoces_piper.py` (voz), `herramientas\sonidos2.py` (efectos y música).
