--!nonstrict
-- Genera el terreno de Roblox (Terrain:WriteVoxels) a partir de la isla de Layout.
local RS = game:GetService("ReplicatedStorage")
local Lighting = game:GetService("Lighting")
local LF = RS:WaitForChild("LF")
local Config = require(LF:WaitForChild("Config"))
local Layout = require(LF:WaitForChild("Layout"))
local Build = require(script.Parent:WaitForChild("Build"))

local WorldGen = {}
local S = Config.S
local Terrain = workspace.Terrain
local RES = 4 -- studs por vóxel
local floor, ceil, min, max = math.floor, math.ceil, math.min, math.max

local MAT = {
	Grass = Enum.Material.Grass, LeafyGrass = Enum.Material.LeafyGrass, Sand = Enum.Material.Sand,
	Mud = Enum.Material.Mud, Rock = Enum.Material.Rock, Ground = Enum.Material.Ground,
	Pavement = Enum.Material.Pavement, Sandstone = Enum.Material.Sandstone, Basalt = Enum.Material.Basalt,
	CrackedLava = Enum.Material.CrackedLava,
}

function WorldGen.setLooks()
	local function mc(m, hex)
		Terrain:SetMaterialColor(m, Color3.fromHex(hex))
	end
	mc(Enum.Material.Grass, "#5f8c3e")
	mc(Enum.Material.LeafyGrass, "#356b48")
	mc(Enum.Material.Sand, "#d8c690")
	mc(Enum.Material.Mud, "#6b6247")
	mc(Enum.Material.Rock, "#7d776d")
	mc(Enum.Material.Ground, "#a88b5e")
	mc(Enum.Material.Pavement, "#a58f71")
	mc(Enum.Material.Sandstone, "#6f5a4b")
	mc(Enum.Material.Basalt, "#5d4d4c")
	mc(Enum.Material.Cobblestone, "#8f8878")
	Terrain.WaterColor = Color3.fromHex("#1f5f6a")
	Terrain.WaterTransparency = 0.55
	Terrain.WaterReflectance = 0.6
	Terrain.WaterWaveSize = 0.12
	Terrain.WaterWaveSpeed = 8
	Terrain.Decoration = true

	local clouds = Terrain:FindFirstChildOfClass("Clouds") or Instance.new("Clouds")
	clouds.Cover = 0.55
	clouds.Density = 0.7
	clouds.Parent = Terrain

	local atm = Lighting:FindFirstChildOfClass("Atmosphere") or Instance.new("Atmosphere")
	atm.Density = 0.28
	atm.Offset = 0.12
	atm.Color = Color3.fromHex("#c7dbe8")
	atm.Decay = Color3.fromHex("#6c8aa0")
	atm.Glare = 0.25
	atm.Haze = 1.2
	atm.Parent = Lighting
	if not Lighting:FindFirstChildOfClass("Sky") then
		local sky = Instance.new("Sky")
		sky.SunAngularSize = 14
		sky.Parent = Lighting
	end
	if not Lighting:FindFirstChildOfClass("BloomEffect") then
		local b = Instance.new("BloomEffect")
		b.Intensity = 0.35
		b.Size = 28
		b.Threshold = 1.6
		b.Parent = Lighting
		local sr = Instance.new("SunRaysEffect")
		sr.Intensity = 0.06
		sr.Parent = Lighting
		local cc = Instance.new("ColorCorrectionEffect")
		cc.Saturation = 0.12
		cc.Contrast = 0.05
		cc.Parent = Lighting
	end
	Lighting.EnvironmentDiffuseScale = 0.6
	Lighting.EnvironmentSpecularScale = 0.4
end

-- material de cada nodo de la rejilla de 4 m
local NODE = nil
local function buildNodeMaterials(progress)
	local G, CELL, HALF = Layout.G, Layout.CELL, Layout.HALF
	NODE = table.create(G * G, MAT.Grass)
	for j = 0, G - 1 do
		for i = 0, G - 1 do
			local x, z = -HALF + i * CELL, -HALF + j * CELL
			local h = Layout.gridH(i, j)
			local hl = Layout.gridH(max(0, i - 1), j)
			local hr = Layout.gridH(min(G - 1, i + 1), j)
			local hu = Layout.gridH(i, max(0, j - 1))
			local hd = Layout.gridH(i, min(G - 1, j + 1))
			local sl = Layout.hyp(hr - hl, hd - hu) / (2 * CELL)
			local _, m = Layout.surface(x, z, h, sl)
			if h < -1 then
				m = "Sand"
			end
			NODE[j * G + i + 1] = MAT[m] or MAT.Grass
		end
		if j % 8 == 0 then
			if progress then
				progress("Pintando el suelo… " .. floor(j / G * 100) .. "%")
			end
			task.wait()
		end
	end
end
local function nodeMat(xm, zm)
	local G, CELL, HALF = Layout.G, Layout.CELL, Layout.HALF
	local i = floor((xm + HALF) / CELL + 0.5)
	local j = floor((zm + HALF) / CELL + 0.5)
	if i < 0 or j < 0 or i >= G or j >= G then
		return MAT.Sand
	end
	return NODE[j * G + i + 1]
end

-- terreno completo de la isla
function WorldGen.buildTerrain(progress)
	local half = Layout.HALF * S -- studs
	local nCols = floor(2 * half / RES) -- columnas por lado
	local CH = 32 -- columnas por trozo
	local total = math.ceil(nCols / CH) ^ 2
	local done = 0
	for cz = 0, nCols - 1, CH do
		for cx = 0, nCols - 1, CH do
			local nx, nz = min(CH, nCols - cx), min(CH, nCols - cz)
			local gy = table.create(nx * nz, 0)
			local wl = table.create(nx * nz, false)
			local mt = table.create(nx * nz, MAT.Grass)
			local lo, hi = 1e9, -1e9
			for k = 0, nz - 1 do
				for i = 0, nx - 1 do
					local xs = -half + (cx + i + 0.5) * RES
					local zs = -half + (cz + k + 0.5) * RES
					local xm, zm = xs / S, zs / S
					local g = Layout.tground(xm, zm) * S
					local idx = k * nx + i + 1
					gy[idx] = g
					mt[idx] = nodeMat(xm, zm)
					local top = g
					if g < 16.5 * S then
						local lvl = Layout.waterInfo(xm, zm)
						if lvl and lvl * S > g then
							wl[idx] = lvl * S
							top = lvl * S
						end
					end
					lo = min(lo, g)
					hi = max(hi, top)
				end
			end
			local y0 = floor(lo / RES) * RES - 2 * RES
			local y1 = ceil(hi / RES) * RES + RES
			local ny = floor((y1 - y0) / RES)
			local mats, occs = table.create(nx), table.create(nx)
			for i = 1, nx do
				local mx, ox = table.create(ny), table.create(ny)
				for y = 1, ny do
					mx[y] = table.create(nz, Enum.Material.Air)
					ox[y] = table.create(nz, 0)
				end
				mats[i], occs[i] = mx, ox
			end
			for k = 1, nz do
				for i = 1, nx do
					local idx = (k - 1) * nx + i
					local g, w, m = gy[idx], wl[idx], mt[idx]
					local mx, ox = mats[i], occs[i]
					for y = 1, ny do
						local vb = y0 + (y - 1) * RES
						if vb >= g + RES and not (w and vb < w) then
							break
						end
						local fill = (g - vb) / RES
						if fill >= 1 then
							mx[y][k] = (g - vb > 3 * RES) and Enum.Material.Rock or m
							ox[y][k] = 1
						elseif fill > 0.05 then
							mx[y][k] = m
							ox[y][k] = fill
						elseif w and vb < w then
							mx[y][k] = Enum.Material.Water
							ox[y][k] = math.clamp((w - vb) / RES, 0.05, 1)
						end
					end
				end
			end
			local x0 = -half + cx * RES
			local z0 = -half + cz * RES
			local region = Region3.new(Vector3.new(x0, y0, z0), Vector3.new(x0 + nx * RES, y0 + ny * RES, z0 + nz * RES))
			Terrain:WriteVoxels(region, RES, mats, occs)
			done += 1
			if progress and done % 4 == 0 then
				progress("Levantando la isla… " .. floor(done / total * 100) .. "%")
			end
			task.wait()
		end
	end
end

-- mar lejano (fuera del terreno), límites invisibles y la cascada
function WorldGen.buildExtras(folder)
	local half = Layout.HALF * S
	local far = 6000
	for i = 0, 3 do
		local a = i * math.pi / 2
		local cf = CFrame.Angles(0, a, 0) * CFrame.new(0, -0.6, -(half + far / 2))
		local p = Instance.new("Part")
		p.Anchored = true
		p.CanCollide = false
		p.Size = Vector3.new(2 * half + 2 * far, 1, far)
		p.CFrame = cf
		p.Color = Color3.fromHex("#17506e")
		p.Material = Enum.Material.Glass
		p.Transparency = 0.15
		p.Name = "MarLejano"
		p.Parent = folder
		local wall = Instance.new("Part")
		wall.Anchored = true
		wall.Transparency = 1
		wall.Size = Vector3.new(2 * half, 400, 4)
		wall.CFrame = CFrame.Angles(0, a, 0) * CFrame.new(0, 150, -(half - 30))
		wall.Name = "Limite"
		wall.Parent = folder
	end
	-- arroyo sobre la meseta y cascada hacia la poza
	local pts = { { 224, -236 }, { 232, -200 }, { 240, -160 } }
	for i = 1, #pts - 1 do
		local a, b = pts[i], pts[i + 1]
		local steps = 12
		for s = 0, steps - 1 do
			local t = (s + 0.5) / steps
			local x, z = a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t
			local y = Layout.tground(x, z)
			local ang = math.atan2(b[1] - a[1], b[2] - a[2])
			Terrain:FillBlock(Build.at(x, y + 0.15, z, ang), Vector3.new(2.8 * S, 0.6 * S, 4 * S), Enum.Material.Water)
		end
	end
	local topY = Layout.tground(240, -162)
	local fh = topY - 15.8
	local fall = Build.box(folder, 6, fh, 0.4, Build.at(240, 15.3 + fh / 2, -153.5), "#bfe6f7", Enum.Material.Glass, {
		Transparency = 0.35, CanCollide = false, Name = "Cascada",
	})
	local pe = Instance.new("ParticleEmitter")
	pe.Rate = 40
	pe.Lifetime = NumberRange.new(1.5, 2.5)
	pe.Speed = NumberRange.new(2, 5)
	pe.SpreadAngle = Vector2.new(40, 40)
	pe.Size = NumberSequence.new(4, 10)
	pe.Transparency = NumberSequence.new(0.6, 1)
	pe.Color = ColorSequence.new(Color3.new(1, 1, 1))
	pe.EmissionDirection = Enum.NormalId.Front
	pe.Parent = fall
end

function WorldGen.build(progress)
	WorldGen.setLooks()
	progress("Calculando alturas…")
	Layout.buildGrid(16)
	buildNodeMaterials(progress)
	if workspace:GetAttribute("LF_TerrainBuilt") then
		progress("Terreno ya guardado en el lugar")
	else
		Terrain:Clear()
		WorldGen.buildTerrain(progress)
		workspace:SetAttribute("LF_TerrainBuilt", true)
	end
end

return WorldGen
