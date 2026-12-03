local drawableRectangle = require("structs.drawable_rectangle")
local drawableSprite = require("structs.drawable_sprite")
local drawableText = require("structs.drawable_text")
local utils = require("utils")

local controller = {}

controller.name = "CorreWithCare/TriggerTrigger"

controller.depth = -1000000

controller.nodeLimits = { 1, -1 }

controller.placements = {
    {
        name = "flag",
        data = {
            width = 16,
            height = 16,
            argument = "",
            triggerCondition = 0,
            delay = 0.0,
            activateOnTransition = false,
            matchPosition = true,
            oneUse = false,
            onlyOnEnter = true,
            randomize = false,
        }
    },
    {
        name = "counter",
        data = {
            width = 16,
            height = 16,
            argument = "",
            triggerCondition = 1,
            delay = 0.0,
            activateOnTransition = false,
            matchPosition = true,
            oneUse = false,
            onlyOnEnter = true,
            randomize = false,
        }
    },
    {
        name = "slider",
        data = {
            width = 16,
            height = 16,
            argument = "",
            triggerCondition = 2,
            delay = 0.0,
            activateOnTransition = false,
            matchPosition = true,
            oneUse = false,
            onlyOnEnter = true,
            randomize = false,
        }
    },
}

controller.ignoredFields = {
    "_name", "_id", "nodes"
}

controller.fieldInformation = {
    argument = {
        options = {
            "flagA, !flagB, flagC",
            "someCounter == 1",
            "someSlider > 2.5",
        },
    },
    triggerCondition = {
        fieldType = "integer",
        options = {
            ["Flags"] = 0,
            ["Counter"] = 1,
            ["Slider"] = 2,
        },
        editable = false,
    },
}

function controller.selection(room, entity)
    return utils.rectangle(entity.x, entity.y, entity.width, entity.height)
end

function controller.sprite(room, entity)
    local x, y = entity.x or 0, entity.y or 0
    local width, height = entity.width or 16, entity.height or 16

    local sprites = {
        drawableRectangle.fromRectangle("line", x, y, width, height, { 1, 1, 1, 1 }),
        drawableSprite.fromTexture("CorreWithCare/LoennIcons/Activator", entity),
    }

    local text = drawableText.fromText(entity.argument, x - 24, y + height + 2, 48, 16, nil, 1, { 1, 1, 1, 1 })

    table.insert(sprites, text)

    return sprites
end

return controller
