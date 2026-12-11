--!nonstrict
-- Ayudas para construir con piezas usando medidas en METROS.
local RS = game:GetService("ReplicatedStorage")
local Config = require(RS:WaitForChild("LF"):WaitForChild("Config"))

local Build = {}
local S = Config.S
Build.S = S

-- CFrame en studs a partir de una posición en metros y giros en radianes
function Build.at(x, y, z, ry, rx, rz)
	return CFrame.new(x * S, y * S, z * S) * CFrame.Angles(rx or 0, ry or 0, rz or 0)
end
-- desplazamiento local (metros) desde un CFrame base
function Build.rel(base, x, y, z, ry, rx, rz)
	return base * CFrame.new(x * S, y * S, z * S) * CFrame.Angles(rx or 0, ry or 0, rz or 0)
end

local function color(c)
	if typeof(c) == "Color3" then
		return c
	end
	return Color3.fromHex(c)
end
Build.color = color

local function finish(p, parent, size, cf, c, mat, opts)
	p.Anchored = true
	p.Size = Vector3.new(math.max(size.X, 0.05), math.max(size.Y, 0.05), math.max(size.Z, 0.05))
	p.CFrame = cf
	p.Color = color(c)
	p.Material = mat or Enum.Material.SmoothPlastic
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	if opts then
		for k, v in pairs(opts) do
			p[k] = v
		end
	end
	p.Parent = parent
	return p
end

-- caja de w×h×d metros
function Build.box(parent, w, h, d, cf, c, mat, opts)
	return finish(Instance.new("Part"), parent, Vector3.new(w * S, h * S, d * S), cf, c, mat, opts)
end
-- cuña (rampa): la cara alta queda en +Z local y baja hacia -Z
function Build.wedge(parent, w, h, d, cf, c, mat, opts)
	return finish(Instance.new("WedgePart"), parent, Vector3.new(w * S, h * S, d * S), cf, c, mat, opts)
end
function Build.corner(parent, w, h, d, cf, c, mat, opts)
	return finish(Instance.new("CornerWedgePart"), parent, Vector3.new(w * S, h * S, d * S), cf, c, mat, opts)
end
-- cilindro vertical de radio r y alto h
function Build.cyl(parent, r, h, cf, c, mat, opts)
	local p = Instance.new("Part")
	p.Shape = Enum.PartType.Cylinder
	return finish(p, parent, Vector3.new(h * S, r * 2 * S, r * 2 * S), cf * CFrame.Angles(0, 0, math.pi / 2), c, mat, opts)
end
function Build.ball(parent, r, cf, c, mat, opts)
	local p = Instance.new("Part")
	p.Shape = Enum.PartType.Ball
	return finish(p, parent, Vector3.new(r * 2 * S, r * 2 * S, r * 2 * S), cf, c, mat, opts)
end

-- techo de dos aguas (largo w en X, alto h, ancho d en Z) sobre el CFrame base (centro de la base)
function Build.gable(parent, w, h, d, base, c, mat)
	local a = Build.wedge(parent, w, h, d / 2, Build.rel(base, 0, h / 2, d / 4, math.pi), c, mat)
	local b = Build.wedge(parent, w, h, d / 2, Build.rel(base, 0, h / 2, -d / 4, 0), c, mat)
	return a, b
end
-- techo piramidal escalonado (estilo bloques): ancho w, alto h, n escalones
function Build.pyramid(parent, w, h, base, c, mat, n)
	n = n or 4
	for i = 0, n - 1 do
		local t = i / n
		local ww = w * (1 - t) + 0.1
		Build.box(parent, ww, h / n, ww, Build.rel(base, 0, h * t + h / n / 2, 0), c, mat)
	end
end

function Build.folder(name, parent)
	local f = Instance.new("Folder")
	f.Name = name
	f.Parent = parent or workspace
	return f
end
function Build.model(name, parent)
	local m = Instance.new("Model")
	m.Name = name
	m.Parent = parent
	return m
end

-- aviso de interacción (ProximityPrompt)
function Build.prompt(part, action, object, hold, dist)
	local pp = Instance.new("ProximityPrompt")
	pp.ActionText = action
	pp.ObjectText = object or ""
	pp.HoldDuration = hold or 0
	pp.MaxActivationDistance = (dist or 4.5) * S
	pp.RequiresLineOfSight = false
	pp.KeyboardKeyCode = Enum.KeyCode.E
	pp.Parent = part
	return pp
end

return Build
