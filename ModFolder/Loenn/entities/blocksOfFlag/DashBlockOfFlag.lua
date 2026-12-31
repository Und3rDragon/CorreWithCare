local fakeTilesHelper = require("helpers.fake_tiles")
local setups = require("mods").requireFromPlugin("utils.setups")

local dashBlockOfFlag = {}

dashBlockOfFlag.name = "CorreWithCare/DashBlockOfFlag"
dashBlockOfFlag.depth = -10501
dashBlockOfFlag.placements = {
    name = "default",
    data = {
        tiletype = fakeTilesHelper.getPlacementMaterial(),
        blendin = true,
        canDash = true,
        permanent = true,
        width = 8,
        height = 8,
        depth = -10501,
        flag = "flag"
    }
}

dashBlockOfFlag.sprite = fakeTilesHelper.getEntitySpriteFunction("tiletype", "blendin")
dashBlockOfFlag.fieldInformation = fakeTilesHelper.addTileFieldInformation({
    depth = setups.depths
}, "tiletype")

return dashBlockOfFlag
