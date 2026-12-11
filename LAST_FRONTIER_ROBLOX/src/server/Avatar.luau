--!nonstrict
-- Personaje de bloques del usuario como StarterCharacter (rig R6):
-- pelo rizado de bloques, cara con cejas, ojos y barba de candado, camiseta amarilla con cuello
-- y franjas negras, pantalón cargo rojo con bolsas y doblez, tenis negros con suela blanca.
local RS = game:GetService("ReplicatedStorage")
local StarterPlayer = game:GetService("StarterPlayer")
local LF = RS:WaitForChild("LF")
local Config = require(LF:WaitForChild("Config"))
local Noise = require(LF:WaitForChild("Noise"))

local Avatar = {}
local C = Config.CHAR

local function part(name, size, cf, color, parent, opts)
	local p = Instance.new("Part")
	p.Name = name
	p.Size = size
	p.CFrame = cf
	p.Color = color
	p.Material = Enum.Material.SmoothPlastic
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	p.Anchored = false
	if opts then
		for k, v in pairs(opts) do
			p[k] = v
		end
	end
	p.Parent = parent
	return p
end

-- pieza decorativa soldada a una parte del cuerpo (posición relativa en studs)
local function deco(body, size, offset, color, mat)
	local p = part("Deco", size, body.CFrame * offset, color, body.Parent, {
		CanCollide = false, CanQuery = false, CanTouch = false, Massless = true, CastShadow = true,
		Material = mat or Enum.Material.SmoothPlastic,
	})
	local w = Instance.new("WeldConstraint")
	w.Part0 = body
	w.Part1 = p
	w.Parent = p
	return p
end

local function motor(name, p0, p1, c0, c1, parent)
	local m = Instance.new("Motor6D")
	m.Name = name
	m.Part0 = p0
	m.Part1 = p1
	m.C0 = c0
	m.C1 = c1
	m.MaxVelocity = 0.1
	m.Parent = parent
	return m
end

local function face(head)
	if Config.FACE_DECAL ~= "" then
		local d = Instance.new("Decal")
		d.Name = "face"
		d.Face = Enum.NormalId.Front
		d.Texture = Config.FACE_DECAL
		d.Parent = head
		return
	end
	local sg = Instance.new("SurfaceGui")
	sg.Name = "Cara"
	sg.Face = Enum.NormalId.Front
	sg.SizingMode = Enum.SurfaceGuiSizingMode.PixelsPerStud
	sg.PixelsPerStud = 100
	sg.LightInfluence = 1
	sg.Parent = head
	local function fr(x, y, w, h, color, rot, round)
		local f = Instance.new("Frame")
		f.AnchorPoint = Vector2.new(0.5, 0.5)
		f.Position = UDim2.fromScale(x, y)
		f.Size = UDim2.fromScale(w, h)
		f.BackgroundColor3 = color
		f.BorderSizePixel = 0
		f.Rotation = rot or 0
		if round then
			local c = Instance.new("UICorner")
			c.CornerRadius = UDim.new(round, 0)
			c.Parent = f
		end
		f.Parent = sg
		return f
	end
	local brow, white = Color3.fromRGB(30, 20, 16), Color3.fromRGB(245, 240, 232)
	local iris, black = Color3.fromRGB(78, 50, 34), Color3.fromRGB(14, 10, 8)
	for _, sd in ipairs({ -1, 1 }) do
		local ex = 0.5 + sd * 0.19
		fr(ex, 0.25, 0.23, 0.065, brow, sd * -8, 0.4) -- ceja
		fr(ex, 0.36, 0.17, 0.11, white, 0, 0.5) -- ojo
		fr(ex + sd * -0.01, 0.365, 0.09, 0.1, iris, 0, 0.5)
		fr(ex + sd * -0.01, 0.365, 0.045, 0.05, black, 0, 0.5)
		fr(ex, 0.305, 0.18, 0.025, Color3.fromRGB(120, 70, 45), 0, 0.5) -- párpado
	end
	fr(0.5, 0.5, 0.09, 0.14, Color3.fromRGB(184, 112, 64), 0, 0.3) -- nariz
	fr(0.5, 0.635, 0.34, 0.07, brow, 0, 0.5) -- bigote
	fr(0.355, 0.7, 0.07, 0.15, brow, 0, 0.4)
	fr(0.645, 0.7, 0.07, 0.15, brow, 0, 0.4)
	fr(0.5, 0.82, 0.3, 0.17, brow, 0, 0.35) -- barba de candado
	fr(0.5, 0.715, 0.17, 0.045, Color3.fromRGB(150, 80, 60), 0, 0.5) -- labios
end

local function hair(head)
	local rnd = Noise.rng(4242)
	local hs = head.Size
	local n = 0
	for _ = 1, 4000 do
		if n >= 170 then
			break
		end
		local u = rnd() * 2 - 1
		local a = rnd() * math.pi * 2
		local r = math.sqrt(1 - u * u)
		local dx, dy, dz = math.cos(a) * r, u, math.sin(a) * r
		local x, y, z = dx * hs.X * 0.66, dy * hs.Y * 0.6 + hs.Y * 0.31, dz * hs.Z * 0.66
		local ok = true
		if y < -hs.Y * 0.48 then
			ok = false
		end
		if z < -hs.Z * 0.2 and y < hs.Y * 0.47 and math.abs(x) < hs.X * 0.55 then
			ok = false -- deja libre la cara
		end
		if z < -hs.Z * 0.12 and y < hs.Y * 0.14 then
			ok = false
		end
		if y < -hs.Y * 0.12 and math.abs(x) < hs.X * 0.4 and z < hs.Z * 0.25 then
			ok = false
		end
		if ok then
			local s = 0.3 + rnd() * 0.25
			local cf = CFrame.new(x, y, z) * CFrame.Angles(rnd() * 3, rnd() * 3, rnd() * 3)
			deco(head, Vector3.new(s, s * (0.85 + rnd() * 0.3), s), cf, C.hair[math.floor(rnd() * #C.hair) + 1])
			n += 1
		end
	end
end

function Avatar.buildRig()
	local rig = Instance.new("Model")
	rig.Name = "StarterCharacter"
	local base = CFrame.new(0, 3, 0)
	local hrp = part("HumanoidRootPart", Vector3.new(2, 2, 1), base, C.shirt, rig, { Transparency = 1, CanCollide = false })
	local torso = part("Torso", Vector3.new(2, 2, 1), base, C.shirt, rig)
	local head = part("Head", Vector3.new(1.4, 1.4, 1.3), base * CFrame.new(0, 1.7, 0), C.skin, rig)
	local la = part("Left Arm", Vector3.new(1, 2, 1), base * CFrame.new(-1.5, 0, 0), C.skin, rig, { CanCollide = false })
	local ra = part("Right Arm", Vector3.new(1, 2, 1), base * CFrame.new(1.5, 0, 0), C.skin, rig, { CanCollide = false })
	local ll = part("Left Leg", Vector3.new(1, 2, 1), base * CFrame.new(-0.5, -2, 0), C.pants, rig, { CanCollide = false })
	local rl = part("Right Leg", Vector3.new(1, 2, 1), base * CFrame.new(0.5, -2, 0), C.pants, rig, { CanCollide = false })
	rig.PrimaryPart = hrp

	-- uniones estándar de un rig R6 (las animaciones por defecto de Roblox las usan por nombre)
	motor("RootJoint", hrp, torso, CFrame.new(0, 0, 0, -1, 0, 0, 0, 0, 1, 0, 1, 0), CFrame.new(0, 0, 0, -1, 0, 0, 0, 0, 1, 0, 1, 0), hrp)
	motor("Neck", torso, head, CFrame.new(0, 1, 0, -1, 0, 0, 0, 0, 1, 0, 1, 0), CFrame.new(0, -0.7, 0, -1, 0, 0, 0, 0, 1, 0, 1, 0), torso)
	motor("Right Shoulder", torso, ra, CFrame.new(1, 0.5, 0, 0, 0, 1, 0, 1, 0, -1, 0, 0), CFrame.new(-0.5, 0.5, 0, 0, 0, 1, 0, 1, 0, -1, 0, 0), torso)
	motor("Left Shoulder", torso, la, CFrame.new(-1, 0.5, 0, 0, 0, -1, 0, 1, 0, 1, 0, 0), CFrame.new(0.5, 0.5, 0, 0, 0, -1, 0, 1, 0, 1, 0, 0), torso)
	motor("Right Hip", torso, rl, CFrame.new(1, -1, 0, 0, 0, 1, 0, 1, 0, -1, 0, 0), CFrame.new(0.5, 1, 0, 0, 0, 1, 0, 1, 0, -1, 0, 0), torso)
	motor("Left Hip", torso, ll, CFrame.new(-1, -1, 0, 0, 0, -1, 0, 1, 0, 1, 0, 0), CFrame.new(-0.5, 1, 0, 0, 0, -1, 0, 1, 0, 1, 0, 0), torso)

	-- cuello de la camiseta (negro, visible al frente)
	deco(torso, Vector3.new(0.95, 0.16, 0.06), CFrame.new(0, 0.93, -0.52), C.black)
	deco(torso, Vector3.new(0.12, 0.16, 0.5), CFrame.new(-0.5, 0.93, -0.27), C.black)
	deco(torso, Vector3.new(0.12, 0.16, 0.5), CFrame.new(0.5, 0.93, -0.27), C.black)
	-- mangas amarillas con franja negra
	for _, arm in ipairs({ la, ra }) do
		deco(arm, Vector3.new(1.06, 0.78, 1.06), CFrame.new(0, 0.62, 0), C.shirt)
		deco(arm, Vector3.new(1.08, 0.18, 1.08), CFrame.new(0, 0.15, 0), C.black)
	end
	-- pantalón: doblez, bolsas laterales y tenis
	for _, leg in ipairs({ ll, rl }) do
		local sd = leg == ll and -1 or 1
		deco(leg, Vector3.new(1.08, 0.3, 1.08), CFrame.new(0, -0.62, 0), C.pantsDark)
		deco(leg, Vector3.new(0.14, 0.55, 0.55), CFrame.new(sd * 0.55, 0.05, 0), C.pantsDark)
		deco(leg, Vector3.new(0.16, 0.09, 0.57), CFrame.new(sd * 0.56, 0.31, 0), Color3.fromRGB(116, 16, 32))
		deco(leg, Vector3.new(0.12, 0.4, 0.45), CFrame.new(sd * 0.54, -0.42, 0.05), C.pantsDark)
		deco(leg, Vector3.new(1.06, 0.3, 1.22), CFrame.new(0, -0.82, -0.1), C.black, Enum.Material.Fabric)
		deco(leg, Vector3.new(1.08, 0.12, 1.24), CFrame.new(0, -0.97, -0.1), C.white)
		deco(leg, Vector3.new(0.75, 0.1, 0.22), CFrame.new(0, -0.7, -0.6), C.white)
	end
	face(head)
	hair(head)

	local hum = Instance.new("Humanoid")
	hum.RigType = Enum.HumanoidRigType.R6
	hum.HipHeight = 0
	hum.WalkSpeed = Config.WALK
	hum.MaxSlopeAngle = 70
	hum.DisplayDistanceType = Enum.HumanoidDisplayDistanceType.None
	hum.Parent = rig
	return rig
end

function Avatar.install()
	local old = StarterPlayer:FindFirstChild("StarterCharacter")
	if old then
		old:Destroy()
	end
	local rig = Avatar.buildRig()
	rig.Parent = StarterPlayer
	return rig
end

return Avatar
