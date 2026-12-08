local fakeTilesHelper = require("helpers.fake_tiles")
local utils = require("utils")
local drawableRectangle = require("structs.drawable_rectangle")
local drawableLine = require("structs.drawable_line")
local drawableSprite = require("structs.drawable_sprite")

local sampleSlope = {}

sampleSlope.name = "CorreWithCare/SampleSlope"
sampleSlope.nodeLimits = { 1, 1 }
sampleSlope.placementType = "line"
sampleSlope.nodeVisibility = "always"
sampleSlope.depth = function(entity) return entity.depth or -10003 end
sampleSlope.associatedMods = { "CorreWithCare", "XaphanHelper" }

sampleSlope.fieldInformation = function(entity)
    local orig = {}

    if entity.bgTexture then
        orig = fakeTilesHelper.getFieldInformation("tiletype", "tilesBg")(entity)
    else
        orig = fakeTilesHelper.getFieldInformation("tiletype", "tilesFg")(entity)
    end

    orig["renderMode"] = {
        fieldType = "integer",
        options = {
            ["Normal"] = 0,
            ["Visual Only"] = 1,
            ["Collider Only"] = 2
        },
        editable = false
    }

    orig["slideMode"] = {
        fieldType = "integer",
        options = {
            ["No Sliding"] = 0,
            ["Allow Sliding"] = 1,
            ["Force Sliding"] = 2
        },
        editable = false
    }

    orig["surfaceSoundIndex"] = {
        fieldType = "integer",
        options = {
            ["None 0"] = 0,
            ["Dirt 1"] = 1,
            ["Wood 2"] = 2,
            ["Stone 3"] = 3,
            ["Grass 4"] = 4,
            ["Sand 5"] = 5,
            ["Snow 6"] = 6,
            ["Old Site 7"] = 7,
            ["Resort 8"] = 8,
            ["Resort Wood 9"] = 9,
            ["Temple 10"] = 10,
            ["Reflection 11"] = 11,
            ["Core Ice 12"] = 12,
            ["Core Rock 13"] = 13
        },
        editable = true
    }

    orig["depth"] = require("mods").requireFromPlugin("utils.setups").depths

    return orig
end

sampleSlope.fieldOrder = {
    "x", "y",
    "tiletype", "bgTexture", "surfaceSoundIndex", "depth",
    "slideMode", "refillOnSlide",
    "stickyDash", "canJumpThrough", "affectPlayerSpeed",
    "upsideDown", "rainbow", "renderMode"
}

sampleSlope.placements = {
    name = "sample_slope",
    placementType = "line",
    data = {
        tiletype = "1",
        bgTexture = false,
        surfaceSoundIndex = 8,
        depth = -10003,
        slideMode = 0,
        refillOnSlide = true,
        stickyDash = false,
        canJumpThrough = false,
        affectPlayerSpeed = false,
        upsideDown = false,
        rainbow = false,
        renderMode = 0
    }
}

-- 预览：三个点画三角形轮廓（斜边 + 底边 + 竖直边，直角边平行于坐标轴）
sampleSlope.sprite = function(room, entity)
    local nodes = entity.nodes or {}
    local node = nodes[1]

    if not node then
        return {}
    end

    local x1, y1 = entity.x or 0, entity.y or 0
    local x2, y2 = node.x, node.y

    if x1 == x2 and y1 == y2 then
        return {}
    end

    -- 高端端点与低端端点
    local highX, highY, lowX, lowY

    if y1 <= y2 then
        highX, highY = x1, y1
        lowX, lowY = x2, y2
    else
        highX, highY = x2, y2
        lowX, lowY = x1, y1
    end

    -- 直角点：高端那一侧的竖直边与底边的交点
    local cornerX, cornerY = highX, lowY

    local points = {
        highX, highY,
        lowX, lowY,
        cornerX, cornerY,
        highX, highY
    }

    return { drawableLine.fromPoints(points, { 1.0, 1.0, 1.0 }, 2) }
end

sampleSlope.selection = function(room, entity)
    local main = utils.rectangle((entity.x or 0) - 4, (entity.y or 0) - 4, 8, 8)

    local nodeRectangles = {}
    for i, node in ipairs(entity.nodes or {}) do
        nodeRectangles[i] = utils.rectangle(node.x - 4, node.y - 4, 8, 8)
    end

    return main, nodeRectangles
end

return sampleSlope
