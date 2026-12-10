# LAST FRONTIER — Configuración del proyecto (Fase 1 / MVP 0.1)

## Requisitos
- Unity Hub + **Unity 6 LTS (6000.0.x)** con módulo **Android Build Support** (OpenJDK + Android SDK & NDK).
- PC con Windows 10/11 o macOS. Para probar en móvil: un Android 8.0+ (API 26) con depuración USB activada.

## Opción A (recomendada): proyecto nuevo + copiar Assets
1. Unity Hub → **New project** → plantilla **Universal 3D** (URP) → nombre `LAST_FRONTIER`.
2. Cierra Unity. Copia la carpeta `LAST_FRONTIER/Assets/` de este repositorio dentro del proyecto nuevo (fusiona/reemplaza).
3. Abre el proyecto. Instala **Input System** si no está: *Window → Package Manager → Unity Registry → Input System → Install*.
   (Si Unity pregunta por activar el nuevo backend de input, responde **No** por ahora; lo configura el paso 4.)
4. Menú **Last Frontier → 1. Configurar proyecto (Android)**.
   Configura: empresa/producto, `com.lastfrontier.game`, horizontal, IL2CPP, ARM64, API mínima 26, color Linear,
   Vulkan + OpenGLES3, URP ajustado para móvil e **Input Handling = Both**. Acepta reiniciar el editor.
5. Menú **Last Frontier → 2. Generar mundo y escenas**. Genera (tarda 1–3 min):
   materiales, texturas, iconos, vegetación, recursos, terreno de la isla *Tierra Verde*, estructuras,
   mapa (`Assets/UI/Generated/Map_TierraVerde.png`), UI y las escenas `Boot`, `MainMenu`, `SurvivalPrototype`
   ya añadidas a *Build Settings*.
6. Menú **Last Frontier → 3. Abrir Boot y jugar**.
7. Opcional: **Last Frontier → Validar proyecto** muestra en la consola qué falta o está mal configurado.

## Opción B: abrir la carpeta directamente
Unity Hub → **Add → Add project from disk** → selecciona `LAST_FRONTIER/`. El `Packages/manifest.json`
incluido instala URP, Input System y uGUI. Si Hub pide otra versión 6000.0.x, elige la que tengas instalada.
Después sigue desde el paso 4.

## Controles de PC (para probar en el editor)
| Acción | Tecla |
|---|---|
| Mover | WASD / flechas |
| Mirar | Mantener clic derecho + ratón |
| Correr | Shift |
| Saltar | Espacio |
| Agacharse | C |
| Interactuar / recolectar | E |
| Cambiar 1ª/3ª persona | V |
| Mapa | M |
| Pausa | Esc |
También funciona con mando (gamepad) si Input System está activo.

## Controles móviles
Joystick izquierdo (mover), zona derecha arrastrable (mirar), botones SALTAR, CORRER (mantener), USAR, AGACHAR,
MAPA, 1P/3P y pausa (II). Tamaño y transparencia de botones se cambian en **Ajustes**.

Para simular en el editor: *Window → General → Device Simulator*, o compilar a un teléfono.

## Compilar APK de prueba
1. *File → Build Profiles* → **Android** → *Switch Platform* (el paso 1 ofrece hacerlo).
2. Conecta el teléfono → **Build And Run**.
3. Para publicar en Google Play se necesitará AAB + keystore propia (Fase 9; no se incluye ninguna clave).

## Regenerar el mundo
Puedes ejecutar **2. Generar mundo y escenas** las veces que quieras: borra y recrea las carpetas `Generated`
y las tres escenas. **No edites a mano** esas carpetas ni las escenas generadas si quieres conservar los cambios;
modifica el código en `Assets/Scripts/Editor/` (p. ej. `IslandLayout.cs` para el mapa).
Los ítems (`Assets/ScriptableObjects/Items/`) sí se conservan si los editas.

## Problemas comunes
- **Materiales rosas**: el proyecto no usa URP. Ejecuta el paso 1 (crea/asigna un asset URP) y luego el paso 2.
- **Errores `UnityEngine.InputSystem` no encontrado**: instala el paquete Input System.
- **Los botones táctiles no responden**: debe existir un `EventSystem` en la escena (lo crea el paso 2).
- **Progreso de descubrimientos raro**: *Last Frontier → Borrar progreso guardado (PlayerPrefs)*.
