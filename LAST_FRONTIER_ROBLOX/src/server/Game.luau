--!nonstrict
-- Reglas del juego en el servidor: supervivencia, inventario, recolección, fabricación,
-- agua, fogatas, refugios, día y noche, lluvia, descubrimientos y guardado.
local Players = game:GetService("Players")
local RS = game:GetService("ReplicatedStorage")
local Lighting = game:GetService("Lighting")
local RunService = game:GetService("RunService")
local DataStoreService = game:GetService("DataStoreService")
local LF = RS:WaitForChild("LF")
local Config = require(LF:WaitForChild("Config"))
local Layout = require(LF:WaitForChild("Layout"))
local Items = require(LF:WaitForChild("Items"))
local Build = require(script.Parent:WaitForChild("Build"))

local Game = {}
local S = Config.S
local ITEMS = Items.ITEMS
local DATA = {} -- [Player] = estado
local PROPS = {}
local PLACED = {} -- [Player] = {modelos}
local remotes = {}
local placedFolder = nil
local store = nil
local storeWarned = false
local rain = 0
local rainNext = 150
local rainTarget = 0

local GATHER = { tree = "madera", rock = "piedra", maguey = "fibra", bush = "jocote" }
local LABEL = { tree = "Talar árbol", rock = "Picar piedra", maguey = "Cortar maguey", bush = "Recoger jocotes", field = "Cosechar elote" }
local OBJECT = { tree = "Árbol", rock = "Roca", maguey = "Maguey", bush = "Arbusto de jocote", field = "Milpa" }
local HOLD = { tree = 0.6, rock = 0.6, maguey = 0.4, bush = 0.2, field = 0.4 }
local RESPAWN = { tree = 240, rock = 160, maguey = 160, bush = 160, field = 150 }

-- utilidades ---------------------------------------------------------------
local function toast(player, msg, kind)
	remotes.Toast:FireClient(player, msg, kind or "")
end
local function cnt(st, id)
	return st.inv[id] or 0
end
local function has(st, id)
	return cnt(st, id) > 0
end
local function give(player, st, id, n, quiet)
	st.inv[id] = cnt(st, id) + n
	st.got[id] = (st.got[id] or 0) + n
	if not quiet then
		toast(player, "+" .. n .. " " .. ITEMS[id].n, "good")
	end
end
local function take(st, id, n)
	st.inv[id] = cnt(st, id) - n
	if st.inv[id] <= 0 then
		st.inv[id] = nil
	end
end
local function isNight()
	local t = Lighting.ClockTime
	return t < 5.5 or t >= 19
end
local function humanoidOf(player)
	local ch = player.Character
	return ch and ch:FindFirstChildOfClass("Humanoid"), ch and ch:FindFirstChild("HumanoidRootPart")
end
local function posM(player)
	local _, hrp = humanoidOf(player)
	if not hrp then
		return nil
	end
	local p = hrp.Position
	return p.X / S, p.Y / S, p.Z / S, hrp
end
local function heal(player, n)
	local hum = humanoidOf(player)
	if hum and hum.Health > 0 then
		hum.Health = math.clamp(hum.Health + n, 0, hum.MaxHealth)
	end
end

-- guardado -------------------------------------------------------------------
local function saveKey(player)
	return "p_" .. player.UserId
end
local function load(player)
	local st = Items.fresh()
	if store then
		local ok, res = pcall(function()
			return store:GetAsync(saveKey(player))
		end)
		if ok and type(res) == "table" and res.v == 1 then
			for k, v in pairs(res) do
				st[k] = v
			end
		elseif not ok and not storeWarned then
			storeWarned = true
			warn("[LastFrontier] No se pudo leer el guardado (en Studio activa 'Enable Studio Access to API Services'): " .. tostring(res))
		end
	end
	return st
end
local function save(player)
	local st = DATA[player]
	if not st or not store then
		return
	end
	local copy = table.clone(st)
	copy.cold, copy.run = nil, nil
	local ok, err = pcall(function()
		store:SetAsync(saveKey(player), copy)
	end)
	if not ok and not storeWarned then
		storeWarned = true
		warn("[LastFrontier] No se pudo guardar: " .. tostring(err))
	end
end
Game.save = save

-- recursos -------------------------------------------------------------------
local function setVisible(model, on)
	for _, d in ipairs(model:GetDescendants()) do
		if d:IsA("BasePart") and d.Name ~= "Centro" then
			if d:GetAttribute("T0") == nil then
				d:SetAttribute("T0", d.Transparency)
				d:SetAttribute("C0", d.CanCollide)
			end
			d.Transparency = on and d:GetAttribute("T0") or 1
			d.CanCollide = on and d:GetAttribute("C0") or false
		end
	end
end
local function promptText(prop)
	if prop.kind == "bush" or prop.kind == "field" then
		return LABEL[prop.kind] .. " (" .. prop.left .. ")"
	end
	return LABEL[prop.kind]
end
local function showFruit(prop)
	if prop.fruits then
		for k, f in ipairs(prop.fruits) do
			f.Transparency = (k <= prop.left) and 0 or 1
		end
	end
	if prop.kind == "field" then
		for _, d in ipairs(prop.model:GetDescendants()) do
			if d.Name == "Elote" then
				d.Transparency = prop.left > 0 and 0 or 1
			end
		end
	end
end

function Game.harvest(player, prop)
	local st = DATA[player]
	if not st or prop.left <= 0 then
		return
	end
	local hum = humanoidOf(player)
	if not hum or hum.Health <= 0 then
		return
	end
	if prop.kind == "field" then
		give(player, st, "elote", 1)
	else
		local n = 1
		local tool = (prop.kind == "rock") and "pico" or "hacha"
		if prop.kind ~= "bush" and has(st, tool) then
			n = 2
		end
		give(player, st, GATHER[prop.kind], n)
	end
	remotes.Sfx:FireClient(player, prop.kind)
	prop.left -= 1
	prop.prompt.ActionText = promptText(prop)
	showFruit(prop)
	if prop.left <= 0 then
		prop.respawn = os.clock() + RESPAWN[prop.kind]
		prop.prompt.Enabled = false
		if prop.kind ~= "bush" and prop.kind ~= "field" then
			setVisible(prop.model, false)
		end
	end
end

function Game.register(prop)
	local anchor = prop.anchor or prop.model.PrimaryPart or prop.model:FindFirstChildWhichIsA("BasePart")
	local pp = Build.prompt(anchor, "", OBJECT[prop.kind], HOLD[prop.kind], prop.range or 4.5)
	prop.prompt = pp
	pp.ActionText = promptText(prop)
	pp.Triggered:Connect(function(player)
		Game.harvest(player, prop)
	end)
	table.insert(PROPS, prop)
end

-- agua -----------------------------------------------------------------------
local function drink(player)
	local st = DATA[player]
	if not st then
		return
	end
	if st.water < 95 then
		st.water = math.min(100, st.water + 25)
		st.q.drank = true
		toast(player, "Bebiste agua dulce")
		remotes.Sfx:FireClient(player, "drink")
	elseif has(st, "jicara") and cnt(st, "agua") < 4 then
		give(player, st, "agua", 1, true)
		toast(player, "Llenaste la jícara: +1 agua dulce", "good")
		remotes.Sfx:FireClient(player, "drink")
	else
		toast(player, "No tienes sed")
	end
end

function Game.waterSource(part, name)
	local pp = Build.prompt(part, "Beber agua dulce", name, 0, 4)
	pp.Triggered:Connect(drink)
end

local function nearWater(player)
	local x, y, z = posM(player)
	if not x then
		return nil
	end
	local best = nil
	for _, r in ipairs({ 0, 1.5, 3, 4.5 }) do
		for k = 0, 7 do
			local a = k / 8 * math.pi * 2
			local lvl, fresh = Layout.waterInfo(x + math.cos(a) * r, z + math.sin(a) * r)
			if lvl and math.abs(y - 1.2 - lvl) < 3.5 then
				if fresh then
					return "fresh"
				end
				best = "sea"
			end
		end
	end
	return best
end

-- caja del avión -----------------------------------------------------------------
function Game.crate(part, lid)
	local pp = Build.prompt(part, "Abrir caja de suministros", "Caja", 0.3, 4)
	local opened = false
	pp.Triggered:Connect(function(player)
		local st = DATA[player]
		if not st then
			return
		end
		if st.crate then
			toast(player, "Ya tomaste lo que había en la caja")
			return
		end
		st.crate = true
		give(player, st, "agua", 2, true)
		give(player, st, "jocote", 3, true)
		give(player, st, "antorcha", 1, true)
		toast(player, "Caja: 2 agua dulce, 3 jocotes y 1 antorcha", "good")
		remotes.Sfx:FireClient(player, "craft")
		if not opened then
			opened = true
			lid.CFrame = lid.CFrame * CFrame.new(0.9 * S, 0.3 * S, 0) * CFrame.Angles(0, 0, 0.9)
		end
	end)
end

-- antorcha ---------------------------------------------------------------------
local function torchOn(player, on)
	local ch = player.Character
	if not ch then
		return
	end
	local old = ch:FindFirstChild("LFAntorcha")
	if on and not old then
		local arm = ch:FindFirstChild("Right Arm") or ch:FindFirstChild("RightHand")
		if not arm then
			return
		end
		local p = Instance.new("Part")
		p.Name = "LFAntorcha"
		p.Size = Vector3.new(0.3, 1.6, 0.3)
		p.Color = Color3.fromHex("#6b4a2e")
		p.Material = Enum.Material.Wood
		p.CanCollide, p.Massless, p.CanQuery, p.CanTouch = false, true, false, false
		p.CFrame = arm.CFrame * CFrame.new(0, -1.1, -0.5) * CFrame.Angles(math.rad(60), 0, 0)
		local w = Instance.new("WeldConstraint")
		w.Part0, w.Part1 = arm, p
		w.Parent = p
		local fire = Instance.new("Fire")
		fire.Size = 2
		fire.Heat = 4
		fire.Parent = p
		local l = Instance.new("PointLight")
		l.Color = Color3.fromHex("#ffa53a")
		l.Range = 26
		l.Brightness = 2.2
		l.Shadows = true
		l.Parent = p
		p.Parent = ch
	elseif not on and old then
		old:Destroy()
	end
end

-- fogata y refugio -----------------------------------------------------------------
local function buildPlaced(player, pl)
	local y = Layout.tground(pl.x, pl.z)
	if pl.y then
		y = pl.y
	end
	local m = Build.model(pl.k == "fogata" and "Fogata" or "Refugio", placedFolder)
	m:SetAttribute("Owner", player.UserId)
	m:SetAttribute("Kind", pl.k)
	local b = Build.at(pl.x, y, pl.z, -(pl.a or 0))
	local M = Enum.Material
	if pl.k == "fogata" then
		for i = 0, 7 do
			local a = i / 8 * math.pi * 2
			Build.box(m, 0.45, 0.32, 0.45, Build.rel(b, math.cos(a) * 0.8, 0.12, math.sin(a) * 0.8, a), "#8d8a82", M.Rock)
		end
		for i = 0, 2 do
			Build.box(m, 1.2, 0.18, 0.18, Build.rel(b, 0, 0.2, 0, i * 1.05), "#4a3424", M.Wood)
		end
		local core = Build.box(m, 0.6, 0.5, 0.6, Build.rel(b, 0, 0.4, 0), "#ff8a2a", M.Neon, { Transparency = 0.6, CanCollide = false, Name = "Centro" })
		local fire = Instance.new("Fire")
		fire.Size = 5
		fire.Heat = 9
		fire.Parent = core
		local l = Instance.new("PointLight")
		l.Color = Color3.fromHex("#ff9a3c")
		l.Range = 34
		l.Brightness = 2.5
		l.Shadows = true
		l.Parent = core
		local pp = Build.prompt(core, "Asar elote", "Fogata", 0.4, 3.5)
		pp.Triggered:Connect(function(p2)
			local st = DATA[p2]
			if not st then
				return
			end
			if has(st, "elote") then
				take(st, "elote", 1)
				give(p2, st, "asado", 1)
				remotes.Sfx:FireClient(p2, "craft")
			else
				toast(p2, "Cerca del fuego no pasas frío. Trae elotes para asarlos.")
			end
		end)
	else
		Build.box(m, 3.8, 0.3, 3.4, Build.rel(b, 0, 0.15, 0), "#6d5a3a", M.WoodPlanks)
		Build.gable(m, 4.2, 1.9, 3.8, Build.rel(b, 0, 0.3, 0), "#b49a5c", M.Grass)
		Build.box(m, 3.9, 1.6, 0.12, Build.rel(b, 0, 1.0, -1.75), "#9c8450", M.WoodPlanks)
		local bed = Build.box(m, 1.2, 0.25, 2.2, Build.rel(b, 0.8, 0.42, 0), "#c9b27a", M.Fabric, { Name = "Cama" })
		local pp = Build.prompt(bed, "Dormir", "Refugio", 0.8, 3.5)
		pp.Triggered:Connect(function(p2)
			local st = DATA[p2]
			if not st then
				return
			end
			st.spawn = { pl.x, pl.z }
			if isNight() then
				local was = Lighting.ClockTime
				Lighting.ClockTime = 6
				if was >= 19 then
					workspace:SetAttribute("Day", (workspace:GetAttribute("Day") or 1) + 1)
				end
				st.food = math.max(5, st.food - 15)
				st.water = math.max(5, st.water - 20)
				heal(p2, 25)
				st.q.slept = true
				for _, other in ipairs(Players:GetPlayers()) do
					toast(other, p2.DisplayName .. " durmió hasta el amanecer. Día " .. workspace:GetAttribute("Day"), "good")
				end
			else
				heal(p2, 8)
				toast(p2, "Descansaste. Partida guardada y punto de reaparición fijado.", "good")
			end
			st.en = 100
			save(p2)
		end)
	end
	PLACED[player] = PLACED[player] or {}
	table.insert(PLACED[player], m)
	return m
end

local function place(player, st, id)
	local _, hrp = humanoidOf(player)
	if not hrp then
		return false
	end
	local look = hrp.CFrame.LookVector
	local flat = Vector3.new(look.X, 0, look.Z)
	if flat.Magnitude < 0.01 then
		flat = Vector3.new(0, 0, -1)
	end
	flat = flat.Unit
	local dist = (id == "refugio" and 4 or 2.6) * S
	local p = hrp.Position + flat * dist
	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Exclude
	local ex = { placedFolder }
	for _, pl in ipairs(Players:GetPlayers()) do
		if pl.Character then
			table.insert(ex, pl.Character)
		end
	end
	params.FilterDescendantsInstances = ex
	params.IgnoreWater = false
	local res = workspace:Raycast(p + Vector3.new(0, 12, 0), Vector3.new(0, -40, 0), params)
	local bad = not res or res.Instance ~= workspace.Terrain or res.Material == Enum.Material.Water or res.Normal.Y < 0.87
	local xm, zm = p.X / S, p.Z / S
	if not bad then
		local lvl = Layout.waterInfo(xm, zm)
		if lvl and lvl > res.Position.Y / S - 0.3 then
			bad = true
		end
	end
	if bad then
		toast(player, "No se puede colocar aquí: busca suelo plano y seco", "warn")
		return false
	end
	local a = math.atan2(flat.X, -flat.Z)
	local pl = { k = id, x = xm, z = zm, y = res.Position.Y / S, a = a }
	take(st, id, 1)
	table.insert(st.placed, pl)
	buildPlaced(player, pl)
	toast(player, "Colocaste: " .. ITEMS[id].n, "good")
	remotes.Sfx:FireClient(player, "craft")
	return true
end

-- usar y fabricar -------------------------------------------------------------------
local function useItem(player, id)
	local st = DATA[player]
	local it = ITEMS[id]
	if not st or not it or not has(st, id) then
		return
	end
	if it.eat then
		st.food = math.min(100, st.food + (it.eat.f or 0))
		st.water = math.min(100, st.water + (it.eat.w or 0))
		heal(player, it.eat.hp or 0)
		take(st, id, 1)
		toast(player, "Comiste: " .. it.n)
		remotes.Sfx:FireClient(player, "eat")
	elseif it.drink then
		st.water = math.min(100, st.water + it.drink)
		take(st, id, 1)
		st.q.drank = true
		toast(player, "Bebiste agua dulce")
		remotes.Sfx:FireClient(player, "drink")
	elseif id == "antorcha" then
		if st.torch > 0 then
			return
		end
		take(st, id, 1)
		st.torch = 180
		torchOn(player, true)
		toast(player, "Antorcha encendida (3 min)")
	elseif id == "fogata" or id == "refugio" then
		place(player, st, id)
	end
end

local function craft(player, id)
	local st = DATA[player]
	if not st then
		return
	end
	for _, r in ipairs(Items.RECIPES) do
		if r.id == id then
			if not Items.canCraft(st, r) then
				return
			end
			for k, v in pairs(r.req) do
				take(st, k, v)
			end
			give(player, st, id, 1, true)
			toast(player, "Fabricaste: " .. ITEMS[id].n, "good")
			remotes.Sfx:FireClient(player, "craft")
			return
		end
	end
end

-- personajes ---------------------------------------------------------------------
local function spawnPoint(st)
	local x, z = Layout.SPAWN[1], Layout.SPAWN[2]
	if st.spawn then
		x, z = st.spawn[1] + 1.5, st.spawn[2] + 1.5
	end
	return CFrame.new(x * S, Layout.tground(x, z) * S + 5, z * S)
end

local function onCharacter(player, ch)
	local st = DATA[player]
	local hum = ch:WaitForChild("Humanoid")
	local hrp = ch:WaitForChild("HumanoidRootPart")
	hum.WalkSpeed = Config.WALK
	hum.MaxSlopeAngle = 70
	task.defer(function()
		ch:PivotTo(spawnPoint(st))
	end)
	st.food = math.max(st.food, 40)
	st.water = math.max(st.water, 40)
	st.en = 100
	if st.torch > 0 then
		task.delay(1, torchOn, player, true)
	end
	local fall = 0
	hum.StateChanged:Connect(function(_, new)
		if new == Enum.HumanoidStateType.Landed then
			local v = -fall / S
			if v > 14 then
				hum:TakeDamage((v - 14) * 5)
				toast(player, "¡Caída fuerte!", "warn")
			end
			fall = 0
		end
	end)
	local conn
	conn = RunService.Heartbeat:Connect(function()
		if not hrp.Parent then
			conn:Disconnect()
			return
		end
		if hum:GetState() == Enum.HumanoidStateType.Freefall then
			fall = math.min(fall, hrp.AssemblyLinearVelocity.Y)
		end
	end)
	hum.Died:Connect(function()
		local why = "Despertarás en tu último refugio, débil pero con todo tu equipo."
		if st.food <= 0 then
			why = "El hambre te venció. Despertarás en tu último refugio."
		elseif st.water <= 0 then
			why = "La sed te venció. Despertarás en tu último refugio."
		elseif st.cold then
			why = "El frío de la noche te venció. Usa fogatas, antorchas o un refugio."
		end
		toast(player, "Te desmayaste. " .. why, "warn")
		st.torch = 0
		task.delay(5, function()
			if player.Parent then
				player:LoadCharacter()
			end
		end)
	end)
end

local function snapshot(player, st)
	local hum = humanoidOf(player)
	local placed = {}
	for _, p in ipairs(st.placed) do
		table.insert(placed, { k = p.k })
	end
	return {
		hp = hum and hum.Health or 0, food = st.food, water = st.water, en = st.en, inv = st.inv, got = st.got,
		disc = st.disc, q = st.q, crate = st.crate, placed = placed, torch = st.torch, cold = st.cold, won = st.won,
		run = st.run, spawn = st.spawn ~= nil,
	}
end

-- bucle principal -------------------------------------------------------------------
local function tick(dt)
	-- reloj
	local before = Lighting.ClockTime
	local t = before + dt * 24 / Config.DAY_SECONDS
	if t >= 24 then
		t -= 24
	end
	Lighting.ClockTime = t
	if before < 6 and t >= 6 then
		workspace:SetAttribute("Day", (workspace:GetAttribute("Day") or 1) + 1)
		for _, p in ipairs(Players:GetPlayers()) do
			toast(p, "Amanece el día " .. workspace:GetAttribute("Day"), "good")
		end
	end
	-- lluvia
	rainNext -= dt
	if rainNext <= 0 then
		if rainTarget > 0 then
			rainTarget = 0
			rainNext = 150 + math.random() * 200
			for _, p in ipairs(Players:GetPlayers()) do
				toast(p, "Deja de llover")
			end
		elseif math.random() < 0.45 then
			rainTarget = 1
			rainNext = 60 + math.random() * 90
			for _, p in ipairs(Players:GetPlayers()) do
				toast(p, "Empieza a llover. Busca refugio.", "warn")
			end
		else
			rainNext = 80 + math.random() * 120
		end
	end
	rain += (rainTarget - rain) * math.min(1, dt * 0.3)
	workspace:SetAttribute("Rain", rain)
	local clouds = workspace.Terrain:FindFirstChildOfClass("Clouds")
	if clouds then
		clouds.Cover = 0.55 + rain * 0.35
		clouds.Color = Color3.new(1, 1, 1):Lerp(Color3.fromHex("#7c8590"), rain)
	end
	-- jugadores
	local night = isNight()
	for player, st in pairs(DATA) do
		local hum, hrp = humanoidOf(player)
		if hum and hrp and hum.Health > 0 then
			local moving = hum.MoveDirection.Magnitude > 0.1
			local swim = hum:GetState() == Enum.HumanoidStateType.Swimming
			local running = st.run and moving and not swim
			local mult = running and 1.6 or 1
			st.food = math.max(0, st.food - dt * 100 / 900 * mult)
			st.water = math.max(0, st.water - dt * 100 / 600 * mult)
			if running then
				st.en = math.max(0, st.en - 15 * dt)
			elseif swim and moving then
				st.en = math.max(0, st.en - 4 * dt)
			else
				st.en = math.min(100, st.en + (moving and 8 or 14) * dt)
			end
			hum.WalkSpeed = (st.run and st.en > 3) and Config.RUN or Config.WALK
			if st.torch > 0 then
				st.torch -= dt
				if st.torch <= 0 then
					st.torch = 0
					torchOn(player, false)
					toast(player, "Tu antorcha se apagó")
				end
			end
			local warm = st.torch > 0 and rain < 0.6
			if not warm then
				for _, m in ipairs(placedFolder:GetChildren()) do
					local piv = m:GetPivot().Position
					local d = (piv - hrp.Position).Magnitude / S
					local k = m:GetAttribute("Kind")
					if (k == "fogata" and d < 12) or (k == "refugio" and d < 4) then
						warm = true
						break
					end
				end
			end
			st.cold = night and not warm
			local dmg = 0
			if st.food <= 0 or st.water <= 0 then
				dmg += 0.6 * dt
			end
			if st.cold then
				dmg += (0.14 + rain * 0.1) * dt
			end
			if swim and st.en <= 0 then
				dmg += 4 * dt
			end
			if dmg > 0 then
				hum:TakeDamage(dmg)
			elseif st.food > 40 and st.water > 40 and not st.cold then
				heal(player, 0.22 * dt)
			end
		end
	end
end

local function slowTick()
	local now = os.clock()
	for _, prop in ipairs(PROPS) do
		if prop.left <= 0 and prop.respawn and now > prop.respawn then
			prop.left = prop.max
			prop.respawn = nil
			prop.prompt.Enabled = true
			prop.prompt.ActionText = promptText(prop)
			setVisible(prop.model, true)
			showFruit(prop)
		end
	end
	for player, st in pairs(DATA) do
		local x, _, z = posM(player)
		if x then
			for _, p in ipairs(Items.POIS) do
				if not st.disc[p[1]] and Layout.hyp(x - p[4], z - p[5]) < p[6] then
					st.disc[p[1]] = 1
					toast(player, "Descubriste: " .. p[2], "disc")
					remotes.Sfx:FireClient(player, "disc")
					task.spawn(save, player)
				end
			end
		end
		if not st.won then
			local all = true
			for _, q in ipairs(Items.QUESTS) do
				if not q.ok(st) then
					all = false
					break
				end
			end
			if all then
				st.won = true
				toast(player, "¡Sobreviviste y exploraste toda Tierra Verde!", "disc")
			end
		end
	end
end

-- arranque ---------------------------------------------------------------------
function Game.createRemotes()
	local folder = RS:FindFirstChild("LFRemotes") or Instance.new("Folder")
	folder.Name = "LFRemotes"
	folder.Parent = RS
	for _, n in ipairs({ "State", "Toast", "Sfx", "Craft", "Use", "Drink", "Sprint" }) do
		local r = folder:FindFirstChild(n) or Instance.new("RemoteEvent")
		r.Name = n
		r.Parent = folder
		remotes[n] = r
	end
	placedFolder = Build.folder("Colocados", workspace)
	pcall(function()
		store = DataStoreService:GetDataStore(Config.SAVE_KEY)
	end)
end

local function addPlayer(player)
	local st = load(player)
	DATA[player] = st
	for _, pl in ipairs(st.placed) do
		buildPlaced(player, pl)
	end
	player.CharacterAdded:Connect(function(ch)
		onCharacter(player, ch)
	end)
	player:LoadCharacter()
end

function Game.start()
	workspace:SetAttribute("Day", workspace:GetAttribute("Day") or 1)
	remotes.Craft.OnServerEvent:Connect(function(p, id)
		if type(id) == "string" then
			craft(p, id)
		end
	end)
	remotes.Use.OnServerEvent:Connect(function(p, id)
		if type(id) == "string" then
			useItem(p, id)
		end
	end)
	remotes.Sprint.OnServerEvent:Connect(function(p, on)
		local st = DATA[p]
		if st then
			st.run = on == true
		end
	end)
	remotes.Drink.OnServerEvent:Connect(function(p)
		local w = nearWater(p)
		if w == "fresh" then
			drink(p)
		elseif w == "sea" then
			toast(p, "El agua del mar es salada. Busca el lago, un río o el pozo.", "warn")
		end
	end)
	Players.PlayerAdded:Connect(addPlayer)
	for _, p in ipairs(Players:GetPlayers()) do
		task.spawn(addPlayer, p)
	end
	Players.PlayerRemoving:Connect(function(p)
		save(p)
		for _, m in ipairs(PLACED[p] or {}) do
			m:Destroy()
		end
		PLACED[p] = nil
		DATA[p] = nil
	end)
	game:BindToClose(function()
		for p in pairs(DATA) do
			save(p)
		end
	end)
	local acc, acc2, acc3 = 0, 0, 0
	RunService.Heartbeat:Connect(function(dt)
		acc += dt
		acc2 += dt
		acc3 += dt
		if acc >= 0.25 then
			tick(acc)
			acc = 0
		end
		if acc2 >= 0.5 then
			acc2 = 0
			for player, st in pairs(DATA) do
				remotes.State:FireClient(player, snapshot(player, st))
			end
			slowTick()
		end
		if acc3 >= 60 then
			acc3 = 0
			for p in pairs(DATA) do
				task.spawn(save, p)
			end
		end
	end)
end

return Game
