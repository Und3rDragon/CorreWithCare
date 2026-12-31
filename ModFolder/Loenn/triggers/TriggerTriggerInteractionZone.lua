local drawableRectangle = require("structs.drawable_rectangle")
local drawableSprite = require("structs.drawable_sprite")
local utils = require("utils")

local controller = {}

controller.name = "CorreWithCare/TriggerTriggerInteractionZone"

controller.depth = -1000000

controller.nodeLimits = { 1, -1 }

controller.placements = {
    {
        name = "interactionZone",
        data = {
            width = 16,
            height = 16,
            indicatorX = 0.0,
            indicatorY = 0.0,
            delay = 0.0,
        }
    },
}

controller.ignoredFields = {
    "_name", "_id", "nodes"
}

function controller.selection(room, entity)
    return utils.rectangle(entity.x, entity.y, entity.width, entity.height)
end

function controller.sprite(room, entity)
    local x, y = entity.x or 0, entity.y or 0
    local width, height = entity.width or 16, entity.height or 16

    return {
        drawableRectangle.fromRectangle("line", x, y, width, height, { 1, 1, 1, 1 }),
        drawableSprite.fromTexture("CorreWithCare/LoennIcons/Activator", {
            x = x + (entity.indicatorX or 0),
            y = y + (entity.indicatorY or 0),
        }),
    }
end

return controller
