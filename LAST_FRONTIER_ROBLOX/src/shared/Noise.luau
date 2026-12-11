--!nonstrict
-- Ruido Perlin y fbm idénticos a la versión web (misma isla con la misma semilla).
local Noise = {}

local perm = table.create(512, 0)
do
	local p = {}
	for i = 0, 255 do
		p[i] = i
	end
	local s = 1337
	for i = 255, 1, -1 do
		s = (s * 16807) % 2147483647
		local j = s % (i + 1)
		p[i], p[j] = p[j], p[i]
	end
	for i = 0, 511 do
		perm[i] = p[i % 256]
	end
end

local floor = math.floor

local function grad(h, x, y)
	h = h % 8
	if h == 0 then
		return x + y
	elseif h == 1 then
		return -x + y
	elseif h == 2 then
		return x - y
	elseif h == 3 then
		return -x - y
	elseif h == 4 then
		return x
	elseif h == 5 then
		return -x
	elseif h == 6 then
		return y
	end
	return -y
end

local function lerp(a, b, t)
	return a + (b - a) * t
end

function Noise.perlin(x, y)
	local fx, fy = floor(x), floor(y)
	local X, Y = fx % 256, fy % 256
	x -= fx
	y -= fy
	local u = x * x * x * (x * (x * 6 - 15) + 10)
	local v = y * y * y * (y * (y * 6 - 15) + 10)
	local a = perm[X] + Y
	local b = perm[X + 1] + Y
	return lerp(
		lerp(grad(perm[a], x, y), grad(perm[b], x - 1, y), u),
		lerp(grad(perm[a + 1], x, y - 1), grad(perm[b + 1], x - 1, y - 1), u),
		v
	)
end

function Noise.fbm(x, y, o)
	local s, a, f, n = 0, 0.5, 1, 0
	for _ = 1, o do
		s += a * Noise.perlin(x * f, y * f)
		n += a
		a *= 0.5
		f *= 2.03
	end
	return s / n
end

-- generador pseudoaleatorio con semilla (mismo algoritmo que la web)
function Noise.rng(seed)
	local s = seed
	return function()
		s = (s * 16807) % 2147483647
		return s / 2147483647
	end
end

return Noise
