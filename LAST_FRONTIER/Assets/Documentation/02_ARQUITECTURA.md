# Arquitectura — MVP 0.1

```
Assets/Scripts/
  Core/        GameBootstrap, SceneLoader, GameState (pausa/modales), GameEvents (bus), GameSettings (PlayerPrefs)
  Input/       MobileInput (singleton táctil), DesktopInput (teclado/ratón/mando), VirtualJoystick,
               LookDragArea, SprintHoldButton, ActionButton
  Player/      PlayerMotor (CharacterController), PlayerInteraction, PlayerAnimation, IInteractable
  Camera/      CameraRig (1ª/3ª persona, colisión), CameraModeManager
  Inventory/   ItemDefinition (ScriptableObject), ItemDatabase, InventoryItem
  World/       ResourceNode, WorldPOI, FogZone(+Manager), WaterVolume
  UI/          HUDController, MapUI, MapDragArea, PauseMenu, SettingsUI, MainMenu, SafeAreaFitter,
               ControlsAppearance, DesktopOnly
  Survival/ Crafting/ Building/ SaveSystem/   (reservados para fases 2–4)
  Editor/      Generadores: ProjectSetup, SceneBuilder, IslandLayout, IslandBuilder, StructureBuilder,
               ArtFactory, MeshKit, UIFactory, LFEditorUtil
```

## Flujo de escenas
`Boot` (GameBootstrap: 60 fps, horizontal, carga ajustes) → `MainMenu` (Nueva partida / Continuar / Ajustes / Salir)
→ `SurvivalPrototype`.

## Entrada
`MobileInput` expone `MoveInput`, `LookDelta`, `SprintHeld` y acciones de un toque (`Jump, Interact, Crouch,
SwitchCamera, Pause, Map`) con `Press/Consume` (las acciones caducan a los 0,2 s para que no queden “pegadas”).
`DesktopInput` escribe en la misma interfaz, así jugador y cámara no saben de dónde viene la entrada.
Compila con Input System, con el Input Manager antiguo o con ambos (`#if ENABLE_INPUT_SYSTEM`).

## Jugador y cámara
- `PlayerMotor`: caminar 3,5 m/s, correr 5,5, agachado 1,8; aceleración, control aéreo, *coyote time*,
  buffer de salto, agacharse con comprobación de techo, última posición segura (para rescatar del agua).
- `CameraRig` (orden de ejecución −100): yaw/pitch con sensibilidad e inversión configurables; 3ª persona
  con hombro y colisión por spherecast; 1ª persona con balanceo de cabeza.
- `CameraModeManager`: en 1ª persona oculta el cuerpo (solo sombras), FOV 70 / 60 en 3ª, mira central.

## Interacción y recursos
`PlayerInteraction` busca `IInteractable` (spherecast en 1ª persona, esfera de proximidad en 3ª).
`ResourceNode` entrega un `ItemDefinition`, tiene usos limitados y reaparece (`respawnSeconds`).
Los 5 recursos del MVP: **Madera, Piedra, Fibra de maguey, Jocotes, Agua dulce** (manantial infinito).
Al recolectar se emite `GameEvents.ItemGathered` → el HUD muestra aviso y contador de sesión.
*El inventario persistente llega en la Fase 2; ahora solo se cuentan.*

## Mundo
- `WorldPOI`: 10 puntos de interés; se descubren al acercarse (guardado en PlayerPrefs `lf.poi.*`) y aparecen en el mapa.
- `FogZone`: niebla más densa en el bosque nuboso / cumbre del volcán.
- `WaterVolume`: si la cabeza queda bajo el agua unos segundos, devuelve al jugador a tierra (no hay nado todavía).

## UI
Canvas 1920×1080 (escala por altura) con `SafeAreaFitter` para muescas. El mapa (`MapUI`) usa la textura
generada, marcadores por tipo de POI, flecha del jugador, zoom 1–3× con botones + y − (rueda del ratón en PC), arrastre y
barra de escala. `GameState.PushModal/PopModal` bloquea el control del jugador con mapa/pausa/ajustes abiertos.

## Ajustes (`GameSettings`)
Sensibilidad, invertir Y, opacidad y tamaño de controles, calidad, volumen, cámara inicial (1ª/3ª), mostrar FPS.

## Generación por código (Editor)
Todo el contenido del prototipo se genera desde `Assets/Scripts/Editor/` para que el repositorio quede ligero y
reproducible. El arte es **provisional** (mallas low-poly procedurales); se sustituirá por modelos reales en la
Fase 6 sin cambiar los scripts de juego.

## Herramientas fuera de Unity (`/Tools`)
- `Tools/CompileCheck/check.sh`: compila todos los scripts contra DLLs de referencia de Unity (configuraciones
  editor+legacy, editor+InputSystem, player Android). Requiere .NET SDK.
- `Tools/MapPreview`: ejecuta `IslandLayout.cs` fuera de Unity, valida alturas/pendientes/ríos/senderos y
  dibuja una vista previa aproximada del mapa.
