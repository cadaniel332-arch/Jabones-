--!nonstrict
-- Objetos, recetas, misiones y lugares de Tierra Verde (igual que la versión web).
local Items = {}

Items.ITEMS = {
	madera = { n = "Madera" },
	piedra = { n = "Piedra" },
	fibra = { n = "Fibra de maguey" },
	jocote = { n = "Jocotes", eat = { f = 8, w = 4 }, d = "Hambre +8, sed +4" },
	elote = { n = "Elote", eat = { f = 12 }, d = "Hambre +12. Ásalo en una fogata." },
	asado = { n = "Elote asado", eat = { f = 30, hp = 6 }, d = "Hambre +30, salud +6" },
	agua = { n = "Agua dulce", drink = 30, d = "Sed +30" },
	hacha = { n = "Hacha de piedra", d = "Talas y cortas el doble" },
	pico = { n = "Pico de piedra", d = "Picas el doble de piedra" },
	jicara = { n = "Jícara", d = "Llevas hasta 4 de agua dulce" },
	antorcha = { n = "Antorcha", d = "Luz y calor por 3 minutos" },
	fogata = { n = "Fogata", d = "Colócala para calentarte y asar elotes" },
	refugio = { n = "Refugio", d = "Colócalo para dormir, guardar y reaparecer" },
}
Items.ORDER = { "madera", "piedra", "fibra", "jocote", "elote", "asado", "agua", "antorcha", "fogata", "refugio", "hacha", "pico", "jicara" }

-- colores de los iconos del inventario
Items.COLOR = {
	madera = Color3.fromRGB(154, 106, 58), piedra = Color3.fromRGB(156, 152, 143), fibra = Color3.fromRGB(134, 184, 150),
	jocote = Color3.fromRGB(232, 162, 31), elote = Color3.fromRGB(240, 210, 90), asado = Color3.fromRGB(201, 138, 46),
	agua = Color3.fromRGB(85, 180, 234), hacha = Color3.fromRGB(168, 164, 155), pico = Color3.fromRGB(168, 164, 155),
	jicara = Color3.fromRGB(138, 90, 46), antorcha = Color3.fromRGB(245, 155, 44), fogata = Color3.fromRGB(242, 120, 44),
	refugio = Color3.fromRGB(180, 154, 92),
}

Items.RECIPES = {
	{ id = "hacha", req = { madera = 3, piedra = 2, fibra = 2 }, one = true },
	{ id = "pico", req = { madera = 3, piedra = 3, fibra = 2 }, one = true },
	{ id = "jicara", req = { madera = 2, fibra = 1 }, one = true },
	{ id = "antorcha", req = { madera = 1, fibra = 1 } },
	{ id = "fogata", req = { madera = 5, piedra = 4 } },
	{ id = "refugio", req = { madera = 12, fibra = 6, piedra = 4 } },
}
Items.REQ_ORDER = { "madera", "piedra", "fibra" }

-- id, nombre, tipo, x, z, radio de descubrimiento (metros)
Items.POIS = {
	{ "volcan", "Volcán Aurora", "volcano", -20, -215, 125 },
	{ "nuboso", "Bosque Nuboso", "forest", -175, -150, 80 },
	{ "villa", "Villa Abandonada", "settle", -250, -55, 55 },
	{ "aldea", "Aldea Rural", "settle", -265, 120, 65 },
	{ "lago", "Lago Esperanza", "lake", 20, -10, 125 },
	{ "cascada", "Cascada Escondida", "fall", 242, -150, 45 },
	{ "ruinas", "Ruinas Mayas", "ruins", 255, -20, 55 },
	{ "cueva", "Cueva del Eco", "cave", 232, 172, 35 },
	{ "rio", "Río Claro", "river", 97, 140, 45 },
	{ "avion", "Restos del accidente", "camp", -70, 75, 30 },
}

local function cnt(S, id)
	return S.inv[id] or 0
end
local function discCount(S)
	local n = 0
	for _ in pairs(S.disc) do
		n += 1
	end
	return n
end
Items.discCount = discCount
local function placedHas(S, k)
	for _, p in ipairs(S.placed) do
		if p.k == k then
			return true
		end
	end
	return false
end

-- misiones: texto, condición y progreso (se calculan con el estado del jugador S)
Items.QUESTS = {
	{ t = "Abre la caja de suministros junto al avión", ok = function(S) return S.crate end },
	{ t = "Recoge 5 de madera de los árboles", ok = function(S) return (S.got.madera or 0) >= 5 end,
		pr = function(S) return math.min(5, S.got.madera or 0) .. "/5" end },
	{ t = "Corta 3 de fibra de maguey (plantas azuladas)", ok = function(S) return (S.got.fibra or 0) >= 3 end,
		pr = function(S) return math.min(3, S.got.fibra or 0) .. "/3" end },
	{ t = "Fabrica un hacha de piedra en la mochila", ok = function(S) return cnt(S, "hacha") > 0 end },
	{ t = "Bebe agua dulce del lago, un río o el pozo", ok = function(S) return S.q.drank == true end },
	{ t = "Fabrica y coloca una fogata", ok = function(S) return placedHas(S, "fogata") end },
	{ t = "Construye un refugio y duerme en él", ok = function(S) return S.q.slept == true end },
	{ t = "Descubre los 10 lugares de Tierra Verde", ok = function(S) return discCount(S) >= 10 end,
		pr = function(S) return discCount(S) .. "/10" end },
}

function Items.currentQuest(S)
	for _, q in ipairs(Items.QUESTS) do
		if not q.ok(S) then
			return q
		end
	end
	return nil
end

function Items.canCraft(S, r)
	if r.one and cnt(S, r.id) > 0 then
		return false
	end
	for k, v in pairs(r.req) do
		if cnt(S, k) < v then
			return false
		end
	end
	return true
end

function Items.fresh()
	return {
		v = 1, hp = 100, food = 85, water = 75, en = 100, inv = {}, got = {}, disc = {}, placed = {},
		spawn = nil, crate = false, q = {}, won = false, torch = 0,
	}
end

return Items
