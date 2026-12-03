local drawableRectangle = require("structs.drawable_rectangle")
local utils = require("utils")
local drawableSprite = require("structs.drawable_sprite")

local controller = {}

controller.name = "CorreWithCare/TriggerTriggerer"

controller.depth = -1000000

controller.placements = {
    {
        name = "flag",
        data = {
            argument = "",
            triggerCondition = 0,
            triggerMode = 0,
        }
    },
    {
        name = "counter",
        data = {
            argument = "",
            triggerCondition = 1,
            triggerMode = 0,
        }
    },
    {
        name = "slider",
        data = {
            argument = "",
            triggerCondition = 2,
            triggerMode = 0,
        }
    },
}

controller.ignoredFields = {
    "_x", "_y", "x", "y"
}

controller.fieldInformation = 
{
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
            --["Expression"] = 3,
        },
        editable = false,
    },
    triggerMode = {
        fieldType = "integer",
        options = {
            ["Consistent"] = 0,
            ["Each Match"] = 1,
            ["Only Once"] = 2,
        },
        editable = false,
    },
}

function controller.sprite(room, entity)
    local sprite = {}
    local rect = drawableRectangle.fromRectangle("fill", entity.x, entity.y, 16, 16, {0.0, 0.0, 0.0})
    local iconSprite = drawableSprite.fromTexture("CorreWithCare/LoennIcons/Activator", entity)

    table.insert(sprite, iconSprite)

    local text = require("structs.drawable_text").fromText(entity.argument, entity.x - 24, entity.y + 8, 48, 16, nil, 1, {1,1,1,1})

    table.insert(sprite, text)

    return sprite
end

function controller.selection(room, entity)
    return utils.rectangle(entity.x - 8, entity.y - 8, 16, 16)
end

return controller