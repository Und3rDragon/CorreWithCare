local drawableSprite = require("structs.drawable_sprite")

local controller = {}

controller.name = "CorreWithCare/DecalColorController"

controller.placements = {
    name = "decalColor",
    data = {
        color = ""
    }
}

controller.fieldInformation = {
    color = {
        fieldType = "color",
        useAlpha = true,
        allowEmpty = true,
    }
}

function controller.sprite(room, entity)
    local sprite = {}

    table.insert(sprite, drawableSprite.fromTexture("CorreWithCare/LoennIcons/Marker", entity))

    return sprite
end

return controller
