# QA — Fase 1 (MVP 0.1)

## Estado real de las pruebas (honesto)
| Prueba | Estado |
|---|---|
| Compilación de todos los scripts (editor legacy, editor Input System, player Android) contra DLLs de referencia de Unity + stubs de uGUI/URP/InputSystem | ✅ 0 errores, 0 advertencias |
| Validación de la geometría del mapa fuera de Unity (alturas dentro del rango, lago contenido, ríos llegan al mar/lago, senderos sin agua, zonas planas) | ✅ Superada |
| Abrir el proyecto en Unity 6 y generar el mundo | ⏳ **Pendiente — no hay Unity en el entorno donde se creó** |
| Jugar en el editor | ⏳ Pendiente |
| APK en dispositivo Android real (rendimiento, táctil, safe area) | ⏳ Pendiente |

> La comprobación de compilación usa DLLs de Unity 2021 + stubs, por lo que puede haber diferencias menores con
> Unity 6. Si aparece cualquier error en la consola, cópialo y se corrige.

## Lista de pruebas para hacer en Unity
Marca cada punto al verificarlo.

**Arranque**
- [ ] Los pasos 1 y 2 del menú *Last Frontier* terminan sin errores en consola.
- [ ] *Validar proyecto* no muestra errores.
- [ ] Boot → MainMenu carga; el fondo muestra el mapa.
- [ ] Nueva partida carga SurvivalPrototype; *Continuar* aparece tras haber empezado una.

**Movimiento y cámara**
- [ ] Caminar, correr, saltar, agacharse (no se puede levantar bajo techo).
- [ ] Subir pendientes suaves y escalones; no atravesar edificios ni rocas.
- [ ] Cambiar 1ª/3ª persona; la cámara no atraviesa paredes en 3ª.
- [ ] Sensibilidad e invertir Y en Ajustes afectan a la cámara.
- [ ] Caer al lago/mar devuelve al jugador a tierra con aviso.

**Interacción y recursos**
- [ ] Aparece el aviso “Recoger / Cortar / Llenar” al mirar un recurso.
- [ ] Se obtienen los 5 recursos; el HUD los cuenta; los nodos se agotan y reaparecen.

**Mapa**
- [ ] Se ve como la referencia (volcán al norte, lago central, cascada NE, ruinas E, cueva SE, aldea SO, villa O).
- [ ] La flecha del jugador coincide con su posición y orientación.
- [ ] Los POI se descubren al acercarse y se marcan en el mapa; zoom y arrastre funcionan.

**Móvil**
- [ ] Joystick + zona de mirar funcionan a la vez (multitáctil).
- [ ] Todos los botones responden; tamaño y transparencia cambian desde Ajustes.
- [ ] La UI respeta la muesca (safe area); el juego se pausa al salir de la app.
- [ ] ≥ 30 fps estables en un móvil de gama media (objetivo 60).

## Limitaciones conocidas del MVP 0.1
- Arte provisional (low-poly generado por código, personaje hecho con primitivas, sin animaciones reales ni audio).
- Sin nado ni escalada; la cima del volcán no es accesible a pie (el sendero termina en un mirador).
- Sin inventario persistente ni guardado: *Continuar* vuelve a cargar el mundo (solo se conservan los POI descubiertos).
- Sin hambre/sed/salud, crafteo, construcción, fauna ni ciclo día/noche (fases siguientes).
