local drawableSprite = require("structs.drawable_sprite")
local utils = require("utils")
local setups = require("mods").requireFromPlugin("utils.setups")
local directory = require("mods").requireFromPlugin("utils.directory")

local particleDetonator = {}

particleDetonator.name = "CorreWithCare/ParticleDetonator"
particleDetonator.depth = function(entity) return entity.depth or -999999 end
particleDetonator.justification = { 0.5, 0.5 }

particleDetonator.fieldInformation = {
    particleDirectory = directory.gameplayPath(false, true),
    particleColors = {
        fieldType = "list_scroll",
        elementOptions = {
            fieldType = "color",
            useAlpha = true,
        },
        minimumElements = 1,
    },
    depth = setups.depths,
    particleCount = {
        fieldType = "integer",
        minimumValue = 0,
    },
    minSpeed = {
        minimumValue = 0,
    },
    maxSpeed = {
        minimumValue = 0,
    },
    minAppearTime = {
        minimumValue = 0,
    },
    maxAppearTime = {
        minimumValue = 0,
    },
    minExistTime = {
        minimumValue = 0,
    },
    maxExistTime = {
        minimumValue = 0,
    },
    minFadeTime = {
        minimumValue = 0,
    },
    maxFadeTime = {
        minimumValue = 0,
    },
    minFrameRate = {
        minimumValue = 0,
    },
    maxFrameRate = {
        minimumValue = 0,
    },
}

particleDetonator.placements = {
    name = "default",
    data = {
        particleDirectory = "particles/feather",
        particleColors = "FFFFFFFF,FFD27FFF,FF9A5CFF",
        flag = "flag",
        minSpeed = 19.0,
        maxSpeed = 21.0,
        minDeceleration = 1.5,
        maxDeceleration = 2.0,
        minExplodeRange = -180.0,
        maxExplodeRange = 180.0,
        minAfterReleaseAccelerationX = 0.0,
        maxAfterReleaseAccelerationX = 0.0,
        minAfterReleaseAccelerationY = 0.0,
        maxAfterReleaseAccelerationY = 0.0,
        particleCount = 24,
        minAppearTime = 0.05,
        maxAppearTime = 0.1,
        minExistTime = 1.0,
        maxExistTime = 1.5,
        minFadeTime = 0.2,
        maxFadeTime = 0.25,
        minParticleRotation = -30.0,
        maxParticleRotation = 30.0,
        minRotateSpeed = -30.0,
        maxRotateSpeed = 30.0,
        minFrameRate = 12.0,
        maxFrameRate = 12.0,
        depth = 0,
    }
}

local fallbackColor = { 1, 1, 1 }

local function parseColor(hex)
    if type(hex) ~= "string" or hex == "" then
        return fallbackColor
    end

    local success, r, g, b = utils.parseHexColor(hex)

    return success and { r, g, b } or fallbackColor
end

local function splitColors(colors)
    local result = {}

    if type(colors) ~= "string" then
        return result
    end

    for part in colors:gmatch("[^,%s]+") do
        table.insert(result, part)
    end

    return result
end

local function safeSprite(texture, entity)
    if type(texture) ~= "string" or texture == "" then
        return nil
    end

    local success, sprite = pcall(drawableSprite.fromTexture, texture, entity)

    return success and sprite or nil
end

function particleDetonator.sprite(room, entity)
    local sprites = {}

    local colors = splitColors(entity.particleColors)
    local color1 = parseColor(colors[1])
    local color2 = parseColor(colors[#colors] or colors[1])

    local mainSprite = safeSprite("CorreWithCare/LoennIcons/ParticleDetonator", entity)
    local outlineSprite = safeSprite("CorreWithCare/LoennIcons/ParticleDetonatorOutline", entity)

    if mainSprite then
        mainSprite:setColor(color1)
        table.insert(sprites, mainSprite)
    end

    if outlineSprite then
        outlineSprite:setColor(color2)
        table.insert(sprites, outlineSprite)
    end

    local particleLeft = safeSprite(entity.particleDirectory, entity)
    local particleRight = safeSprite(entity.particleDirectory, entity)

    if particleLeft and particleRight then
        particleLeft:addPosition(-8, -8)
        particleRight:addPosition(8, -8)

        particleLeft:setColor(color1)
        particleRight:setColor(color2)

        table.insert(sprites, particleLeft)
        table.insert(sprites, particleRight)
    end

    return sprites
end

function particleDetonator.selection(room, entity)
    return utils.rectangle(entity.x - 4, entity.y - 4, 8, 8)
end

return particleDetonator
