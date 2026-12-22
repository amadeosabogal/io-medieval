# iO medieval — versión Unity (prototipo jugable)

Port del prototipo web a Unity. Todo se crea por código: no hay escenas, prefabs ni imágenes que configurar.

## Requisitos
- Unity 2022.3 LTS o Unity 6.
- Plantilla de proyecto: **2D (Built-in Render Pipeline)**. También funciona en URP 2D (el material usa Sprites/Default, sin luces).
- Soporta Input Manager antiguo y el nuevo Input System (se detecta solo).

## Instalación (3 pasos)
1. Crea un proyecto nuevo con la plantilla 2D.
2. Copia las TRES carpetas de este zip dentro del `Assets` de tu proyecto: `Assets/Scripts/IoMedieval` (código), `Assets/Resources/IoMedieval` (todos los dibujos) y `Assets/Editor` (ajusta cómo Unity importa los PNG: sin deformarlos).
3. Abre cualquier escena y dale a Play. El juego se arma solo (`GameBootstrap`).

## Controles
- Móvil: arrastra el dedo en cualquier parte (joystick flotante). Botón redondo = habilidad de clase.
- PC: WASD o flechas; espacio o E para la habilidad.

## Compilar para Android
Orientación vertical (Portrait), Scripting Backend IL2CPP, ARM64, API mínimo 24.

## Arte
- Los personajes y armas están en `Assets/Resources/IoMedieval/<equipo>/` (azul, rojo, morado, celeste, neutro) y `armas/`.
- Los personajes ahora son ARTICULADOS: sus piezas (cabeza, torso, 2 brazos, 2 piernas) están en `<equipo>/rig/` y sus posiciones en `rig.json`. Si faltan, el juego usa el dibujo de una sola pieza y, si tampoco está, círculos.
- El entorno (aldea, centro de salud, 6 árboles, pasto que se repite y 8 detalles del suelo) está en `Resources/IoMedieval/entorno/`.
- Si después de copiar los PNG se ven deformados o borrosos: selecciona la carpeta `Resources/IoMedieval`, clic derecho > Reimport.
- Cada personaje es UN solo dibujo (sin cuadros de animación). Se anima por código: rebote al caminar, inclinación, respiración, giro izquierda/derecha y golpe del arma al atacar (`Unit.cs`, método `SyncArt`).
- No hay que configurar nada al importar los PNG. Si faltan, el juego usa los círculos de antes.
- Los otros equipos se obtuvieron cambiando el azul del dibujo original por rojo, morado, celeste y marrón (neutro).

## Archivos
- GameConfig.cs: todos los números del diseño (stats, zona, aldeas, clases, estructuras).
- SpriteFactory.cs: sprites y material creados por código.
- Unit.cs: soldado/comandante (simulación, vista con sprites y animación por código).
- World.cs: mapa, fuerte, torres, estructuras, árboles, aldeas.
- BattleManager.cs: simulación completa (IA, combate, zona, habilidades, 1v1 y 4 jugadores).
- GameUI.cs: menú, HUD, joystick, botón de habilidad, pantalla final.
- GameBootstrap.cs: arranque automático.

## Equivalencias con el prototipo web
La simulación usa las mismas coordenadas que el JS (y hacia abajo); solo se convierte al dibujar (mundo = x/50, -y/50). Las colisiones son propias (cuadrícula), sin Physics2D.

## Estado
- NO fue compilado en Unity (no hay Unity donde se generó). Solo se verificó la sintaxis. Si hay errores de compilación, pégalos y se corrigen.
- Pendiente: sonido, minimapa, cadáveres, pooling de unidades, arte final, multijugador/LAN, modo 8 jugadores.
