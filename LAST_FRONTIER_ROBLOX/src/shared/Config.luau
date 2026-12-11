--!nonstrict
-- LAST FRONTIER · Tierra Verde (versión Roblox)
-- Ajustes generales. Todas las distancias del mapa están en METROS y se pasan a studs con S.
local Config = {}

Config.S = 2.5 -- studs por metro (un personaje R6 mide ~5.4 studs ≈ 2 m)
Config.DAY_SECONDS = 600 -- un día completo de juego dura 10 minutos
Config.WALK = 12
Config.RUN = 20
Config.SAVE_KEY = "LastFrontier_TierraVerde_v1"

-- Si subes la cara del personaje a Roblox (Creator Hub > Decals) pon aquí su id, por ejemplo "rbxassetid://123456".
-- Vacío = la cara se dibuja con piezas de interfaz (cejas, ojos y barba de candado).
Config.FACE_DECAL = ""

-- Colores del personaje (hoja de bloques del usuario)
Config.CHAR = {
	skin = Color3.fromRGB(204, 131, 78),
	shirt = Color3.fromRGB(255, 210, 31),
	black = Color3.fromRGB(27, 23, 20),
	pants = Color3.fromRGB(163, 24, 42),
	pantsDark = Color3.fromRGB(138, 18, 34),
	white = Color3.fromRGB(241, 239, 233),
	hair = {
		Color3.fromRGB(42, 26, 18),
		Color3.fromRGB(58, 38, 29),
		Color3.fromRGB(33, 21, 15),
		Color3.fromRGB(74, 50, 38),
	},
}

return Config
