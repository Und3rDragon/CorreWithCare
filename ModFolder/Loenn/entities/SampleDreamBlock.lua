local drawableRectangle = require("structs.drawable_rectangle")
local utils = require("utils")

local setups = require("mods").requireFromPlugin("utils.setups")

local defaultActiveBack = "000000ff"
local defaultDisabledBack = "1f2e2dff"
local defaultActiveLine = "ffffffff"
local defaultDisabledLine = "6a8480ff"

-- 字段留空时回退默认值；六位写法补足 alpha
local getColor = function(value, fallback)
    if value == nil or value == "" then
        value = fallback
    end

    local color = utils.getColor(value) or utils.getColor(fallback)

    if color and #color < 4 then
        color[4] = 1
    end

    return color
end

local sampleDreamBlock = {}

sampleDreamBlock.name = "CorreWithCare/SampleDreamBlock"
sampleDreamBlock.depth = -11000
sampleDreamBlock.minimumSize = { 8, 8 }
sampleDreamBlock.canResize = { true, true }
sampleDreamBlock.nodeLimits = { 0, 1 }
sampleDreamBlock.nodeLineRenderType = "line"

sampleDreamBlock.fieldInformation = {
    depth = setups.depths,
    moveEase = setups.easers,
    attribute = {
        fieldType = "integer",
        options = {
            ["normal"] = 0,
            ["floaty"] = 1,
            ["falling"] = 2
        },
        editable = false
    },
    activeBackColor = {
        fieldType = "color",
        useAlpha = true
    },
    disabledBackColor = {
        fieldType = "color",
        useAlpha = true
    },
    activeLineColor = {
        fieldType = "color",
        useAlpha = true
    },
    disabledLineColor = {
        fieldType = "color",
        useAlpha = true
    }
}

sampleDreamBlock.placements = {
    name = "default",
    data = {
        width = 16,
        height = 16,
        depth = -11000,
        speed = 240,
        conserveSpeed = false,
        allowRedirects = false,
        allowSameDirectionDash = false,
        sameDirectionSpeedMultiplier = 1,
        activeBackColor = defaultActiveBack,
        disabledBackColor = defaultDisabledBack,
        activeLineColor = defaultActiveLine,
        disabledLineColor = defaultDisabledLine,
        particlePath = "objects/dreamblock/particles",
        moveEase = 3,
        moveSpeedMult = 1,
        fastMoving = false,
        oneUse = false,
        connected = false,
        attribute = 0,
        featherMode = false,
        forceShake = false,
        noCollide = false,
        legacyLandingBehavior = false
    }
}

sampleDreamBlock.sprite = function(room, entity)
    local x = entity.x or 0
    local y = entity.y or 0
    local width = entity.width or 16
    local height = entity.height or 16

    local backColor = getColor(entity.activeBackColor, defaultActiveBack)
    local lineColor = getColor(entity.activeLineColor, defaultActiveLine)

    return {
        drawableRectangle.fromRectangle("fill", x, y, width, height, backColor),
        drawableRectangle.fromRectangle("line", x, y, width, height, lineColor)
    }
end

sampleDreamBlock.selection = function(room, entity)
    local main = utils.rectangle(entity.x or 0, entity.y or 0, entity.width or 16, entity.height or 16)
    local nodes = {}

    for i, node in ipairs(entity.nodes or {}) do
        nodes[i] = utils.rectangle(node.x, node.y, entity.width or 16, entity.height or 16)
    end

    return main, nodes
end

return sampleDreamBlock
