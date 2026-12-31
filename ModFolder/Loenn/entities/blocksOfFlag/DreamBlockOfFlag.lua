local setups = require("mods").requireFromPlugin("utils.setups")

local dreamBlockOfFlag = {}

dreamBlockOfFlag.name = "CorreWithCare/DreamBlockOfFlag"
dreamBlockOfFlag.depth = -11000
dreamBlockOfFlag.fillColor = {0.0, 0.0, 0.0}
dreamBlockOfFlag.borderColor = {1.0, 1.0, 1.0}
dreamBlockOfFlag.nodeLineRenderType = "line"
dreamBlockOfFlag.nodeLimits = {0, 1}
dreamBlockOfFlag.fieldInformation = {
    depth = setups.depths
}
dreamBlockOfFlag.placements = {
    name = "default",
    data = {
        fastMoving = false,
        oneUse = false,
        width = 8,
        height = 8,
        depth = -11000,
        flag = "flag"
    }
}

return dreamBlockOfFlag
