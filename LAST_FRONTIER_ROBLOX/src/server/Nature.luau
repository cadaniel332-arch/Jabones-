--!nonstrict
-- Naturaleza de bloques: árboles, rocas, maguey, arbustos de jocote y milpas.
-- Cada recurso que se puede recoger se entrega a register(prop) para que el juego le ponga su aviso.
local RS = game:GetService("ReplicatedStorage")
local LF = RS:WaitForChild("LF")
local Layout = require(LF:WaitForChild("Layout"))
local Noise = require(LF:WaitForChild("Noise"))
local Build = require(script.Parent:WaitForChild("Build"))

local Nature = {}
local box, at, rel, ball = Build.box, Build.at, Build.rel, Build.ball
local tground, lakeM, slopeAt, nearRiver = Layout.tground, Layout.lakeM, Layout.slopeAt, Layout.nearRiver
local hyp, sstep = Layout.hyp, Layout.sstep
local fbm = Noise.fbm
local M = Enum.Material
local TAU = math.pi * 2
local rnd = Noise.rng(7)

local function shade(hex, v)
	local c = Color3.fromHex(hex)
	return Color3.new(math.min(1, c.R * v), math.min(1, c.G * v), math.min(1, c.B * v))
end

local function blocked(x, z, m)
	for _, f in ipairs(Layout.FLATS) do
		if hyp(x - f.c[1], z - f.c[2]) < f.r * 0.85 + m then
			return true
		end
	end
	if Layout.onTrail(x, z, m) then
		return true
	end
	if Layout.inField(x, z, m) then
		return true
	end
	if hyp(x - Layout.POOL[1], z - Layout.POOL[2]) < 14 + m then
		return true
	end
	return false
end

local TREE = {}
function TREE.broad(m, b, s, v)
	box(m, 0.55 * s, 3.8 * s, 0.55 * s, rel(b, 0, 1.9 * s, 0), shade("#6b4a2e", v), M.Wood, { Name = "Tronco" })
	box(m, 4.6 * s, 2.6 * s, 4.6 * s, rel(b, 0, 5.2 * s, 0, rnd()), shade("#4f8a3a", v), M.LeafyGrass)
	box(m, 3 * s, 2 * s, 3 * s, rel(b, 1.4 * s, 6 * s, 0.6 * s, rnd()), shade("#5a9640", v), M.LeafyGrass)
	box(m, 2.6 * s, 1.8 * s, 2.6 * s, rel(b, -1.2 * s, 6.3 * s, -0.8 * s, rnd()), shade("#467f35", v), M.LeafyGrass)
end
function TREE.pine(m, b, s, v)
	box(m, 0.45 * s, 3.4 * s, 0.45 * s, rel(b, 0, 1.7 * s, 0), shade("#6b4a2e", v), M.Wood, { Name = "Tronco" })
	local tiers = { { 3.6, 1.6, 3.6 }, { 2.7, 1.5, 5.0 }, { 1.8, 1.4, 6.3 }, { 0.9, 1.2, 7.5 } }
	for i, t in ipairs(tiers) do
		box(m, t[1] * s, t[2] * s, t[1] * s, rel(b, 0, t[3] * s, 0, (i % 2) * math.pi / 4), shade(i % 2 == 1 and "#2f5d3a" or "#356b41", v), M.LeafyGrass)
	end
end
function TREE.cloud(m, b, s, v)
	box(m, 0.5 * s, 5 * s, 0.5 * s, rel(b, 0, 2.5 * s, 0), shade("#56483a", v), M.Wood, { Name = "Tronco" })
	box(m, 0.56 * s, 1.2 * s, 0.56 * s, rel(b, 0, 2.2 * s, 0), shade("#6f9a5a", v), M.Grass)
	box(m, 4.2 * s, 2.6 * s, 4.2 * s, rel(b, 0, 6.2 * s, 0, rnd()), shade("#2f6b52", v), M.LeafyGrass)
	box(m, 2.6 * s, 1.8 * s, 2.6 * s, rel(b, 0.9 * s, 7.7 * s, 0, rnd()), shade("#3a7a5e", v), M.LeafyGrass)
end
function TREE.palm(m, b, s, v)
	local x, y = 0, 0
	for i = 0, 3 do
		local tilt = 0.06 + i * 0.05
		local seg = box(m, 0.36 * s, 2.1 * s, 0.36 * s, rel(b, x * s, (y + 1.0) * s, 0, 0, 0, -tilt), shade("#8a6a48", v), M.Wood)
		if i == 0 then
			seg.Name = "Tronco"
		end
		x += math.sin(tilt) * 2.05
		y += math.cos(tilt) * 2.05
	end
	for k = 0, 6 do
		local a = k / 7 * TAU
		local lb = rel(b, x * s, y * s, 0, a) * CFrame.new(1.5 * s * Build.S, 0, 0) * CFrame.Angles(0, 0, -0.35)
		box(m, 3.3 * s, 0.1 * s, 0.7 * s, lb, shade("#4f9a3c", v), M.LeafyGrass)
	end
end

function Nature.build(parent, register)
	local f = Build.folder("Naturaleza", parent)
	local trees = Build.folder("Arboles", f)
	local n = 0
	-- árboles
	local step = 9.5
	for gz = -500, 500, step do
		for gx = -500, 500, step do
			local x, z = gx + (rnd() - 0.5) * 8, gz + (rnd() - 0.5) * 8
			local h = tground(x, z)
			local skip = h < 1.8 or h > 128 or lakeM(x, z) < 1.12 or nearRiver(x, z, 4)
			if not skip and h > 72 and hyp(x - Layout.VOLC[1], z - Layout.VOLC[2]) < 200 and rnd() < sstep(72, 96, h) then
				skip = true
			end
			if not skip and (slopeAt(x, z) > 0.85 or blocked(x, z, 4)) then
				skip = true
			end
			if not skip then
				local fv = fbm(x * 0.011 + 50, z * 0.011 - 20, 3)
				local dC = hyp(x - Layout.CLOUD[1], z - Layout.CLOUD[2])
				local dens = 0.18 + fv * 1.6
				if dC < 130 then
					dens += 0.7 * (1 - dC / 130)
				end
				if h > 90 then
					dens *= 0.45
				end
				local coast = h < 5
				if coast then
					dens = 0.22
				end
				if rnd() <= dens then
					local kind = coast and "palm" or (dC < 120 and "cloud") or (h > 55 and "pine") or (rnd() < 0.25 and "pine" or "broad")
					local s = 0.75 + rnd() * 0.55
					local m = Build.model("Arbol", trees)
					local b = at(x, h - 0.2, z, rnd() * TAU)
					TREE[kind](m, b, s, 0.82 + rnd() * 0.3)
					register({ kind = "tree", model = m, anchor = m:FindFirstChild("Tronco"), left = 4, max = 4 })
					n += 1
					if n % 60 == 0 then
						task.wait()
					end
				end
			end
		end
	end
	-- rocas
	local rocks = Build.folder("Rocas", f)
	local function rock(x, z, big, s)
		local y = tground(x, z)
		local m = Build.model(big and "Roca grande" or "Roca", rocks)
		local c = shade("#8a857b", 0.8 + rnd() * 0.35)
		local p = box(m, 1.5 * s, 1.0 * s, 1.3 * s, at(x, y + 0.25 * s, z, rnd() * TAU, (rnd() - 0.5) * 0.4, (rnd() - 0.5) * 0.4), c, M.Rock, { Name = "Piedra" })
		box(m, 1.0 * s, 0.8 * s, 0.9 * s, at(x + 0.4 * s, y + 0.55 * s, z - 0.2 * s, rnd() * TAU, rnd() * 0.5), shade("#8a857b", 0.75 + rnd() * 0.3), M.Slate)
		if not big then
			register({ kind = "rock", model = m, anchor = p, left = 3, max = 3 })
		end
	end
	for gz = -500, 500, 20 do
		for gx = -500, 500, 20 do
			local x, z = gx + (rnd() - 0.5) * 18, gz + (rnd() - 0.5) * 18
			local h = tground(x, z)
			if not (h < 0.6 or lakeM(x, z) < 1.06 or nearRiver(x, z, 2) or blocked(x, z, 2)) then
				local sl = slopeAt(x, z)
				local ch = 0.1 + (sl > 0.5 and 0.22 or 0) + (h > 70 and 0.15 or 0)
				if rnd() <= ch then
					local big = rnd() < 0.35
					rock(x, z, big, big and (1.6 + rnd() * 1.6) or (0.55 + rnd() * 0.35))
				end
			end
		end
		task.wait()
	end
	local SP = Layout.SPAWN
	for _, o in ipairs({ { 8, 4 }, { -6, 10 }, { 12, -6 } }) do
		rock(SP[1] + o[1], SP[2] + o[2], false, 0.7)
	end
	-- maguey y arbustos de jocote
	local plants = Build.folder("Plantas", f)
	local mags, bushes = {}, {}
	for gz = -500, 500, 16 do
		for gx = -500, 500, 16 do
			local x, z = gx + (rnd() - 0.5) * 14, gz + (rnd() - 0.5) * 14
			local h = tground(x, z)
			if not (h < 3 or h > 75 or lakeM(x, z) < 1.1 or nearRiver(x, z, 3) or slopeAt(x, z) > 0.6 or blocked(x, z, 2)) then
				local fv = fbm(x * 0.011 + 50, z * 0.011 - 20, 3)
				local dv = hyp(x - Layout.VILLAGE[1], z - Layout.VILLAGE[2])
				if fv < 0.02 and rnd() < (dv < 130 and 0.32 or 0.11) then
					table.insert(mags, { x, z })
				elseif fv > -0.06 and h < 60 and rnd() < 0.075 then
					table.insert(bushes, { x, z })
				end
			end
		end
	end
	for _, o in ipairs({ { -12, -4 }, { 6, 14 }, { -16, 8 } }) do
		table.insert(mags, { SP[1] + o[1], SP[2] + o[2] })
	end
	for _, o in ipairs({ { 14, 8 }, { -12, 14 } }) do
		table.insert(bushes, { SP[1] + o[1], SP[2] + o[2] })
	end
	for _, p in ipairs(mags) do
		local x, z = p[1], p[2]
		local y = tground(x, z) - 0.1
		local s = 0.9 + rnd() * 0.5
		local m = Build.model("Maguey", plants)
		local core = box(m, 0.4 * s, 0.5 * s, 0.4 * s, at(x, y + 0.25 * s, z), "#5f8c7e", M.SmoothPlastic, { Name = "Centro" })
		for k = 0, 10 do
			local a = k / 11 * TAU + rnd() * 0.2
			local tilt = 0.45 + (k % 3) * 0.22
			local lb = at(x, y, z, a) * CFrame.Angles(0, 0, -tilt) * CFrame.new(0, 0.8 * s * Build.S, 0)
			box(m, 0.16 * s, 1.6 * s, 0.32 * s, lb, (k % 2 == 1) and "#6f9c8c" or "#5f8c7e", M.SmoothPlastic, { CanCollide = false })
		end
		register({ kind = "maguey", model = m, anchor = core, left = 3, max = 3 })
	end
	for _, p in ipairs(bushes) do
		local x, z = p[1], p[2]
		local y = tground(x, z) - 0.1
		local s = 0.9 + rnd() * 0.3
		local m = Build.model("ArbustoJocote", plants)
		local main = box(m, 2.2 * s, 1.5 * s, 2.2 * s, at(x, y + 0.7 * s, z, rnd() * TAU), "#3f7a33", M.LeafyGrass, { Name = "Arbusto" })
		box(m, 1.2 * s, 1.1 * s, 1.2 * s, at(x + 0.55 * s, y + 1.1 * s, z + 0.3 * s, rnd()), "#4b8a3a", M.LeafyGrass)
		local fruits = {}
		for k = 0, 3 do
			local a = k / 4 * TAU + rnd()
			local fx, fz = x + math.cos(a) * 1.15 * s, z + math.sin(a) * 1.15 * s
			table.insert(fruits, ball(m, 0.16, at(fx, y + (0.55 + rnd() * 0.6) * s, fz), rnd() < 0.5 and "#e8a21f" or "#d9502a", M.SmoothPlastic, { CanCollide = false, Name = "Jocote" }))
		end
		register({ kind = "bush", model = m, anchor = main, left = 4, max = 4, fruits = fruits })
	end
	-- milpas
	local maize = Build.folder("Milpas", f)
	for _, fl in ipairs(Layout.FIELDS) do
		local m = Build.model("Milpa", maize)
		for a = 0, 6 do
			for bb = 0, 5 do
				local x = fl.x - fl.w / 2 + 1.5 + a * (fl.w - 3) / 6 + (rnd() - 0.5) * 0.6
				local z = fl.z - fl.d / 2 + 1.5 + bb * (fl.d - 3) / 5 + (rnd() - 0.5) * 0.6
				local y = tground(x, z) - 0.05
				local s = 0.85 + rnd() * 0.35
				local b = at(x, y, z, rnd() * TAU)
				box(m, 0.08 * s, 2.2 * s, 0.08 * s, rel(b, 0, 1.1 * s, 0), "#8aa04a", M.Grass, { CanCollide = false })
				box(m, 0.9 * s, 0.04, 0.14 * s, rel(b, 0.4 * s, 0.8 * s, 0, 0, 0, -0.35), "#7f9c44", M.Grass, { CanCollide = false })
				box(m, 0.9 * s, 0.04, 0.14 * s, rel(b, -0.4 * s, 1.3 * s, 0, 0.4, 0, 0.35), "#7f9c44", M.Grass, { CanCollide = false })
				box(m, 0.14 * s, 0.35 * s, 0.14 * s, rel(b, 0.1 * s, 1.35 * s, 0, 0, 0, -0.3), "#e8cf5a", M.SmoothPlastic, { CanCollide = false, Name = "Elote" })
			end
		end
		local anchor = box(m, 1, 1, 1, at(fl.x, tground(fl.x, fl.z) + 1, fl.z), "#ffffff", M.SmoothPlastic, { Transparency = 1, CanCollide = false, Name = "Centro" })
		register({ kind = "field", model = m, anchor = anchor, left = 6, max = 6, range = math.max(fl.w, fl.d) / 2 + 1 })
		task.wait()
	end
	return f, n
end

return Nature
