# LAST FRONTIER

Juego de supervivencia 3D para móviles (Android primero, iOS después) en Unity 6 LTS + URP.
Un solo jugador, sin conexión, cámara en 1ª/3ª persona, en la isla ficticia **Tierra Verde**, inspirada en Guatemala.

**Estado:** Fase 1 (MVP 0.1). El código está completo y compila contra las DLLs de referencia de Unity,
pero **todavía no se ha probado en el editor de Unity ni en un dispositivo**.

## Inicio rápido
1. Crea un proyecto **Universal 3D** en Unity 6 LTS y copia dentro `LAST_FRONTIER/Assets/` (o abre `LAST_FRONTIER/` con Unity Hub).
2. Menú **Last Frontier → 1. Configurar proyecto (Android)** → reinicia el editor.
3. **Last Frontier → 2. Generar mundo y escenas**.
4. **Last Frontier → 3. Abrir Boot y jugar**.

Guía completa: [`LAST_FRONTIER/Assets/Documentation/01_CONFIGURACION.md`](LAST_FRONTIER/Assets/Documentation/01_CONFIGURACION.md)

## Documentación
- [Configuración](LAST_FRONTIER/Assets/Documentation/01_CONFIGURACION.md)
- [Arquitectura](LAST_FRONTIER/Assets/Documentation/02_ARQUITECTURA.md)
- [Mapa Tierra Verde](LAST_FRONTIER/Assets/Documentation/03_MAPA_TIERRA_VERDE.md)
- [QA Fase 1 y limitaciones](LAST_FRONTIER/Assets/Documentation/04_QA_FASE1.md)
- [Plan de desarrollo](LAST_FRONTIER/Assets/Documentation/05_PLAN_DESARROLLO.md)

## Herramientas
- `Tools/CompileCheck/check.sh` — comprueba que los scripts compilan sin Unity (requiere .NET SDK).
- `Tools/MapPreview` — `dotnet run -c Release -- salida.ppm` valida el terreno y genera una vista previa del mapa.
