local drawableSprite = require("structs.drawable_sprite")

local controller = {}

controller.name = "CorreWithCare/HDFixCheckController"

controller.placements = {
    {
        name = "check",
        data = {
            State = true
        }
    }
}

function controller.sprite(room, entity)
    return {
        drawableSprite.fromTexture("CorreWithCare/LoennIcons/Marker", entity)
    }
end

return controller
