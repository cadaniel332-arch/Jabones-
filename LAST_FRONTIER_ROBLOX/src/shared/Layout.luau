--!nonstrict
-- Isla de Tierra Verde: alturas, ríos, senderos y tipos de suelo (en metros).
-- Es la misma isla que la versión web: mismas fórmulas y misma semilla.
local Noise = require(script.Parent.Noise)

local Layout = {}
local fbm = Noise.fbm
local sqrt, min, max, floor = math.sqrt, math.min, math.max, math.floor

local function hyp(a, b)
	return sqrt(a * a + b * b)
end
local function clamp(v, a, b)
	return v < a and a or (v > b and b or v)
end
local function lerp(a, b, t)
	return a + (b - a) * t
end
local function sstep(a, b, x)
	local t = clamp((x - a) / (b - a), 0, 1)
	return t * t * (3 - 2 * t)
end
Layout.hyp, Layout.clamp, Layout.lerp, Layout.sstep = hyp, clamp, lerp, sstep

-- puntos importantes (x este, z sur)
local VOLC, CLOUD, VILLA, VILLAGE = { -20, -225 }, { -175, -150 }, { -250, -55 }, { -265, 120 }
local LAKE, MESA, POOL, RUINS = { 20, -10 }, { 238, -205 }, { 242, -146 }, { 255, -20 }
local CAVEH, CAVE, CRASH, SPAWN, LOOK = { 275, 180 }, { 232, 172 }, { -70, 75 }, { -58, 92 }, { 22, -118 }
Layout.VOLC, Layout.CLOUD, Layout.VILLA, Layout.VILLAGE = VOLC, CLOUD, VILLA, VILLAGE
Layout.LAKE, Layout.MESA, Layout.POOL, Layout.RUINS = LAKE, MESA, POOL, RUINS
Layout.CAVEH, Layout.CAVE, Layout.CRASH, Layout.SPAWN, Layout.LOOK = CAVEH, CAVE, CRASH, SPAWN, LOOK

function Layout.lakeM(x, z)
	local dx, dz = (x - LAKE[1]) / 105, (z - LAKE[2]) / 66
	return sqrt(dx * dx + dz * dz)
end
local lakeM = Layout.lakeM

-- líneas suaves (ríos y senderos)
local function chaikin(p, it)
	for _ = 1, it do
		local q = { p[1] }
		for i = 1, #p - 1 do
			local a, b = p[i], p[i + 1]
			table.insert(q, { a[1] * 0.75 + b[1] * 0.25, a[2] * 0.75 + b[2] * 0.25 })
			table.insert(q, { a[1] * 0.25 + b[1] * 0.75, a[2] * 0.25 + b[2] * 0.75 })
		end
		table.insert(q, p[#p])
		p = q
	end
	return p
end
local function resample(p, step)
	local o = { { p[1][1], p[1][2] } }
	local acc = 0
	for i = 1, #p - 1 do
		local a, b = p[i], p[i + 1]
		local L = hyp(b[1] - a[1], b[2] - a[2])
		if L >= 1e-6 then
			local t = step - acc
			while t <= L do
				table.insert(o, { a[1] + (b[1] - a[1]) * t / L, a[2] + (b[2] - a[2]) * t / L })
				t += step
			end
			acc = L - (t - step)
		end
	end
	local e, l = p[#p], o[#o]
	if hyp(e[1] - l[1], e[2] - l[2]) > step * 0.3 then
		table.insert(o, { e[1], e[2] })
	end
	return o
end
local function mkLine(pts, step)
	local p = resample(chaikin(pts, 3), step)
	local cum = { 0 }
	local x0, x1, z0, z1 = 1e9, -1e9, 1e9, -1e9
	for i = 1, #p do
		if i > 1 then
			cum[i] = cum[i - 1] + hyp(p[i][1] - p[i - 1][1], p[i][2] - p[i - 1][2])
		end
		x0, x1 = min(x0, p[i][1]), max(x1, p[i][1])
		z0, z1 = min(z0, p[i][2]), max(z1, p[i][2])
	end
	return { p = p, cum = cum, len = cum[#cum], x0 = x0, x1 = x1, z0 = z0, z1 = z1 }
end
Layout.mkLine = mkLine

-- distancia de (x,z) a la línea: devuelve d y t (0..1 a lo largo), o nil si está lejos
local function near(L, x, z, m)
	if x < L.x0 - m or x > L.x1 + m or z < L.z0 - m or z > L.z1 + m then
		return nil
	end
	local bd, bs = 1e18, 0
	local p = L.p
	for i = 1, #p - 1 do
		local ax, az = p[i][1], p[i][2]
		local bx, bz = p[i + 1][1] - ax, p[i + 1][2] - az
		local l2 = bx * bx + bz * bz
		if l2 == 0 then
			l2 = 1
		end
		local t = clamp(((x - ax) * bx + (z - az) * bz) / l2, 0, 1)
		local dx, dz = x - ax - bx * t, z - az - bz * t
		local d = dx * dx + dz * dz
		if d < bd then
			bd = d
			bs = L.cum[i] + t * (L.cum[i + 1] - L.cum[i])
		end
	end
	return sqrt(bd), bs / L.len
end
Layout.near = near

Layout.RIVERS = {
	{ L = mkLine({ { 80, 30 }, { 96, 70 }, { 100, 100 }, { 95, 170 }, { 130, 240 }, { 230, 290 }, { 380, 340 } }, 4), hw = 5, s0 = 12.9, s1 = -0.6 },
	{ L = mkLine({ { 242, -144 }, { 205, -115 }, { 160, -70 }, { 118, -28 } }, 4), hw = 3, s0 = 15.5, s1 = 13.05 },
}
local RIVERS = Layout.RIVERS
local TR = {
	{ { -70, 75 }, { -120, 20 }, { -200, -30 }, { -245, -50 } },
	{ { -245, -52 }, { -225, -110 }, { -180, -146 } },
	{ { -70, 75 }, { -150, 100 }, { -248, 118 } },
	{ { -70, 75 }, { -10, 72 }, { 60, 85 }, { 150, 130 }, { 226, 170 } },
	{ { 60, 85 }, { 140, 40 }, { 190, 0 }, { 238, -16 } },
	{ { 240, -15 }, { 262, -80 }, { 246, -136 } },
	{ { -120, 20 }, { -80, -60 }, { -30, -95 }, { 22, -116 } },
}
Layout.TRAILS = {}
for i, t in ipairs(TR) do
	Layout.TRAILS[i] = mkLine(t, 6)
end
local TRAILS = Layout.TRAILS

Layout.FIELDS = {}
for _, f in ipairs({ { -235, 150, 22, 18 }, { -292, 152, 20, 18 }, { -232, 96, 18, 14 }, { -300, 100, 18, 18 } }) do
	table.insert(Layout.FIELDS, { x = f[1], z = f[2], w = f[3], d = f[4] })
end
local FIELDS = Layout.FIELDS
function Layout.inField(x, z, m)
	m = m or 0
	for i, f in ipairs(FIELDS) do
		if math.abs(x - f.x) < f.w / 2 + m and math.abs(z - f.z) < f.d / 2 + m then
			return i
		end
	end
	return nil
end
local inField = Layout.inField

Layout.FLATS = {
	{ c = VILLA, r = 42, w = 18 },
	{ c = VILLAGE, r = 56, w = 18 },
	{ c = RUINS, r = 42, w = 16 },
	{ c = CRASH, r = 22, w = 16 },
	{ c = CAVE, r = 11, w = 10 },
	{ c = LOOK, r = 8, w = 8 },
	{ c = POOL, r = 7, w = 7, t = 14.2 },
}
local FLATS = Layout.FLATS
local ISLETS = { { 45, -25, 13 }, { -12, 4, 8 } }

local function H0(x, z)
	local ex, ez = x / 420, z / 330
	local r = sqrt(ex * ex + ez * ez) + fbm(x * 0.006 + 3.1, z * 0.006 + 7.7, 3) * 0.22
	local hills = fbm(x * 0.012, z * 0.012, 4) * 16 + fbm(x * 0.04 + 11, z * 0.04, 2) * 2.5
	local land = 3 + (1 - r) * 34 + hills * sstep(1, 0.75, r)
	local h = lerp(-26, land, sstep(1.08, 0.94, r))
	local d = hyp(x - VOLC[1], z - VOLC[2])
	local k = max(0, 1 - d / 190)
	h += 184 * k ^ 1.55 + fbm(x * 0.03, z * 0.03, 2) * 3.5 * k * (1 - k) * 4 + fbm(x * 0.09, z * 0.09, 2) * 1.2 * k
	h -= 11 * sstep(15, 5, d)
	d = hyp(x - MESA[1], z - MESA[2])
	h += 26 * sstep(52, 44, d)
	d = hyp(x - CAVEH[1], z - CAVEH[2])
	k = max(0, 1 - d / 85)
	h += 45 * k ^ 1.4
	d = hyp(x - CLOUD[1], z - CLOUD[2])
	k = max(0, 1 - d / 110)
	h += 22 * k * k
	return h
end

local function H1(x, z)
	local h = H0(x, z)
	local m = lakeM(x, z)
	if m < 1.8 then
		if m < 1 then
			h = 12.3 - 5.5 * (1 - m * m)
			for _, s in ipairs(ISLETS) do
				local d = hyp(x - s[1], z - s[2])
				if d < s[3] then
					h = max(h, 10.5 + 5.5 * (1 - d / s[3]))
				end
			end
		else
			local t = 13.7 + (m - 1) * 16
			h = lerp(t, h, sstep(1, 1.8, m))
			if m < 1.25 then
				h = max(h, 13.7)
			end
		end
	end
	return h
end

-- altura final del terreno en metros
function Layout.H(x, z)
	local h = H1(x, z)
	for _, f in ipairs(FLATS) do
		local d = hyp(x - f.c[1], z - f.c[2])
		if d < f.r + f.w then
			if f.t == nil then
				f.t = H1(f.c[1], f.c[2])
			end
			h = lerp(h, f.t, sstep(f.r + f.w, f.r, d))
		end
	end
	if lakeM(x, z) > 0.97 then
		for _, R in ipairs(RIVERS) do
			local qd, qt = near(R.L, x, z, R.hw + 16)
			if qd and qd < R.hw + 16 then
				local s = lerp(R.s0, R.s1, qt)
				if qd < R.hw then
					h = min(h, s - 0.35 - 1.7 * (1 - (qd / R.hw) ^ 2))
				else
					local bank = s + 0.3 + (qd - R.hw) * 0.9
					if h > bank then
						h = lerp(bank, h, sstep(R.hw, R.hw + 16, qd))
					elseif s > 0.5 and qd < R.hw + 2.5 then
						h = bank
					end
				end
			end
		end
	end
	return h
end
local H = Layout.H

-- rejilla de alturas cada 4 m (igual que la web) para muestreo rápido
Layout.G, Layout.CELL, Layout.HALF = 257, 4, 512
local G, CELL, HALF = 257, 4, 512
local HT = nil
function Layout.buildGrid(yieldEvery)
	HT = table.create(G * G, 0)
	local n = 0
	for j = 0, G - 1 do
		for i = 0, G - 1 do
			HT[j * G + i + 1] = H(-HALF + i * CELL, -HALF + j * CELL)
		end
		n += 1
		if yieldEvery and n % yieldEvery == 0 then
			task.wait()
		end
	end
	Layout.HT = HT
	return HT
end
function Layout.gridH(i, j)
	return HT[j * G + i + 1]
end

function Layout.tground(x, z)
	if not HT then
		return H(x, z)
	end
	local fx, fz = (x + HALF) / CELL, (z + HALF) / CELL
	if fx < 0 or fz < 0 or fx >= G - 1 or fz >= G - 1 then
		return -26
	end
	local i, j = floor(fx), floor(fz)
	local u, v = fx - i, fz - j
	local a, b = HT[j * G + i + 1], HT[j * G + i + 2]
	local c, d = HT[(j + 1) * G + i + 1], HT[(j + 1) * G + i + 2]
	if u + v <= 1 then
		return a + (b - a) * u + (c - a) * v
	end
	return d + (c - d) * (1 - u) + (b - d) * (1 - v)
end
local tground = Layout.tground

function Layout.slopeAt(x, z)
	return hyp(tground(x + 1, z) - tground(x - 1, z), tground(x, z + 1) - tground(x, z - 1)) / 2
end
function Layout.nearRiver(x, z, m)
	for _, R in ipairs(RIVERS) do
		local d = near(R.L, x, z, R.hw + m)
		if d and d < R.hw + m then
			return true
		end
	end
	return false
end
local nearRiver = Layout.nearRiver
function Layout.trailDist(x, z, m)
	local td = 1e9
	for _, L in ipairs(TRAILS) do
		local d = near(L, x, z, m)
		if d and d < td then
			td = d
		end
	end
	return td
end
function Layout.onTrail(x, z, m)
	return Layout.trailDist(x, z, m) < m
end

-- agua: nivel y si es dulce
function Layout.waterInfo(x, z)
	local g = tground(x, z)
	if lakeM(x, z) < 1 and g < 13 then
		return 13, true
	end
	for _, R in ipairs(RIVERS) do
		local qd, qt = near(R.L, x, z, R.hw + 1)
		if qd and qd < R.hw + 0.6 then
			local s = lerp(R.s0, R.s1, qt)
			if g < s then
				return s, true
			end
		end
	end
	if hyp(x - POOL[1], z - POOL[2]) < 9 and g < 15.5 then
		return 15.5, true
	end
	if g < 0 then
		return 0, false
	end
	return nil, nil
end

-- tipo de suelo: material de Roblox y color (para el mapa)
local function C(h)
	return { tonumber(h:sub(2, 3), 16) / 255, tonumber(h:sub(4, 5), 16) / 255, tonumber(h:sub(6, 7), 16) / 255 }
end
local function mix(a, b, t)
	return { a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t }
end
local PAL = {
	sand = C("#d8c690"), wet = C("#9f9468"), g1 = C("#74a04a"), g2 = C("#3b6c31"), cloud = C("#2e6248"),
	olive = C("#7d7b4b"), vb = C("#6f5a4b"), vtop = C("#5d4d4c"), rock = C("#7d776d"), mud = C("#6b6247"),
	dirt = C("#b89a68"), f1 = C("#cdbb62"), f2 = C("#8aa448"), plaza = C("#ab9372"), lava = C("#c2401c"),
}
Layout.PAL = PAL

-- devuelve: color {r,g,b}, material (nombre Enum.Material), hierba (bool)
function Layout.surface(x, z, h, sl)
	local m = lakeM(x, z)
	if h < 0.2 and m > 1.05 then
		return mix(PAL.wet, PAL.sand, clamp((h + 6) / 6, 0, 1)), "Sand", false
	end
	local mat = "Grass"
	local c = mix(PAL.g1, PAL.g2, clamp(fbm(x * 0.011 + 50, z * 0.011 - 20, 2) * 1.6 + 0.45, 0, 1))
	local dC = hyp(x - CLOUD[1], z - CLOUD[2])
	if dC < 140 then
		c = mix(c, PAL.cloud, (1 - dC / 140) * 0.8)
		if dC < 105 then
			mat = "LeafyGrass"
		end
	end
	if h > 50 then
		c = mix(c, PAL.olive, sstep(50, 100, h) * 0.7)
	end
	local dV = hyp(x - VOLC[1], z - VOLC[2])
	local onV = sstep(200, 150, dV)
	local vb = onV * sstep(68, 108, h) * 0.92
	c = mix(c, PAL.vb, vb)
	if vb > 0.45 then
		mat = "Sandstone"
	end
	local vt = onV * sstep(125, 170, h)
	c = mix(c, PAL.vtop, vt)
	if vt > 0.5 then
		mat = "Basalt"
	end
	if h < 2.4 and m > 1.1 then
		local t = sstep(1.4, 2.4, h)
		c = mix(PAL.sand, c, t)
		if t < 0.5 then
			mat = "Sand"
		end
	end
	if m < 1.04 then
		local t = sstep(13.8, 12.6, h)
		c = mix(c, PAL.mud, t)
		if t > 0.5 then
			mat = "Mud"
		end
	end
	local rk = sstep(0.62, 0.95, sl) * (1 - onV * 0.85)
	c = mix(c, PAL.rock, rk)
	if rk > 0.5 then
		mat = "Rock"
	end
	if nearRiver(x, z, 1.5) then
		c = mix(c, PAL.mud, 0.8)
		mat = "Mud"
	end
	for _, f in ipairs({ VILLA, VILLAGE, RUINS }) do
		local d = hyp(x - f[1], z - f[2])
		if d < 34 then
			local t = sstep(34, 18, d) * 0.55
			c = mix(c, PAL.plaza, t)
			if t > 0.3 then
				mat = "Pavement"
			end
		end
	end
	if inField(x, z) then
		c = mix(c, ((floor(x / 3) + floor(z / 3)) % 2 == 1) and PAL.f1 or PAL.f2, 0.85)
		mat = "Ground"
	end
	local td = Layout.trailDist(x, z, 4)
	if td < 3.6 then
		local t = sstep(3.6, 1.6, td) * 0.9
		c = mix(c, PAL.dirt, t)
		if t > 0.4 then
			mat = "Ground"
		end
	end
	if dV < 7 then
		c = mix(c, PAL.lava, sstep(7, 4.5, dV))
		mat = "CrackedLava"
	end
	local grass = h > 2.6 and h < 105 and sl < 0.6 and m > 1.07 and td > 3.8 and not inField(x, z, 1)
		and not nearRiver(x, z, 2) and dV > 95
	if grass then
		for _, f in ipairs({ VILLA, VILLAGE, RUINS, CRASH }) do
			if hyp(x - f[1], z - f[2]) <= 26 then
				grass = false
				break
			end
		end
	end
	return c, mat, grass
end

return Layout
