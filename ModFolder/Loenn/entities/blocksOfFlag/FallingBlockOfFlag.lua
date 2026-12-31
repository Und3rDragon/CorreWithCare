local fakeTilesHelper = require("helpers.fake_tiles")
local setups = require("mods").requireFromPlugin("utils.setups")

local fallingBlockOfFlag = {}

fallingBlockOfFlag.name = "CorreWithCare/FallingBlockOfFlag"
fallingBlockOfFlag.depth = 0
fallingBlockOfFlag.placements = {
    name = "default",
    data = {
        tiletype = fakeTilesHelper.getPlacementMaterial(),
        climbFall = true,
        width = 8,
        height = 8,
        depth = 0,
        flag = "flag"
    }
}

fallingBlockOfFlag.sprite = fakeTilesHelper.getEntitySpriteFunction("tiletype", false)
fallingBlockOfFlag.fieldInformation = fakeTilesHelper.addTileFieldInformation({
    depth = setups.depths
}, "tiletype")

return fallingBlockOfFlag
