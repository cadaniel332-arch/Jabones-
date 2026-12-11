--!nonstrict
-- LAST FRONTIER · Tierra Verde: arranque del servidor.
-- Construye el personaje, la isla, las construcciones y la naturaleza, y luego deja entrar a los jugadores.
local here = script.Parent
local Avatar = require(here:WaitForChild("Avatar"))
local WorldGen = require(here:WaitForChild("WorldGen"))
local Structures = require(here:WaitForChild("Structures"))
local Nature = require(here:WaitForChild("Nature"))
local Game = require(here:WaitForChild("Game"))

local function status(msg)
	workspace:SetAttribute("LF_Status", msg)
	print("[LastFrontier] " .. msg)
end

status("Preparando…")
Avatar.install()
Game.createRemotes()

local t0 = os.clock()
WorldGen.build(status)
local world = workspace:FindFirstChild("TierraVerde") or Instance.new("Folder")
world.Name = "TierraVerde"
world.Parent = workspace
status("Construyendo la villa, la aldea y las ruinas…")
WorldGen.buildExtras(world)
Structures.build(world, { water = Game.waterSource, crate = Game.crate })
status("Plantando la selva…")
local _, trees = Nature.build(world, Game.register)
print(string.format("[LastFrontier] Isla lista en %.1f s (%d árboles)", os.clock() - t0, trees))
status("listo")
Game.start()
