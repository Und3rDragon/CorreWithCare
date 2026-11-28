local drawableNinePatch = require("structs.drawable_nine_patch")
local utils = require("utils")

local sampleCrumbleBlock = {}

local textures = {
    "JungleHelper/mossy", "JungleHelper/thin", "JungleHelper/dark", "JungleHelper/mosaic"
}

sampleCrumbleBlock.name = "CorreWithCare/SampleCrumbleBlock"
sampleCrumbleBlock.nodeLimits = { 0, -1 }
sampleCrumbleBlock.nodeLineRenderType = "line"
sampleCrumbleBlock.nodeVisibility = "always"
sampleCrumbleBlock.depth = 0
sampleCrumbleBlock.associatedMods = { "CorreWithCare", "JungleHelper" }
sampleCrumbleBlock.canResize = { true, false }
sampleCrumbleBlock.minimumSize = { 8, 8 }
sampleCrumbleBlock.fieldInformation = {
    texture = {
        fieldType = "string",
        allowEmpty = false,
        editable = false,
        options = textures
    }
}
sampleCrumbleBlock.fieldOrder = {
    "x", "y", "width", "texture",
    "betweenWaitTime", "betweenMoveTime", "respawnDelay",
    "minCrumbleDurationOnTop", "maxCrumbleDurationOnTop", "crumbleDurationOnSide",
    "oneUse", "lightBlockingOpacity"
}
sampleCrumbleBlock.placements = {}

for _, texture in ipairs(textures) do
    table.insert(sampleCrumbleBlock.placements, {
        name = texture:match("[^/]+$"),
        data = {
            width = 8,
            texture = texture,
            betweenWaitTime = 1,
            betweenMoveTime = 1,
            respawnDelay = 2,
            minCrumbleDurationOnTop = 0.2,
            maxCrumbleDurationOnTop = 0.6,
            crumbleDurationOnSide = 1,
            oneUse = false,
            lightBlockingOpacity = 0.2
        }
    })
end

local ninePatchOptions = {
    mode = "fill",
    fillMode = "repeat",
    border = 0
}

local function generateSprite(entity, position)
    local x, y = position.x, position.y
    local width = math.max(entity.width or 8, 8)

    local variant = entity.texture or "JungleHelper/mossy"
    local texture = "objects/crumbleBlock/" .. variant

    return drawableNinePatch.fromTexture(texture, ninePatchOptions, x, y, width, 8)
end

sampleCrumbleBlock.sprite = function(room, entity)
    return generateSprite(entity, entity)
end

sampleCrumbleBlock.nodeSprite = function(room, entity, node)
    return generateSprite(entity, node)
end

sampleCrumbleBlock.selection = function(room, entity)
    local mainRectangle = utils.rectangle(entity.x or 0, entity.y or 0, math.max(entity.width or 8, 8), 8)

    local nodeRectangles = {}
    for i, node in ipairs(entity.nodes or {}) do
        nodeRectangles[i] = utils.rectangle(node.x, node.y, math.max(entity.width or 8, 8), 8)
    end

    return mainRectangle, nodeRectangles
end

return sampleCrumbleBlock
