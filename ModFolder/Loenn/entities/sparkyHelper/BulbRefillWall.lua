local drawableRectangle = require("structs.drawable_rectangle")
local drawableSprite = require("structs.drawable_sprite")

local sparkRefillWall = {
    name = "SparkyHelper/BulbRefillWall",
    placements = {
        {
            name = "BulbRefillWall",
            data = {
                width = 8,
                height = 8,
                borderColor = "ffd600",
                borderAlpha = 0.2,
                innerColor = "ffee0e",
                innerAlpha = 0.1,
                sprite = "SparkyHelper_BulbRefill",
                spriteColor = "ffffff",
                outlineColor = "000000",
                outlineWidth = 1,
                bloomAlpha = 0.8,
                bloomRadius = 16,
                waveFrequency = 0.6,
                waveRadius = 2,
                waveMode = "Vertical",
                depth = -100,
                respawnTime = 2.5,
                onlyOnce = false,
                -- bulbDashes = 1,
                -- particleShatterColor1 = "d3ffd4",
                -- particleShatterColor2 = "d3ffd4",
                -- particleRegenColor1 = "a5fff7",
                -- particleRegenColor2 = "a5fff7",
                -- particleGlowColor1 = "a5fff7",
                -- particleGlowColor2 = "a5fff7",
                -- touchSound = "",
                -- respawnSound = ""
            }
        }
    },
    fieldInformation = {
        borderColor = {
            fieldType = "color",
            allowXNAColors = true,
            allowEmpty = true
        },
        borderAlpha = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        innerColor = {
            fieldType = "color",
            allowXNAColors = true,
            allowEmpty = true
        },
        innerAlpha = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        sprite = {
            fieldType = "string",
            allowEmpty = false
        },
        spriteColor = {
            fieldType = "color",
            allowXNAColors = true,
            useAlpha = true,
            allowEmpty = false
        },
        outlineColor = {
            fieldType = "color",
            allowXNAColors = true,
            useAlpha = true,
            allowEmpty = false
        },
        outlineWidth = {
            fieldType = "integer",
            allowEmpty = false,
            minimumValue = 0
        },
        bloomAlpha = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        bloomRadius = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveFrequency = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveRadius = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveMode = {
            fieldType = "string",
            allowEmpty = false,
            editable = false,
            options = {
                "None",
                "Vertical",
                "Horizontal",
                "ForwardSlash",
                "BackSlash",
                "Clockwise",
                "CounterClockwise"
            }
        },
        depth = {
            fieldType = "integer",
            allowEmpty = false
        },
        respawnTime = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0.0167
        }
    },
    fieldOrder = {
        "x",
        "y",
        "width",
        "height",
        "sprite",
        "spriteColor",
        "borderColor",
        "borderAlpha",
        "innerColor",
        "innerAlpha",
        "respawnTime",
        "onlyOnce",
        "outlineColor",
        "outlineWidth",
        "bloomAlpha",
        "bloomRadius",
        "waveFrequency",
        "waveRadius",
        "waveMode",
        "depth"
    },
    sprite = function(room, entity, viewport)
        local renderBorderAlpha = entity.borderAlpha > 0.1 and entity.borderAlpha or 0.1
        local renderInnerAlpha = entity.innerAlpha > 0.1 and entity.innerAlpha or 0.1

        local borderColor = (entity.borderColor ~= "" and entity.borderColor or "#d3ffd4")
            .. string.format("%02x", math.floor(255 * renderBorderAlpha))
        local innerColor = (entity.innerColor ~= "" and entity.innerColor or "#a5fff7")
            .. string.format("%02x", math.floor(255 * renderInnerAlpha))

        return {
            drawableRectangle.fromRectangle("bordered", entity.x, entity.y, entity.width, entity.height, innerColor, borderColor),
            drawableSprite.fromTexture("SparkyHelper/BulbRefill/idle00", entity):setPosition(entity.x + entity.width / 2, entity.y + entity.height / 2)
        }
    end,
    depth = function(room, entity)
        return entity.depth
    end
}

return sparkRefillWall
