--!nonstrict
-- Construcciones de Tierra Verde: villa, aldea, ruinas estilo Tikal, cueva, restos del avión y puentes.
local RS = game:GetService("ReplicatedStorage")
local LF = RS:WaitForChild("LF")
local Layout = require(LF:WaitForChild("Layout"))
local Noise = require(LF:WaitForChild("Noise"))
local Build = require(script.Parent:WaitForChild("Build"))

local Structures = {}
local box, at, rel, cyl, ball = Build.box, Build.at, Build.rel, Build.cyl, Build.ball
local tground = Layout.tground
local M = Enum.Material
local TAU = math.pi * 2
local rnd = Noise.rng(97)

local ADOBE, TILE, DARK, WOOD = "#c9a27a", "#9c3d28", "#2b211a", "#7a5534"
local THATCH, STONE = "#b49a5c", "#9b978a"
local YELLOW, TRIM = "#e9b93a", "#f3ecd9"

local function house(f, x, z, a, broken)
	local y = tground(x, z) - 0.15
	local b = at(x, y, z, -a)
	local m = Build.model("Casa", f)
	if not broken then
		box(m, 7, 3.2, 6, rel(b, 0, 1.6, 0), ADOBE, M.Plaster)
		Build.gable(m, 7.8, 1.9, 6.9, rel(b, 0, 3.2, 0), TILE, M.ClayRoofTiles)
		box(m, 1.1, 2, 0.12, rel(b, 0, 1, 3.02), DARK, M.WoodPlanks)
		box(m, 0.9, 0.8, 0.12, rel(b, -2.2, 1.8, 3.02), DARK, M.WoodPlanks)
		box(m, 0.9, 0.8, 0.12, rel(b, 2.2, 1.8, 3.02), DARK, M.WoodPlanks)
	else
		box(m, 7, 2.4, 0.4, rel(b, 0, 1.2, -2.8), ADOBE, M.Plaster)
		box(m, 0.4, 1.7, 6, rel(b, -3.3, 0.85, 0), ADOBE, M.Plaster)
		box(m, 2.6, 1.1, 0.4, rel(b, 2.2, 0.55, 2.8), ADOBE, M.Plaster)
		for _ = 1, 5 do
			box(m, 0.4 + rnd() * 0.6, 0.25, 0.3 + rnd() * 0.5, rel(b, (rnd() - 0.5) * 5, 0.12, (rnd() - 0.5) * 4, rnd() * 3), ADOBE, M.Plaster)
		end
		box(m, 4, 0.12, 0.25, rel(b, 1, 1.1, 0, 0, 0, 0.4), WOOD, M.Wood)
	end
end

local function rancho(f, x, z, a)
	local y = tground(x, z) - 0.15
	local b = at(x, y, z, -a)
	local m = Build.model("Rancho", f)
	box(m, 5, 2.4, 5, rel(b, 0, 1.2, 0), "#b98e62", M.Plaster)
	box(m, 1, 1.8, 0.12, rel(b, 0, 0.9, 2.52), DARK, M.WoodPlanks)
	Build.pyramid(m, 6.2, 2.9, rel(b, 0, 2.4, 0), THATCH, M.Grass, 5)
end

local function water(f, hooks, x, z, name, r)
	local y = tground(x, z)
	local w = box(f, r * 1.6, 0.2, r * 1.6, at(x, y + 0.7, z), "#4a9fd0", M.Glass, { Transparency = 0.25, CanCollide = false, Name = "Agua" })
	hooks.water(w, name)
	return w, y
end

local function villa(f, hooks)
	local V = Layout.VILLA
	-- iglesia colonial amarilla (estilo Antigua)
	do
		local x, z = -250, -84
		local y = tground(x, z) - 0.2
		local b = at(x, y, z, 0)
		local m = Build.model("Iglesia", f)
		box(m, 9, 7, 16, rel(b, 0, 3.5, 0), YELLOW, M.Plaster)
		box(m, 11, 10, 1, rel(b, 0, 5, 8.4), YELLOW, M.Plaster)
		box(m, 11.4, 0.5, 1.3, rel(b, 0, 10, 8.4), TRIM, M.Plaster)
		box(m, 11.4, 0.4, 1.3, rel(b, 0, 6.8, 8.4), TRIM, M.Plaster)
		for _, ox in ipairs({ -4.6, -1.8, 1.8, 4.6 }) do
			box(m, 0.6, 10, 0.4, rel(b, ox, 5, 9.0), TRIM, M.Plaster)
		end
		box(m, 1.8, 3.2, 0.15, rel(b, 0, 1.6, 8.95), DARK, M.WoodPlanks)
		box(m, 1.2, 1.2, 0.15, rel(b, 0, 6.6, 8.95), DARK, M.Glass)
		box(m, 4, 1.4, 1, rel(b, 0, 10.9, 8.4), YELLOW, M.Plaster)
		for _, sx in ipairs({ -6.5, 6.5 }) do
			box(m, 3.6, 14, 3.6, rel(b, sx, 7, 7), YELLOW, M.Plaster)
			box(m, 3.8, 0.4, 3.8, rel(b, sx, 12.2, 7), TRIM, M.Plaster)
			box(m, 1.2, 1.6, 3.7, rel(b, sx, 11.6 - 2.2, 7), DARK, M.Slate)
			box(m, 3.7, 1.6, 1.2, rel(b, sx, 11.6 - 2.2, 7), DARK, M.Slate)
			Build.pyramid(m, 3.2, 3, rel(b, sx, 14, 7), "#c9b070", M.Plaster, 4)
		end
		Build.gable(m, 16.6, 2.6, 9.6, rel(b, 0, 7, 0, math.pi / 2), TILE, M.ClayRoofTiles)
	end
	for _, h in ipairs({ { -226, -48, 0.2, false }, { -274, -44, -0.15, false }, { -262, -24, 0, true }, { -236, -26, 0.1, false }, { -283, -66, 0.5, true }, { -220, -72, -0.4, true } }) do
		house(f, h[1], h[2], h[3], h[4])
	end
	-- pila
	local y = tground(V[1], V[2])
	cyl(f, 1.75, 0.9, at(V[1], y + 0.45, V[2]), STONE, M.Cobblestone)
	cyl(f, 0.3, 1.8, at(V[1], y + 0.9, V[2]), STONE, M.Cobblestone)
	local w = box(f, 2.6, 0.1, 2.6, at(V[1], y + 0.85, V[2]), "#4a9fd0", M.Glass, { Transparency = 0.2, CanCollide = false, Name = "Agua" })
	hooks.water(w, "la pila")
end

local function aldea(f, hooks)
	local V = Layout.VILLAGE
	for i = 0, 4 do
		local a = i / 5 * TAU + 0.35
		rancho(f, V[1] + math.cos(a) * 17, V[2] + math.sin(a) * 17, a + math.pi / 2)
	end
	local y = tground(V[1], V[2])
	cyl(f, 1.25, 1, at(V[1], y + 0.5, V[2]), STONE, M.Cobblestone)
	box(f, 0.2, 2.4, 0.2, at(V[1] - 1.1, y + 1.2, V[2]), WOOD, M.Wood)
	box(f, 0.2, 2.4, 0.2, at(V[1] + 1.1, y + 1.2, V[2]), WOOD, M.Wood)
	box(f, 2.6, 0.2, 0.2, at(V[1], y + 2.35, V[2]), WOOD, M.Wood)
	local w = box(f, 1.7, 0.1, 1.7, at(V[1], y + 0.8, V[2]), "#1e4a63", M.Glass, { Transparency = 0.1, CanCollide = false, Name = "Agua" })
	hooks.water(w, "el pozo")
	for _, fl in ipairs(Layout.FIELDS) do
		local fy = tground(fl.x, fl.z)
		for _, s in ipairs({ -1, 1 }) do
			box(f, fl.w, 0.12, 0.12, at(fl.x, fy + 0.8, fl.z + s * (fl.d / 2 + 0.6)), WOOD, M.Wood)
			box(f, 0.12, 0.12, fl.d, at(fl.x + s * (fl.w / 2 + 0.6), fy + 0.8, fl.z), WOOD, M.Wood)
			for k = 0, 4 do
				local t = k / 4 - 0.5
				box(f, 0.15, 1, 0.15, at(fl.x + t * fl.w, fy + 0.5, fl.z + s * (fl.d / 2 + 0.6)), WOOD, M.Wood)
			end
		end
	end
end

-- Ruinas Mayas estilo Tikal
local function ruinas(f)
	local rx, rz = Layout.RUINS[1], Layout.RUINS[2]
	local b = tground(rx, rz) - 0.05
	local m = Build.model("RuinasMayas", f)
	local SC = { "#857f70", "#7a7566", "#8f8a79", "#716c5f", "#807a69" }
	local function sc()
		return SC[math.floor(rnd() * #SC) + 1]
	end
	local function stone(w, h, d, x, y, z, c, ry, mat)
		return box(m, w, h, d, at(x, y, z, ry or 0), c or sc(), mat or M.Limestone)
	end
	local function moss(w, h, d, x, y, z)
		return box(m, w, h, d, at(x, y, z), rnd() < 0.5 and "#5f7f36" or "#4d6e2e", M.LeafyGrass, { CanCollide = false })
	end
	local function temple(cx, cz, dir, n, h0, h1, th, sw)
		for i = 0, n - 1 do
			local hs = h0 + (h1 - h0) * i / (n - 1)
			local y = b + th * i
			stone(hs * 2, th, hs * 2, cx, y + th / 2, cz, nil, 0, M.Slate)
			stone(hs * 2 - 0.3, 0.35, hs * 2 - 0.3, cx, y + th - 0.17, cz, "#9a9481", 0, M.Limestone)
			for _ = 1, 12 do
				local side = math.floor(rnd() * 4)
				local t = (rnd() - 0.5) * hs * 1.6
				local ox = side < 2 and ((side == 1 and 1 or -1) * (hs + 0.05)) or t
				local oz = side < 2 and t or ((side == 2 and 1 or -1) * (hs + 0.05))
				moss(0.25 + rnd() * 0.6, 0.15 + rnd() * 1.6, 0.25 + rnd() * 0.6, cx + ox, y + th - 0.4 - rnd() * 0.6, cz + oz)
			end
		end
		local top = b + th * n
		local xe = cx + dir * h1
		local run = math.max(h0 + 2 - h1, n * th / 1.7)
		local xs = xe + dir * run
		local ns = math.floor(n * th / 0.45 + 0.5)
		for k = 0, ns - 1 do
			local t = (k + 1) / ns
			local x = xs + (xe - xs) * (k + 0.5) / ns
			local hgt = n * th * t
			stone(run / ns + 0.03, hgt, sw, x, b + hgt / 2, cz, (k % 2 == 1) and "#8f8a78" or "#9a9583", 0, M.Limestone).CanCollide = false
		end
		stone(run + 0.4, n * th * 0.5, 0.5, (xs + xe) / 2, b + n * th * 0.25, cz - sw / 2 - 0.25, "#8a8576")
		stone(run + 0.4, n * th * 0.5, 0.5, (xs + xe) / 2, b + n * th * 0.25, cz + sw / 2 + 0.25, "#8a8576")
		-- rampa invisible sobre la escalinata para poder subir caminando
		local S = Build.S
		local mid = Vector3.new((xs + xe) / 2 * S, (b + n * th / 2 + 0.25) * S, cz * S)
		local toward = Vector3.new((xe - xs), 0, 0).Unit
		local rp = Instance.new("WedgePart")
		rp.Anchored = true
		rp.Transparency = 1
		rp.Size = Vector3.new(sw * S, n * th * S, run * S)
		rp.CFrame = CFrame.lookAt(mid, mid - toward)
		rp.Name = "RampaEscalinata"
		rp.Parent = m
		-- santuario con crestería
		local sd, sh = h1 * 1.25, th * 1.9
		local sx = cx - dir * h1 * 0.25
		stone(sd, sh, h1 * 1.7, sx, top + sh / 2, cz, nil, 0, M.Slate)
		stone(sd + 0.4, 0.4, h1 * 1.7 + 0.4, sx, top + sh, cz, "#9a9481")
		box(m, 0.2, sh * 0.6, h1 * 0.45, at(sx + dir * (sd / 2 + 0.02), top + sh * 0.3, cz), "#1c1712", M.Slate)
		local cw, ch = h1 * 1.35, th * 2.2
		local cxx = sx - dir * sd * 0.2
		stone(sd * 0.45, ch, cw, cxx, top + sh + ch / 2, cz, nil, 0, M.Slate)
		stone(sd * 0.38, ch * 0.45, cw * 0.7, cxx, top + sh + ch + ch * 0.22, cz)
		for _, zz in ipairs({ -cw * 0.25, cw * 0.25 }) do
			box(m, 0.15, ch * 0.35, cw * 0.16, at(cxx + dir * (sd * 0.225 + 0.02), top + sh + ch * 0.55, cz + zz), "#4a4438", M.Slate)
		end
		for _ = 1, 6 do
			moss(0.3 + rnd() * 0.5, 0.2 + rnd() * 0.8, 0.3 + rnd() * 0.5, sx + (rnd() - 0.5) * sd, top + sh + 0.2, cz + (rnd() - 0.5) * h1 * 1.5)
		end
	end
	temple(rx + 12, rz, -1, 9, 12, 4.6, 3, 5.5)
	temple(rx - 30, rz, 1, 6, 7.5, 3.4, 2.4, 4)
	box(m, 32, 0.16, 30, at(rx - 3, b + 0.1, rz), "#8f8878", M.Cobblestone)
	-- acrópolis norte
	stone(22, 1.6, 9, rx - 6, b + 0.8, rz - 27)
	for k = 0, 2 do
		local x = rx - 14 + k * 8
		stone(4.5, 3.4, 4, x, b + 1.6 + 1.7, rz - 28, nil, 0, M.Slate)
		box(m, 1.1, 1.8, 0.15, at(x, b + 2.5, rz - 25.95), "#1c1712", M.Slate)
	end
	local function ruinWall(x0, z0, len, ax, h)
		for k = 0, len - 1 do
			local hh = h
			if rnd() < 0.35 then
				hh = math.max(0, h - math.floor(rnd() * h))
			end
			for j = 0, hh - 1 do
				if rnd() >= 0.12 then
					local x = x0 + (ax and k * 1.2 or 0)
					local z = z0 + (ax and 0 or k * 1.2)
					stone(1.18, 0.9, 1.1, x + (rnd() - 0.5) * 0.08, b + 0.45 + j * 0.9, z + (rnd() - 0.5) * 0.08, nil, (rnd() - 0.5) * 0.08)
				end
			end
		end
	end
	ruinWall(rx - 24, rz - 20, 9, true, 3)
	ruinWall(rx + 2, rz + 22, 8, true, 2)
	ruinWall(rx - 26, rz + 16, 6, false, 3)
	ruinWall(rx + 30, rz - 14, 7, false, 2)
	for _ = 1, 26 do
		local a, r = rnd() * TAU, 22 + rnd() * 16
		local x, z = rx + math.cos(a) * r, rz + math.sin(a) * r
		local s = 0.6 + rnd() * 0.7
		stone(s * 1.3, s * 0.8, s, x, tground(x, z) + s * 0.35, z, nil, rnd() * TAU)
	end
	for _, o in ipairs({ { -7, -6 }, { -7, 6 }, { -16, -6 }, { -16, 6 } }) do
		stone(1.3, 3.4, 0.6, rx + o[1], b + 1.7, rz + o[2], "#8f8670")
		cyl(m, 0.8, 0.6, at(rx + o[1] + (o[1] > -10 and -1.6 or 1.6), b + 0.3, rz + o[2]), "#8f8670", M.Limestone)
	end
end

local function cueva(f, hooks)
	local x, z = Layout.CAVE[1], Layout.CAVE[2]
	local y = tground(x, z)
	local m = Build.model("CuevaDelEco", f)
	box(m, 0.3, 5.2, 7.2, at(x + 3.2, y + 2.6, z), "#050505", M.SmoothPlastic, { CanCollide = false })
	for _, r in ipairs({ { 3, 1.2, -5, 2.6 }, { 3, 1.2, 5, 2.6 }, { 3.6, 5.6, 0, 3.2 }, { 4, 4, -4, 2.4 }, { 4, 4, 4, 2.4 } }) do
		box(m, r[4] * 1.7, r[4] * 1.5, r[4] * 1.7, at(x + r[1], y + r[2], z + r[3], rnd() * TAU, rnd() * 0.4), "#6c6a64", M.Rock)
	end
	for _ = 1, 4 do
		box(m, 0.5, 1.2 + rnd() * 1.4, 0.5, at(x + 1.5 + rnd() * 1.2, y + 0.6, z + (rnd() - 0.5) * 4.5, rnd()), "#8b867c", M.Rock)
	end
	local sx, sz = x - 6, z + 4
	local w, sy = water(m, hooks, sx, sz, "el manantial", 1.4)
	w.CFrame = at(sx, sy + 0.08, sz)
	for i = 0, 6 do
		local a = i / 7 * TAU
		box(m, 0.6, 0.45, 0.6, at(sx + math.cos(a) * 1.6, sy + 0.15, sz + math.sin(a) * 1.6, a), STONE, M.Rock)
	end
end

local function manantialNuboso(f, hooks)
	local sx, sz = Layout.CLOUD[1] + 8, Layout.CLOUD[2] + 6
	local w, sy = water(f, hooks, sx, sz, "el manantial", 1.4)
	w.CFrame = at(sx, sy + 0.08, sz)
	for i = 0, 6 do
		local a = i / 7 * TAU
		box(f, 0.6, 0.45, 0.6, at(sx + math.cos(a) * 1.6, sy + 0.15, sz + math.sin(a) * 1.6, a), STONE, M.Rock)
	end
end

local function avion(f, hooks)
	local x, z = Layout.CRASH[1], Layout.CRASH[2]
	local y = tground(x, z)
	local a = 0.6
	local b = at(x, y, z, -a)
	local m = Build.model("RestosDelAvion", f)
	cyl(m, 1.05, 8, rel(b, 0, 1.2, 0, 0, 0, -0.08) * CFrame.Angles(0, 0, -math.pi / 2), "#e6e6e0", M.Metal)
	cyl(m, 1.1, 2.2, rel(b, -1.2, 1.3, 0, 0, 0, -0.08) * CFrame.Angles(0, 0, -math.pi / 2), "#b8342a", M.Metal)
	ball(m, 1.05, rel(b, -4.2, 1.45, 0), "#cfcfc8", M.Metal)
	box(m, 1.6, 2.4, 0.15, rel(b, 3.8, 2.4, 0, 0, 0, -0.3), "#e6e6e0", M.Metal)
	box(m, 1.2, 0.12, 4, rel(b, 3.6, 1.6, 0), "#e6e6e0", M.Metal)
	box(m, 1.6, 0.16, 5.5, rel(b, -1, 1.1, -3.6, 0, 0.25, 0), "#e6e6e0", M.CorrodedMetal)
	box(m, 1.6, 0.16, 4.5, rel(b, 4, 0.15, 6.5, 0.8), "#d8d8d0", M.CorrodedMetal)
	local sm = Instance.new("Smoke")
	sm.Color = Color3.fromHex("#6f6a66")
	sm.Opacity = 0.25
	sm.RiseVelocity = 4
	sm.Size = 3
	sm.Parent = box(m, 0.5, 0.5, 0.5, rel(b, -4.6, 2, 0), "#333333", M.Metal, { Transparency = 1, CanCollide = false })
	-- caja de suministros
	local cx, cz = x + 6, z + 8
	local cy = tground(cx, cz)
	local crate = box(m, 1.2, 0.8, 0.9, at(cx, cy + 0.4, cz), "#8b6a3e", M.WoodPlanks, { Name = "Caja" })
	box(m, 1.24, 0.12, 0.94, at(cx, cy + 0.5, cz), "#5a4632", M.Wood)
	local lid = box(m, 1.2, 0.12, 0.9, at(cx, cy + 0.86, cz), "#8b6a3e", M.WoodPlanks, { Name = "Tapa" })
	hooks.crate(crate, lid)
	-- fogata apagada
	local fx, fz = x - 7, z + 5
	local fy = tground(fx, fz)
	for i = 0, 7 do
		local aa = i / 8 * TAU
		box(m, 0.5, 0.35, 0.5, at(fx + math.cos(aa) * 0.9, fy + 0.12, fz + math.sin(aa) * 0.9, aa), STONE, M.Rock)
	end
	for i = 0, 2 do
		box(m, 1.3, 0.2, 0.2, at(fx, fy + 0.2, fz, i), "#2e241c", M.Wood)
	end
end

local function fumarola(f)
	local V = Layout.VOLC
	local y = tground(V[1], V[2])
	local p = box(f, 2, 1, 2, at(V[1], y + 1, V[2]), "#333333", M.Basalt, { Transparency = 1, CanCollide = false, Name = "Fumarola" })
	local sm = Instance.new("Smoke")
	sm.Color = Color3.fromHex("#d8d2cc")
	sm.Opacity = 0.18
	sm.RiseVelocity = 9
	sm.Size = 25
	sm.Parent = p
	local l = Instance.new("PointLight")
	l.Color = Color3.fromHex("#ff7a2a")
	l.Range = 40
	l.Brightness = 3
	l.Parent = p
end

local function puentes(f)
	for _, L in ipairs(Layout.TRAILS) do
		for _, R in ipairs(Layout.RIVERS) do
			local run = nil
			local function flush()
				if not run then
					return
				end
				local i, p = run.i, L.p
				local pa, pb = p[math.max(1, i - 1)], p[math.min(#p, i + 1)]
				local ang = math.atan2(pb[2] - pa[2], pb[1] - pa[1])
				local half = R.hw + 5
				local cx, cz = p[i][1], p[i][2]
				local ex, ez = math.cos(ang) * half, math.sin(ang) * half
				local s = Layout.lerp(R.s0, R.s1, run.t)
				local t0 = math.max(tground(cx - ex, cz - ez) + 0.12, s + 0.5)
				local t1 = math.max(tground(cx + ex, cz + ez) + 0.12, s + 0.5)
				local tilt = math.atan2(t1 - t0, 2 * half)
				local base = at(cx, (t0 + t1) / 2, cz, -ang) * CFrame.Angles(0, 0, tilt)
				box(f, 2 * half, 0.3, 3.2, rel(base, 0, -0.15, 0), WOOD, M.WoodPlanks)
				box(f, 2 * half, 0.12, 0.12, rel(base, 0, 0.85, 1.5), "#5e4128", M.Wood)
				box(f, 2 * half, 0.12, 0.12, rel(base, 0, 0.85, -1.5), "#5e4128", M.Wood)
				run = nil
			end
			for i = 1, #L.p do
				local d, t = Layout.near(R.L, L.p[i][1], L.p[i][2], R.hw + 2)
				if d and d < R.hw + 1.5 then
					if not run or d < run.d then
						run = { i = i, d = d, t = t }
					end
				else
					flush()
				end
			end
			flush()
		end
	end
end

-- hooks.water(part, nombre) y hooks.crate(part, tapa) los registra el juego
function Structures.build(parent, hooks)
	local f = Build.folder("Construcciones", parent)
	villa(f, hooks)
	task.wait()
	aldea(f, hooks)
	task.wait()
	ruinas(f)
	task.wait()
	cueva(f, hooks)
	manantialNuboso(f, hooks)
	avion(f, hooks)
	fumarola(f)
	puentes(f)
	return f
end

return Structures
