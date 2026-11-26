local drawableSprite = require("structs.drawable_sprite")
local drawableRectangle = require("structs.drawable_rectangle")
local drawableLine = require("structs.drawable_line")
local utils = require("utils")
local setups = require("mods").requireFromPlugin("utils.setups")

local entity = {}
local depth = 10000

local defaultTexture = "CorreWithCare/TheoSource/idle00"

local fillColor = { 1, 1, 1, 0.1 }
local borderColor = { 1, 1, 1, 0.4 }
local nodeColor = { 1, 1, 1, 1 }

entity.name = "CorreWithCare/EntityPinnerExtended"
entity.nodeLimits = { 0, 2 }

entity.associatedMods = { "LuckyHelper", "CorreWithCare" }

entity.placements = {
    {
        name = "normal",
        data = {
            depth = depth,
            attractSpeed = 160,
            limits = -1,
            adjustX = 0,
            adjustY = 0,
            naiveMove = false,
            types = "TheoCrystal",
            spriteXMLID = "corre_TheoSource",
            entityCounterName = "",
            roomCounterName = "",
            collider = "See Tooltip",
        }
    }
}

entity.fieldOrder = {
    
}

entity.fieldInformation = {
    depth = setups.depths,
    attractSpeed = {
        fieldType = "integer"
    },
    limits = {
        fieldType = "integer"
    },
    adjustX = {
        fieldType = "integer"
    },
    adjustY = {
        fieldType = "integer"
    },
    collider = {
        editable = false,
    },
}

--- 按圆周生成折线点，交给 drawable_line 绘制圆形检测区
local function circleLines(centerX, centerY, radius, color)
    local lines = {}

    if radius <= 0 then
        return lines
    end

    -- 每像素周长取一个点，保证小半径时不至于过疏
    local count = math.max(3, math.floor(2 * math.pi * radius + 0.5))
    local points = {}

    for i = 0, count - 1 do
        local angle = (2 * math.pi * i) / count

        table.insert(points, centerX + radius * math.cos(angle))
        table.insert(points, centerY + radius * math.sin(angle))
    end

    -- 回到起点，闭合圆环
    table.insert(points, points[1])
    table.insert(points, points[2])

    table.insert(lines, drawableLine.fromPoints(points, color, 1))

    return lines
end

--- 节点标记：4×4 白色实心方块
local function nodeMarker(node)
    return drawableRectangle.fromRectangle("fill", node.x - 3, node.y - 3, 6, 6, nodeColor)
end

function entity.sprite(room, entity)
    local sprites = {}

    -- 实体本体贴图
    table.insert(sprites, drawableSprite.fromTexture(defaultTexture, entity))

    local nodes = entity.nodes or {}

    if #nodes == 1 then
        -- 一个节点：以放置点为中心，放置点到节点的距离为半径
        local x, y = entity.x or 0, entity.y or 0
        local node = nodes[1]
        local radius = math.sqrt((node.x - x) ^ 2 + (node.y - y) ^ 2)

        for _, line in ipairs(circleLines(x, y, radius, borderColor)) do
            table.insert(sprites, line)
        end
    elseif #nodes >= 2 then
        -- 两个节点：作为矩形的一组对角
        local a, b = nodes[1], nodes[2]
        local left = math.min(a.x, b.x)
        local top = math.min(a.y, b.y)

        table.insert(sprites, drawableRectangle.fromRectangle("bordered", left, top, math.abs(b.x - a.x), math.abs(b.y - a.y), fillColor, borderColor))
    end

    for _, node in ipairs(nodes) do
        table.insert(sprites, nodeMarker(node))
    end

    return sprites
end

function entity.selection(room, entity)
    -- 实体本体：以放置点为中心的 16×16
    local baseRec = utils.rectangle(entity.x - 8, entity.y - 8, 16, 16)

    -- 节点：每个 4×4
    local nodeRecs = {}
    for _, node in ipairs(entity.nodes or {}) do
        table.insert(nodeRecs, utils.rectangle(node.x - 3, node.y - 3, 6, 6))
    end

    return baseRec, nodeRecs
end

entity.depth = depth

return entity
