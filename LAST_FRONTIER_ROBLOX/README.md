# LAST FRONTIER: Tierra Verde (versión Roblox Studio)

Port del juego web a Roblox, escrito en Luau. Usa la misma isla y la misma altura del terreno (verificada punto por punto contra la versión web). Incluye:

- **Sitios**
  - Volcán con fumarola
  - Templos estilo Tikal
  - Villa colonial con iglesia amarilla y pila
  - Aldea de ranchos
  - Lago, ríos, cascada y cueva
  - Bosque nuboso
  - Avioneta estrellada
- **Personaje** de bloques: camisa amarilla, pantalón rojo, bigote y barba.
- **Supervivencia**
  - Salud, hambre, sed, energía y frío nocturno.
  - Día y noche, lluvia y daño por caída.
- **Recursos y objetos**
  - Talar, picar piedra, cortar maguey, recoger jocotes y elotes. Los recursos reaparecen.
  - Mochila con crafteo: hacha, pico, jícara, antorcha, fogata y refugio.
- **Interfaz**
  - Misiones en orden.
  - Mapa con 10 lugares por descubrir.
- **Guardado** con DataStore.

## Cómo abrirlo

**Opción A (la más fácil):** abre `LastFrontier.rbxlx` con Roblox Studio (Archivo → Abrir) y pulsa **Play**.

**Opción B (con Rojo, para editar el código):** instala la extensión de Rojo en Studio y ejecuta `rojo serve` en esta carpeta. Luego conecta desde el plugin.

> La primera vez que das Play, el servidor genera el terreno (unos 1.3 km × 1.3 km). Puede tardar entre 10 y 60 s según tu PC. Mientras tanto verás la pantalla "Generando Tierra Verde…".
> Para que no se regenere cada vez (opcional, no probado), en modo edición (sin Play) escribe en la **Command Bar**:
> `require(game.ServerScriptService.LF.WorldGen).build()`
> Espera a que termine y guarda el lugar. Queda marcado `LF_TerrainBuilt = true` en Workspace y el juego ya no regenera el terreno.

## Ajustes recomendados

1. **Guardar partida:** publica el lugar (Archivo → Publicar en Roblox). Después ve a Game Settings → Security y activa **Enable Studio Access to API Services**. Sin eso el juego funciona, pero no guarda; avisa en la consola.
2. **Cara con tu textura (opcional):**
   1. Sube `../LAST_FRONTIER_WEB/tex/cara_bloque.jpg` como Decal.
   2. Copia su id.
   3. Ponlo en `src/shared/Config.luau` → `FACE_DECAL = "rbxassetid://ID"`.
   
   Si lo dejas vacío, la cara se dibuja con piezas de interfaz.
3. **Avatar:** el juego trae su propio `StarterCharacter` R6. Si las animaciones no se ven bien, pon Game Settings → Avatar → **R6**.

## Controles

| Acción | PC | Móvil |
|---|---|---|
| Moverse / saltar | WASD / Espacio | Joystick / botón saltar |
| Correr | Shift | Botón "Correr" |
| Interactuar (talar, beber, abrir…) | Mantener **E** | Tocar el aviso |
| Mochila | I o B | Botón Mochila |
| Mapa | M | Botón Mapa |
| Cerrar panel | Esc | ✕ |

## Estructura

```
src/shared/     Config, Noise, Layout (isla y terreno), Items (objetos, recetas, misiones)
src/server/     Main, WorldGen (terreno), Structures (edificios), Nature (árboles, recursos),
                Avatar (personaje), Game (reglas, guardado, eventos), Build (utilidades)
src/client/     Main (interfaz, mapa, sonidos, lluvia), UI
src/character/  Health (desactiva la regeneración automática de vida)
```

## Estado de las pruebas (honesto)

**Verificado aquí:**
- Todos los archivos Luau compilan sin errores de sintaxis.
- `selene` con la API de Roblox da 0 errores. Solo quedan avisos de estilo.
- `rojo build` genera el `.rbxlx`.
- La altura del terreno coincide con la versión web en 3000 de 3000 puntos.
- La lógica de misiones y recetas se probó fuera de Roblox.

**NO probado en Roblox Studio real** (no está disponible en este entorno). Pueden necesitar ajustes:
- El tiempo de generación del terreno.
- El aspecto de la cara y el pelo.
- Las animaciones del personaje.
- Los sonidos (`rbxasset://sounds/...`).
- El equilibrio del juego.

Si algo falla, copia el error de la ventana **Output** y lo arreglo.
