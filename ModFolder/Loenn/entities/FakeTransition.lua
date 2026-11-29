local drawableLine = require("structs.drawable_line")
local utils = require("utils")

local fakeTransition = {}

fakeTransition.name = "CorreWithCare/FakeTransition"

fakeTransition.placements = {
    {
        name = "fakeTransition",
        data = {
            up = false,
            down = false,
            left = false,
            right = false
        }
    }
}

fakeTransition.fieldOrder = {

}

local CROSS_HALF = 4
local CROSS_THICKNESS = 1
local RAY_THICKNESS = 1
local CROSS_COLOR = { 1, 1, 1, 1 }
local RAY_COLOR = { 1, 1, 1, 0.5 }

local function addLine(sprites, x1, y1, x2, y2, thickness, color)
    table.insert(sprites, drawableLine.fromPoints({ x1, y1, x2, y2 }, color, thickness))
end

function fakeTransition.sprite(room, entity)
    local sprites = {}
    local x = entity.x
    local y = entity.y

    if entity.up then
        addLine(sprites, x, y, x, 0, RAY_THICKNESS, RAY_COLOR)
    end

    if entity.down then
        addLine(sprites, x, y, x, room.height, RAY_THICKNESS, RAY_COLOR)
    end

    if entity.left then
        addLine(sprites, x, y, 0, y, RAY_THICKNESS, RAY_COLOR)
    end

    if entity.right then
        addLine(sprites, x, y, room.width, y, RAY_THICKNESS, RAY_COLOR)
    end

    addLine(sprites, x - CROSS_HALF, y, x + CROSS_HALF, y, CROSS_THICKNESS, CROSS_COLOR)
    addLine(sprites, x, y - CROSS_HALF, x, y + CROSS_HALF, CROSS_THICKNESS, CROSS_COLOR)

    return sprites
end

function fakeTransition.selection(room, entity)
    return utils.rectangle(entity.x - 8, entity.y - 8, 16, 16)
end

return fakeTransition
