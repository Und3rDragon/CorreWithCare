local drawableSprite = require("structs.drawable_sprite")
local setups = require("mods").requireFromPlugin("utils.setups")

local defaultTextureDirectory = "SparkyHelper/PresentBox/"
local defaultFlashSpriteTag = "SparkyHelper_PresentFlash"

local boxTextures = {
    [0] = "single_refill_present",
    [1] = "double_refill_present",
    [2] = "wattson_refill_present"
}

local presentBox = {
    name = "SparkyHelper/PresentBox",
    placements = {
        {
            name = "PresentBox",
            data = {
                depth = -10000,
                presentType = 0,
                textureDirectory = defaultTextureDirectory,
                flashSpriteTag = defaultFlashSpriteTag,
                removeDebris = false
            }
        }
    },
    fieldInformation = {
        presentType = {
            fieldType = "integer",
            editable = false,
            options = {
                ["Single Refill"] = 0,
                ["Double Refill"] = 1,
                ["Wattson Charge"] = 2,
            }
        },
        depth = setups.depths
    },
    fieldOrder = {
        "x",
        "y",
        "presentType",
        "depth",
        "textureDirectory",
        "flashSpriteTag",
        "removeDebris"
    },
    sprite = function(room, entity)
        local textureDirectory = entity.textureDirectory or defaultTextureDirectory
        local texture = textureDirectory .. (boxTextures[entity.presentType] or boxTextures[0])
        local boxSprite = drawableSprite.fromTexture(texture, entity)
        boxSprite:setJustification(0.5, 0.5)
        boxSprite:setPosition(entity.x + 16, entity.y + 16)

        local bowSprite = drawableSprite.fromTexture(textureDirectory .. "present_bow", entity)
        bowSprite:setJustification(0.5, 0.5)
        bowSprite:setPosition(entity.x + 16, entity.y - 8)

        return { boxSprite, bowSprite }
    end,
    depth = function(room, entity)
        return entity.depth
    end
}

return presentBox
