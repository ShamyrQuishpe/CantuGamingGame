# Cantuña: La Última Piedra

![Unity 6000.6.2f1](https://img.shields.io/badge/Unity-6000.6.2f1-222222?logo=unity)
![C%23](https://img.shields.io/badge/C%23-Unity-512BD4?logo=csharp)
![WebGL](https://img.shields.io/badge/Plataforma-WebGL-0B7189)
![2D](https://img.shields.io/badge/Género-arcade%202D-E8A838)

**Una piedra, tres diablos y un reloj que no espera.** Cantuña: La Última Piedra es un juego arcade 2D de vista superior en el que hay que sobrevivir, esquivar perseguidores y recoger melcochas sin perder de vista la única piedra de la partida. Fue desarrollado para la asignatura de Desarrollo de Videojuegos de la Universidad de Las Américas (UDLA).

[▶ Jugar en Itch.io](https://shamyr-quishpe.itch.io/cantua-y-la-ultima-piedra) · [Repositorio en GitHub](https://github.com/ShamyrQuishpe/CantuGamingGame)

## Una leyenda convertida en persecución

El juego toma la leyenda ecuatoriana de Cantuña como punto de partida y convierte la última piedra en el centro de un duelo con el diablo. Aquí el desenlace depende de **quién la posea cuando termine el tiempo**.

## Cómo se juega

1. Cantuña comienza con la piedra. Muévete entre caminos, muros y jardineras para evitar al diablo.
2. Si el diablo principal te toca sin escudo, roba **esa misma piedra** y huye. Alcánzalo para recuperarla.
3. Recoge melcochas para sumar puntos y toma el cubito blanco para activar un escudo de un uso.
4. Al acabar el cronómetro, ganas si Cantuña tiene la piedra; si la conserva el diablo, pierdes. La puntuación no decide el resultado.
5. Tras la pantalla de resultado, **Reintentar** inicia una partida nueva en el otro escenario: Plaza → Barrio → Plaza.

Cada partida empieza con **90 segundos**, configurables en el Inspector. El HUD muestra puntos, tiempo restante y poseedor de la piedra; las transferencias producen avisos y los últimos diez segundos destacan en el temporizador. La piedra tiene **0,8 segundos de protección** tras cada transferencia y un contacto continuo no transfiere la posesión varias veces.

### Controles

| Acción | Control |
| --- | --- |
| Mover a Cantuña | `W`, `A`, `S`, `D` o flechas |
| Iniciar la siguiente partida al terminar | Botón **Reintentar** |

En el Editor o el navegador, haz clic en la vista de juego si el teclado no responde. El movimiento diagonal se normaliza.

## Enemigos

| Enemigo | Comportamiento | Contacto con Cantuña |
| --- | --- | --- |
| **Diablo principal** | Usa rutas por la cuadrícula: persigue a Cantuña cuando este tiene la piedra y huye cuando la roba. | Roba o permite recuperar la única piedra, según su poseedor. |
| **Diablillo veloz** (`FastDevil`) | Persigue siempre a Cantuña con el mismo sistema de navegación. Su velocidad inicial es 20 % mayor que la de persecución del diablo principal. | Reduce la velocidad de Cantuña un 25 % durante 2 segundos; tiene 5 segundos de espera entre impactos. |
| **Diablo robusto / guardián** (`GuardianDevil`) | Patrulla puntos configurables, detecta a Cantuña dentro de su zona, lo persigue, busca brevemente su última posición conocida y vuelve a patrullar. | Provoca un retroceso breve; tiene 2 segundos de espera entre impactos. |

El veloz y el guardián **no cambian la posesión de la piedra**. El escudo absorbe sus efectos de contacto, igual que protege del intento de robo del diablo principal.

La navegación usa `GridPathfinder2D` con búsqueda BFS sobre celdas transitables de Tilemap. El guardián añade comprobación de visibilidad y detección de atascos para su patrulla.

## Recolectables y protección

| Elemento | Efecto |
| --- | --- |
| **Melcocha** | Suma **200 puntos**, reproduce su sonido y genera una nueva melcocha en una posición libre. Aparecen tres al inicio de cada partida. |
| **Cubito blanco** | Activa un escudo de **un uso**. Al consumirse, puede generarse otro cubito en una celda libre cercana a Cantuña. |

El escudo tiene señal visual propia. La ralentización del veloz es temporal y no se acumula; al terminar, Cantuña recupera su velocidad normal.

## Dos escenarios, nuevas rutas

- **Plaza** (`Assets/CantuGaming/Scenes/Plaza.unity`) conserva el escenario original de inspiración colonial.
- **Barrio** (`Assets/CantuGaming/Scenes/Barrio.unity`) cambia la distribución de caminos y obstáculos. Su `SecondaryEnemySpawner` incorpora al diablillo veloz a los **15 segundos** y al guardián a los **35 segundos**, con posiciones de aparición verificadas frente a suelo, obstáculos y distancia al jugador.

Ambas escenas están activas en la lista de compilación. Cada partida reconstruye sus propios objetos, puntuación, cronómetro, recolectables y estado de la piedra.

## Imagen y sonido

Cantuña y los enemigos utilizan sprites y animación 2D. Hay destellos de contacto y transferencia, un efecto visual para el escudo y un `Particle System` reutilizable para melcochas, cubitos e impactos físicos. Las partículas de impacto distinguen superficies y enemigos; los recolectables usan sus propios colores. Los efectos de recolección son breves y se limpian automáticamente.

| Archivo de `Assets/CantuGaming/Audio/` | Uso |
| --- | --- |
| `fondo.mp3` | Música de fondo de la partida. |
| `melcocha_sound.mp3` | Recolección de melcochas. |
| `robo_sound.mp3` | Transferencia de la piedra. |

`GameAudio` separa música y efectos y permite ajustar sus volúmenes en el Inspector.

## Tecnología y organización

Proyecto en **Unity 6000.6.2f1** y **C#**, con Universal Render Pipeline 2D, Tilemaps, física 2D, `Particle System` y salida WebGL. Entre los conceptos aplicados están la navegación BFS, máquinas de estados, eventos, colisiones y triggers, generación controlada de objetos y efectos temporales.

| Componente | Responsabilidad principal |
| --- | --- |
| `SquareMover`, `CameraFollow2D` | Movimiento de Cantuña y seguimiento de cámara. |
| `StoneFollowAnchor`, `EnemyStoneTheftOnContact` | Poseedor único, robo y recuperación de la piedra. |
| `EnemyChase2D`, `GuardianDevilPatrol2D`, `GridPathfinder2D` | Persecución, huida, patrulla y rutas por celdas. |
| `FastDevilSlowOnContact`, `GuardianDevilKnockbackOnContact`, `SecondaryEnemySpawner` | Efectos y aparición de enemigos secundarios. |
| `PlayerShield2D`, `ShieldPickup2D`, `ShieldPickupSpawner` | Escudo, recolección y reposición del cubito. |
| `MelcochaCollectible`, `MelcochaSpawner`, `ScoreManager` | Recolección y puntuación. |
| `CollectionBurst2D`, `PlayerImpactParticles2D` | Partículas de recolectables y colisiones. |
| `GameOverManager`, `GameOverDisplay`, `GameAudio` | Temporizador, resultado, alternancia, interfaz y audio. |

Los scripts, Prefabs, escenas, arte y audio del juego están en `Assets/CantuGaming/`. Los parámetros principales se ajustan desde el Inspector.

## Ejecutar el proyecto

1. Instala **Unity 6000.6.2f1** desde Unity Hub y añade la carpeta del repositorio como proyecto.
2. Abre `Assets/CantuGaming/Scenes/Plaza.unity` y pulsa **Play**. También puedes abrir `Barrio.unity` para probar directamente el segundo escenario.
3. Usa **Reintentar** después de una victoria o derrota para comprobar la alternancia. Si quieres acelerar una prueba local, ajusta temporalmente `Match Duration Seconds` en **Sistema de Game Over** y devuelve luego su valor.

Los paquetes declarados en `Packages/manifest.json` se resuelven mediante Unity; el repositorio no requiere instalaciones externas adicionales.

### Generar WebGL

1. Añade el módulo **WebGL Build Support** a esa versión de Unity.
2. Ve a **File → Build Profiles**, selecciona **Web** y comprueba que `Plaza` esté en el índice 0 y `Barrio` en el 1, ambas habilitadas.
3. Pulsa **Build** y elige una carpeta de salida nueva. Para probarlo inmediatamente, usa **Build And Run**, que sirve el juego mediante un servidor local.
4. Para publicarlo en Itch.io como juego de navegador, comprime el contenido generado con `index.html` en la raíz del ZIP, junto a `Build/` y `TemplateData/`. Prueba el ZIP publicado antes de compartirlo.

## Créditos

**Desarrollo — Universidad de Las Américas (UDLA)**

- Darling Thalia Ortiz Villafuerte
- Shamyr Sebastian Quishpe Cuadrado
- Rafael Alexander Ramos Salazar

El proyecto incluye recursos de arte y los tres clips de audio citados arriba. El repositorio no contiene una atribución individual ni una licencia específica para esos archivos.
