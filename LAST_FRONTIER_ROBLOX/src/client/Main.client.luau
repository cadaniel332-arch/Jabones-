--!nonstrict
-- LAST FRONTIER · Tierra Verde: interfaz del jugador.
-- Barras de vida, hambre, sed y energía; objetivo; reloj y brújula; mochila con fabricación;
-- mapa; correr; beber del lago y los ríos; lluvia; avisos y sonidos.
local Players = game:GetService("Players")
local RS = game:GetService("ReplicatedStorage")
local Lighting = game:GetService("Lighting")
local RunService = game:GetService("RunService")
local UIS = game:GetService("UserInputService")
local CAS = game:GetService("ContextActionService")
local SoundService = game:GetService("SoundService")
local TweenService = game:GetService("TweenService")

local player = Players.LocalPlayer
local LF = RS:WaitForChild("LF")
local Config = require(LF:WaitForChild("Config"))
local Layout = require(LF:WaitForChild("Layout"))
local Items = require(LF:WaitForChild("Items"))
local UI = require(script.Parent:WaitForChild("UI"))
local S = Config.S
local ITEMS = Items.ITEMS

local gui = UI.new("ScreenGui", { Name = "LastFrontier", ResetOnSpawn = false, IgnoreGuiInset = true, ZIndexBehavior = Enum.ZIndexBehavior.Sibling, Parent = player:WaitForChild("PlayerGui") })

-- pantalla de carga ---------------------------------------------------------------
local loading = UI.new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = Color3.fromRGB(18, 32, 28), Parent = gui })
UI.label("LAST FRONTIER", { Parent = loading, Size = UDim2.new(1, 0, 0, 60), Position = UDim2.fromScale(0, 0.36), TextSize = 46, Font = UI.BOLD, TextXAlignment = Enum.TextXAlignment.Center, TextColor3 = UI.ACCENT })
UI.label("Tierra Verde", { Parent = loading, Size = UDim2.new(1, 0, 0, 30), Position = UDim2.new(0, 0, 0.36, 62), TextSize = 22, TextXAlignment = Enum.TextXAlignment.Center })
local loadText = UI.label("Conectando…", { Parent = loading, Size = UDim2.new(1, 0, 0, 30), Position = UDim2.new(0, 0, 0.36, 120), TextSize = 18, TextXAlignment = Enum.TextXAlignment.Center, TextColor3 = UI.MUTED })
local function updLoad()
	local s = workspace:GetAttribute("LF_Status") or "Conectando…"
	loadText.Text = s == "listo" and "¡Listo!" or s
	if s == "listo" then
		task.delay(0.6, function()
			loading.Visible = false
		end)
	end
end
workspace:GetAttributeChangedSignal("LF_Status"):Connect(updLoad)
updLoad()

local remotes = RS:WaitForChild("LFRemotes")
local R = {}
for _, n in ipairs({ "State", "Toast", "Sfx", "Craft", "Use", "Drink", "Sprint" }) do
	R[n] = remotes:WaitForChild(n)
end

-- sonidos (sonidos incluidos en Roblox) ------------------------------------------------
local SFX = {}
local function snd(name, id, vol)
	SFX[name] = UI.new("Sound", { SoundId = id, Volume = vol or 0.5, Parent = SoundService })
end
snd("tree", "rbxasset://sounds/swordslash.wav", 0.4)
snd("rock", "rbxasset://sounds/hit.wav", 0.5)
snd("maguey", "rbxasset://sounds/swordslash.wav", 0.3)
snd("bush", "rbxasset://sounds/button.wav", 0.5)
snd("field", "rbxasset://sounds/button.wav", 0.5)
snd("drink", "rbxasset://sounds/impact_water.mp3", 0.5)
snd("eat", "rbxasset://sounds/button.wav", 0.5)
snd("craft", "rbxasset://sounds/electronicpingshort.wav", 0.4)
snd("disc", "rbxasset://sounds/electronicpingshort.wav", 0.6)
R.Sfx.OnClientEvent:Connect(function(k)
	if SFX[k] then
		SFX[k]:Play()
	end
end)

-- avisos ------------------------------------------------------------------------
local toasts = UI.new("Frame", { Size = UDim2.new(0, 460, 0, 200), Position = UDim2.new(0.5, -230, 0, 96), BackgroundTransparency = 1, Parent = gui })
UI.new("UIListLayout", { Padding = UDim.new(0, 6), HorizontalAlignment = Enum.HorizontalAlignment.Center, SortOrder = Enum.SortOrder.LayoutOrder, Parent = toasts })
local toastN = 0
local function toast(msg, kind)
	toastN += 1
	local col = (kind == "good" and Color3.fromRGB(46, 96, 58)) or (kind == "warn" and Color3.fromRGB(122, 52, 40)) or (kind == "disc" and Color3.fromRGB(120, 92, 24)) or UI.DARK
	local t = UI.panel({ Size = UDim2.new(1, 0, 0, 0), AutomaticSize = Enum.AutomaticSize.Y, BackgroundColor3 = col, LayoutOrder = toastN, Parent = toasts })
	UI.pad(8).Parent = t
	UI.label(msg, { Parent = t, Size = UDim2.new(1, 0, 0, 0), AutomaticSize = Enum.AutomaticSize.Y, TextSize = 17, TextXAlignment = Enum.TextXAlignment.Center })
	local kids = {}
	for _, c in ipairs(toasts:GetChildren()) do
		if c:IsA("Frame") then
			table.insert(kids, c)
		end
	end
	if #kids > 4 then
		kids[1]:Destroy()
	end
	task.delay(3.4, function()
		t:Destroy()
	end)
end
R.Toast.OnClientEvent:Connect(toast)

-- barras de estado -------------------------------------------------------------------
local stats = UI.panel({ Size = UDim2.new(0, 230, 0, 128), Position = UDim2.new(0, 12, 0, 56), Parent = gui })
UI.pad(10).Parent = stats
UI.new("UIListLayout", { Padding = UDim.new(0, 6), Parent = stats })
local BARS = {}
for _, b in ipairs({ { "hp", "Salud", Color3.fromRGB(226, 78, 66) }, { "food", "Hambre", Color3.fromRGB(240, 168, 50) }, { "water", "Sed", Color3.fromRGB(72, 170, 230) }, { "en", "Energía", Color3.fromRGB(240, 214, 72) } }) do
	local row = UI.new("Frame", { Size = UDim2.new(1, 0, 0, 22), BackgroundTransparency = 1, Parent = stats })
	UI.label(b[2], { Parent = row, Size = UDim2.new(0, 64, 1, 0), TextSize = 14, TextColor3 = UI.MUTED })
	local bg = UI.new("Frame", { Size = UDim2.new(1, -110, 0, 10), Position = UDim2.new(0, 66, 0.5, -5), BackgroundColor3 = Color3.fromRGB(70, 78, 82), BorderSizePixel = 0, Parent = row }, { UI.corner(5) })
	local fill = UI.new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = b[3], BorderSizePixel = 0, Parent = bg }, { UI.corner(5) })
	local num = UI.label("100", { Parent = row, Size = UDim2.new(0, 38, 1, 0), Position = UDim2.new(1, -38, 0, 0), TextSize = 15, Font = UI.BOLD, TextXAlignment = Enum.TextXAlignment.Right })
	BARS[b[1]] = { fill = fill, num = num }
end
local quest = UI.panel({ Size = UDim2.new(0, 230, 0, 0), AutomaticSize = Enum.AutomaticSize.Y, Position = UDim2.new(0, 12, 0, 192), Parent = gui })
UI.pad(10).Parent = quest
UI.new("UIListLayout", { Padding = UDim.new(0, 2), Parent = quest })
UI.label("Objetivo", { Parent = quest, Size = UDim2.new(1, 0, 0, 18), TextSize = 14, Font = UI.BOLD, TextColor3 = UI.ACCENT })
local questText = UI.label("", { Parent = quest, Size = UDim2.new(1, 0, 0, 0), AutomaticSize = Enum.AutomaticSize.Y, TextSize = 16, Font = UI.BOLD })
local coldTag = UI.label("Tienes frío: busca una fogata, una antorcha o un refugio", { Parent = quest, Size = UDim2.new(1, 0, 0, 0), AutomaticSize = Enum.AutomaticSize.Y, TextSize = 14, TextColor3 = Color3.fromRGB(140, 200, 255), Visible = false })

-- reloj y brújula ---------------------------------------------------------------------
local clock = UI.panel({ Size = UDim2.new(0, 170, 0, 30), Position = UDim2.new(0.5, -85, 0, 12), Parent = gui })
local clockText = UI.label("Día 1 · 07:00", { Parent = clock, Size = UDim2.fromScale(1, 1), TextXAlignment = Enum.TextXAlignment.Center, Font = UI.BOLD })
local compass = UI.panel({ Size = UDim2.new(0, 260, 0, 24), Position = UDim2.new(0.5, -130, 0, 48), ClipsDescendants = true, BackgroundTransparency = 0.4, Parent = gui })
local DIRS = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" }
local dirLabels = {}
for i, d in ipairs(DIRS) do
	dirLabels[i] = UI.label(d, { Parent = compass, Size = UDim2.new(0, 30, 1, 0), TextXAlignment = Enum.TextXAlignment.Center, Font = UI.BOLD, TextSize = 14, TextColor3 = d == "N" and UI.ACCENT or UI.TEXT })
end
UI.new("Frame", { Parent = compass, Size = UDim2.new(0, 2, 0, 6), Position = UDim2.new(0.5, -1, 0, 0), BackgroundColor3 = UI.ACCENT, BorderSizePixel = 0 })

-- botones -------------------------------------------------------------------------
local openPanel -- se define más abajo
local topBtns = UI.new("Frame", { Size = UDim2.new(0, 260, 0, 40), Position = UDim2.new(1, -272, 0, 56), BackgroundTransparency = 1, Parent = gui })
UI.new("UIListLayout", { FillDirection = Enum.FillDirection.Horizontal, HorizontalAlignment = Enum.HorizontalAlignment.Right, Padding = UDim.new(0, 8), Parent = topBtns })
UI.button("Mapa  [M]", { Size = UDim2.new(0, 110, 1, 0), Parent = topBtns }, function()
	openPanel("map")
end)
UI.button("Mochila  [I]", { Size = UDim2.new(0, 130, 1, 0), Parent = topBtns }, function()
	openPanel("pack")
end)

-- efectos de pantalla -------------------------------------------------------------------
local hurt = UI.new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = Color3.fromRGB(200, 30, 20), BackgroundTransparency = 1, BorderSizePixel = 0, ZIndex = 0, Parent = gui })
local cold = UI.new("Frame", { Size = UDim2.fromScale(1, 1), BackgroundColor3 = Color3.fromRGB(70, 130, 220), BackgroundTransparency = 1, BorderSizePixel = 0, ZIndex = 0, Parent = gui })

-- estado recibido del servidor -------------------------------------------------------------
local STATE = nil
local lastHp = 100
local renderPack -- se define más abajo
R.State.OnClientEvent:Connect(function(st)
	STATE = st
	for k, b in pairs(BARS) do
		local v = math.clamp(st[k] or 0, 0, 100)
		b.fill.Size = UDim2.fromScale(v / 100, 1)
		b.num.Text = tostring(math.floor(v + 0.5))
	end
	if st.hp < lastHp - 3 then
		hurt.BackgroundTransparency = 0.6
		TweenService:Create(hurt, TweenInfo.new(0.6), { BackgroundTransparency = 1 }):Play()
	end
	lastHp = st.hp
	local q = Items.currentQuest(st)
	if q then
		questText.Text = q.t .. (q.pr and (" (" .. q.pr(st) .. ")") or "")
	else
		questText.Text = "¡Completaste todos los objetivos! Sigue explorando Tierra Verde."
	end
	coldTag.Visible = st.cold == true
	cold.BackgroundTransparency = st.cold and 0.86 or 1
	if renderPack then
		renderPack()
	end
end)

-- correr --------------------------------------------------------------------------
local running = false
local function setRun(on)
	if running ~= on then
		running = on
		R.Sprint:FireServer(on)
	end
end
CAS:BindAction("LFCorrer", function(_, state)
	if state == Enum.UserInputState.Begin then
		setRun(true)
	elseif state == Enum.UserInputState.End or state == Enum.UserInputState.Cancel then
		setRun(false)
	end
	return Enum.ContextActionResult.Pass
end, true, Enum.KeyCode.LeftShift, Enum.KeyCode.RightShift, Enum.KeyCode.ButtonL3)
CAS:SetTitle("LFCorrer", "Correr")
CAS:SetPosition("LFCorrer", UDim2.new(1, -170, 1, -150))

-- mochila ---------------------------------------------------------------------------
local pack = UI.panel({ Size = UDim2.new(0.9, 0, 0.78, 0), Position = UDim2.fromScale(0.05, 0.12), Visible = false, BackgroundTransparency = 0.05, Parent = gui })
UI.new("UISizeConstraint", { MaxSize = Vector2.new(900, 560), Parent = pack })
UI.pad(14).Parent = pack
UI.label("Mochila", { Parent = pack, Size = UDim2.new(0.5, 0, 0, 30), TextSize = 24, Font = UI.BOLD, TextColor3 = UI.ACCENT })
UI.button("Cerrar", { Size = UDim2.new(0, 90, 0, 32), Position = UDim2.new(1, -90, 0, 0), Parent = pack }, function()
	openPanel(nil)
end)
local invList = UI.new("ScrollingFrame", { Size = UDim2.new(0.5, -8, 1, -44), Position = UDim2.new(0, 0, 0, 44), BackgroundTransparency = 1, BorderSizePixel = 0, ScrollBarThickness = 6, AutomaticCanvasSize = Enum.AutomaticSize.Y, CanvasSize = UDim2.new(), Parent = pack })
UI.new("UIListLayout", { Padding = UDim.new(0, 6), SortOrder = Enum.SortOrder.LayoutOrder, Parent = invList })
local craftList = UI.new("ScrollingFrame", { Size = UDim2.new(0.5, -8, 1, -44), Position = UDim2.new(0.5, 8, 0, 44), BackgroundTransparency = 1, BorderSizePixel = 0, ScrollBarThickness = 6, AutomaticCanvasSize = Enum.AutomaticSize.Y, CanvasSize = UDim2.new(), Parent = pack })
UI.new("UIListLayout", { Padding = UDim.new(0, 6), SortOrder = Enum.SortOrder.LayoutOrder, Parent = craftList })

local function icon(id, parent)
	local f = UI.new("Frame", { Size = UDim2.new(0, 40, 0, 40), BackgroundColor3 = Items.COLOR[id] or UI.MUTED, BorderSizePixel = 0, Parent = parent }, { UI.corner(8) })
	UI.label(string.upper(string.sub(ITEMS[id].n, 1, 2)), { Parent = f, Size = UDim2.fromScale(1, 1), TextXAlignment = Enum.TextXAlignment.Center, Font = UI.BOLD, TextSize = 15, TextColor3 = Color3.fromRGB(30, 30, 30) })
	return f
end
local function useLabel(id)
	local it = ITEMS[id]
	if it.eat then
		return "Comer"
	elseif it.drink then
		return "Beber"
	elseif id == "antorcha" then
		return "Encender"
	elseif id == "fogata" or id == "refugio" then
		return "Colocar"
	end
	return nil
end
local lastPackKey = ""
renderPack = function()
	if not pack.Visible or not STATE then
		return
	end
	local key = game:GetService("HttpService"):JSONEncode(STATE.inv)
	if key == lastPackKey then
		return
	end
	lastPackKey = key
	for _, c in ipairs(invList:GetChildren()) do
		if c:IsA("Frame") or c:IsA("TextLabel") then
			c:Destroy()
		end
	end
	for _, c in ipairs(craftList:GetChildren()) do
		if c:IsA("Frame") or c:IsA("TextLabel") then
			c:Destroy()
		end
	end
	local any = false
	for i, id in ipairs(Items.ORDER) do
		local n = STATE.inv[id]
		if n and n > 0 then
			any = true
			local row = UI.panel({ Size = UDim2.new(1, -8, 0, 58), BackgroundColor3 = Color3.fromRGB(44, 54, 58), LayoutOrder = i, Parent = invList })
			UI.pad(8).Parent = row
			icon(id, row)
			UI.label(ITEMS[id].n .. " ×" .. n, { Parent = row, Size = UDim2.new(1, -150, 0, 20), Position = UDim2.new(0, 50, 0, 0), Font = UI.BOLD })
			UI.label(ITEMS[id].d or "Material", { Parent = row, Size = UDim2.new(1, -150, 0, 18), Position = UDim2.new(0, 50, 0, 21), TextSize = 13, TextColor3 = UI.MUTED })
			local ul = useLabel(id)
			if ul then
				UI.button(ul, { Size = UDim2.new(0, 90, 0, 34), Position = UDim2.new(1, -90, 0.5, -17), BackgroundColor3 = Color3.fromRGB(64, 112, 72), Parent = row }, function()
					R.Use:FireServer(id)
					if id == "fogata" or id == "refugio" then
						openPanel(nil)
					end
				end)
			end
		end
	end
	if not any then
		UI.label("Tu mochila está vacía. Acércate a un árbol, una roca o un maguey y mantén E (o toca el aviso).", { Parent = invList, Size = UDim2.new(1, -8, 0, 60), TextColor3 = UI.MUTED })
	end
	for i, r in ipairs(Items.RECIPES) do
		local it = ITEMS[r.id]
		local row = UI.panel({ Size = UDim2.new(1, -8, 0, 74), BackgroundColor3 = Color3.fromRGB(44, 54, 58), LayoutOrder = i, Parent = craftList })
		UI.pad(8).Parent = row
		icon(r.id, row)
		UI.label(it.n, { Parent = row, Size = UDim2.new(1, -170, 0, 20), Position = UDim2.new(0, 50, 0, 0), Font = UI.BOLD })
		UI.label(it.d, { Parent = row, Size = UDim2.new(1, -170, 0, 18), Position = UDim2.new(0, 50, 0, 20), TextSize = 13, TextColor3 = UI.MUTED })
		local parts = {}
		for _, k in ipairs(Items.REQ_ORDER) do
			local v = r.req[k]
			if v then
				table.insert(parts, ITEMS[k].n .. " " .. (STATE.inv[k] or 0) .. "/" .. v)
			end
		end
		UI.label(table.concat(parts, " · "), { Parent = row, Size = UDim2.new(1, -170, 0, 18), Position = UDim2.new(0, 50, 0, 40), TextSize = 13, TextColor3 = UI.ACCENT })
		local own = r.one and (STATE.inv[r.id] or 0) > 0
		local can = Items.canCraft(STATE, r)
		local b = UI.button(own and "Ya lo tienes" or "Fabricar", { Size = UDim2.new(0, 110, 0, 34), Position = UDim2.new(1, -110, 0.5, -17), BackgroundColor3 = can and Color3.fromRGB(150, 110, 30) or Color3.fromRGB(70, 74, 76), Parent = row }, function()
			if can then
				R.Craft:FireServer(r.id)
			end
		end)
		b.AutoButtonColor = can
	end
end

-- mapa -------------------------------------------------------------------------
local map = UI.panel({ Size = UDim2.new(0, 560, 0, 600), Position = UDim2.new(0.5, -280, 0.5, -300), Visible = false, BackgroundTransparency = 0.05, Parent = gui })
UI.new("UIAspectRatioConstraint", { AspectRatio = 560 / 600, Parent = map })
UI.new("UISizeConstraint", { MaxSize = Vector2.new(560, 600), Parent = map })
UI.pad(12).Parent = map
UI.label("Mapa de Tierra Verde", { Parent = map, Size = UDim2.new(1, -100, 0, 30), TextSize = 22, Font = UI.BOLD, TextColor3 = UI.ACCENT })
UI.button("Cerrar", { Size = UDim2.new(0, 90, 0, 32), Position = UDim2.new(1, -90, 0, 0), Parent = map }, function()
	openPanel(nil)
end)
local mapArea = UI.new("Frame", { Size = UDim2.new(1, 0, 1, -40), Position = UDim2.new(0, 0, 0, 40), BackgroundColor3 = Color3.fromRGB(23, 80, 110), BorderSizePixel = 0, ClipsDescendants = true, Parent = map }, { UI.corner(8) })
UI.new("UIAspectRatioConstraint", { AspectRatio = 1, Parent = mapArea })
local mapBuilt, mapBuilding = false, false
local MAPN = 64
local POI_UI = {}
local arrow
local function toMap(x, z)
	return UDim2.fromScale((x + 512) / 1024, (z + 512) / 1024)
end
local function buildMap()
	if mapBuilt or mapBuilding then
		return
	end
	mapBuilding = true
	local waitLbl = UI.label("Dibujando el mapa…", { Parent = mapArea, Size = UDim2.fromScale(1, 1), TextXAlignment = Enum.TextXAlignment.Center })
	local cell = 1024 / MAPN
	for j = 0, MAPN - 1 do
		for i = 0, MAPN - 1 do
			local x, z = -512 + (i + 0.5) * cell, -512 + (j + 0.5) * cell
			local h = Layout.H(x, z)
			local col
			local lvl = Layout.waterInfo(x, z)
			if lvl then
				col = lvl > 0.5 and Color3.fromRGB(60, 140, 170) or Color3.fromRGB(23, 80, 110)
			else
				local sl = Layout.hyp(Layout.H(x + 2, z) - Layout.H(x - 2, z), Layout.H(x, z + 2) - Layout.H(x, z - 2)) / 4
				local c = Layout.surface(x, z, h, sl)
				local light = 0.9 + math.clamp((Layout.H(x - 3, z - 3) - h) * 0.05, -0.2, 0.2)
				col = Color3.new(math.min(1, c[1] * light), math.min(1, c[2] * light), math.min(1, c[3] * light))
			end
			UI.new("Frame", { Parent = mapArea, Size = UDim2.fromScale(1 / MAPN + 0.001, 1 / MAPN + 0.001), Position = UDim2.fromScale(i / MAPN, j / MAPN), BackgroundColor3 = col, BorderSizePixel = 0 })
		end
		if j % 4 == 0 then
			task.wait()
		end
	end
	waitLbl:Destroy()
	for _, p in ipairs(Items.POIS) do
		local dot = UI.new("Frame", { Parent = mapArea, Size = UDim2.new(0, 14, 0, 14), AnchorPoint = Vector2.new(0.5, 0.5), Position = toMap(p[4], p[5]), BackgroundColor3 = UI.MUTED, BorderSizePixel = 0, ZIndex = 3 }, { UI.corner(7), UI.stroke(Color3.new(1, 1, 1), 2) })
		local lbl = UI.label("?", { Parent = dot, Size = UDim2.new(0, 150, 0, 18), Position = UDim2.new(0.5, -75, 1, 2), TextSize = 13, Font = UI.BOLD, TextXAlignment = Enum.TextXAlignment.Center, TextStrokeTransparency = 0.3, ZIndex = 3 })
		POI_UI[p[1]] = { dot = dot, lbl = lbl, name = p[2] }
	end
	arrow = UI.label("▲", { Parent = mapArea, Size = UDim2.new(0, 24, 0, 24), AnchorPoint = Vector2.new(0.5, 0.5), TextSize = 22, Font = UI.BOLD, TextXAlignment = Enum.TextXAlignment.Center, TextColor3 = UI.ACCENT, TextStrokeTransparency = 0, ZIndex = 5 })
	mapBuilt = true
	mapBuilding = false
end
local function updateMap()
	if not mapBuilt then
		return
	end
	for id, u in pairs(POI_UI) do
		local known = STATE and STATE.disc[id]
		u.dot.BackgroundColor3 = known and UI.ACCENT or Color3.fromRGB(110, 118, 114)
		u.lbl.Text = known and u.name or "?"
	end
	local ch = player.Character
	local hrp = ch and ch:FindFirstChild("HumanoidRootPart")
	if hrp then
		arrow.Position = toMap(hrp.Position.X / S, hrp.Position.Z / S)
		local lv = workspace.CurrentCamera.CFrame.LookVector
		arrow.Rotation = math.deg(math.atan2(lv.X, -lv.Z))
	end
end

openPanel = function(which)
	pack.Visible = which == "pack" and not pack.Visible
	map.Visible = which == "map" and not map.Visible
	if pack.Visible then
		lastPackKey = ""
		renderPack()
	end
	if map.Visible then
		task.spawn(function()
			buildMap()
			updateMap()
		end)
	end
end
UIS.InputBegan:Connect(function(input, processed)
	if processed then
		return
	end
	if input.KeyCode == Enum.KeyCode.M then
		openPanel("map")
	elseif input.KeyCode == Enum.KeyCode.I or input.KeyCode == Enum.KeyCode.B then
		openPanel("pack")
	elseif input.KeyCode == Enum.KeyCode.Escape then
		openPanel(nil)
	end
end)

-- beber del lago y los ríos (aviso local que sigue al jugador) ---------------------------------
local anchor = UI.new("Part", { Name = "LFAgua", Anchored = true, CanCollide = false, CanQuery = false, CanTouch = false, Transparency = 1, Size = Vector3.new(1, 1, 1), Parent = workspace })
local drinkPrompt = UI.new("ProximityPrompt", { ActionText = "Beber agua dulce", ObjectText = "Agua", KeyboardKeyCode = Enum.KeyCode.E, RequiresLineOfSight = false, MaxActivationDistance = 14, Enabled = false, Parent = anchor })
drinkPrompt.Triggered:Connect(function()
	R.Drink:FireServer()
end)
task.spawn(function()
	while true do
		task.wait(0.25)
		local ch = player.Character
		local hrp = ch and ch:FindFirstChild("HumanoidRootPart")
		local found = false
		if hrp then
			local p = hrp.Position
			local lv = hrp.CFrame.LookVector
			local x, y, z = p.X / S, p.Y / S, p.Z / S
			for _, d in ipairs({ 0, 0.8, 1.6, 2.5, 3.5, 4.5 }) do
				local wx, wz = x + lv.X * d, z + lv.Z * d
				local lvl, fresh = Layout.waterInfo(wx, wz)
				if lvl and math.abs(y - 1.2 - lvl) < 3 then
					anchor.Position = Vector3.new(wx * S, lvl * S + 1, wz * S)
					drinkPrompt.ActionText = fresh and "Beber agua dulce" or "Probar el agua"
					drinkPrompt.ObjectText = fresh and "Agua dulce" or "Mar (agua salada)"
					found = true
					break
				end
			end
		end
		drinkPrompt.Enabled = found
	end
end)

-- lluvia ---------------------------------------------------------------------------
local rainPart = UI.new("Part", { Name = "LFLluvia", Anchored = true, CanCollide = false, CanQuery = false, CanTouch = false, Transparency = 1, Size = Vector3.new(120, 1, 120), Parent = workspace })
local rainPE = UI.new("ParticleEmitter", {
	Rate = 0, Lifetime = NumberRange.new(0.8, 1), Speed = NumberRange.new(90, 110), EmissionDirection = Enum.NormalId.Bottom,
	Size = NumberSequence.new(0.12), Squash = NumberSequence.new(-3), Transparency = NumberSequence.new(0.35),
	Color = ColorSequence.new(Color3.fromRGB(190, 205, 220)), LightInfluence = 1, Orientation = Enum.ParticleOrientation.FacingCameraWorldUp,
	Shape = Enum.ParticleEmitterShape.Box, ShapeStyle = Enum.ParticleEmitterShapeStyle.Volume, Parent = rainPart,
})

-- ayuda inicial -----------------------------------------------------------------------
player.CharacterAdded:Connect(function()
	task.wait(1.5)
	if not player:GetAttribute("LFAyuda") then
		player:SetAttribute("LFAyuda", true)
		toast("Sobrevive en Tierra Verde. Mantén E (o toca el aviso) para recoger recursos.")
		task.wait(3.6)
		toast("I = mochila y fabricar · M = mapa · Shift = correr")
	end
end)

-- cada cuadro: reloj, brújula, lluvia y mapa ---------------------------------------------------------
RunService.RenderStepped:Connect(function()
	local t = Lighting.ClockTime
	local hh, mm = math.floor(t), math.floor((t % 1) * 60)
	clockText.Text = string.format("Día %d · %02d:%02d", workspace:GetAttribute("Day") or 1, hh, mm)
	local cam = workspace.CurrentCamera
	local lv = cam.CFrame.LookVector
	local head = math.deg(math.atan2(lv.X, -lv.Z))
	for i, l in ipairs(dirLabels) do
		local a = (i - 1) * 45 - head
		a = (a + 180) % 360 - 180
		l.Visible = math.abs(a) < 80
		l.Position = UDim2.new(0.5, a / 80 * 130 - 15, 0, 0)
	end
	local rain = workspace:GetAttribute("Rain") or 0
	rainPE.Rate = rain * 700
	rainPart.CFrame = CFrame.new(cam.CFrame.Position + Vector3.new(0, 40, 0))
	if map.Visible then
		updateMap()
	end
end)
