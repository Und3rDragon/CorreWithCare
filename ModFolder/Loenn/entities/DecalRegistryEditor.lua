local drawableSprite = require("structs.drawable_sprite")
local loadedState = require("loaded_state")
local mods = require("mods")
local utils = require("utils")
local registry = mods.requireFromPlugin("utils.decalRegistry")

local controller = {}

controller.name = "CorreWithCare/DecalRegistryEditor"

controller.placements = {
    name = "controller",
    data = {
        registryEditor = false,
    },
}

controller.fieldInformation = {
    registryEditor = {
        fieldType = "CorreWithCare.decalRegistryEditor",
    },
}

--[[
controller.fieldOrder = {
    "registryEditor",
}
]]

local function getAssociatedMods()
    local dependencies = {}
    local filename = loadedState.filename

    if filename then
        local modPath = mods.getFilenameModPath(filename)

        if modPath then
            local path = utils.joinpath(modPath, registry.FileName)
            local ok, document = pcall(registry.load, path)

            if ok and document then
                dependencies = registry.collectHelperDependencies(document)
            end
        end
    end

    table.insert(dependencies, 1, "CorreWithCare")
    return dependencies
end

controller.associatedMods = function(entity)
    return getAssociatedMods()
end

function controller.sprite(room, entity)
    return {
        drawableSprite.fromTexture("CorreWithCare/LoennIcons/Marker", entity),
    }
end

return controller
