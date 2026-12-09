local directory = require("mods").requireFromPlugin("utils.directory")

local controller = {}

controller.name = "CorreWithCare/SampleEndscreenController"
controller.depth = -100000

-- 图集目录：只选文件夹，选中后转成模组内相对路径（不带结尾斜杠）
local atlasPath = directory.folderPath("Graphics/Atlases/", true)

local layersTooltip = "One entry per layer, separated by |. Inside a layer use key=value pairs separated by ;.\n"
    .. "Keys: img=name1,name2 (several names = frame animation); pos=x,y; scroll=x,y; fps=6; alpha=1; scale=1; speed=x,y; loop=true\n"
    .. "Example: img=bg00,bg01;pos=0,0;scroll=0.2,0.2|img=fg;pos=960,540;scroll=1\n"
    .. "Order is draw order: entries listed first are drawn first (lowest)."

controller.placements = {
    name = "controller",
    data = {
        atlas = "",
        layers = "",
        title = "",
        showTitle = true,
        subText1 = "",
        subText1Color = "ffffffff",
        subText2 = "",
        subText2Color = "ffffffff",
        music = "",
        hideVanillaTimer = false,
        startX = 0,
        startY = 0,
        centerX = 0,
        centerY = 0,
        offsetX = 0,
        offsetY = 0,
        slideDuration = 1.5,
        requiredTime = 0,
        showTime = false,
        requiredStrawberries = 0,
        showStrawberries = false,
        strawberriesColor = "ffffffff",
        strawberriesMaxColor = "ffd700ff",
        requiredItemPercent = 0,
        showItemPercent = false,
        itemPercentColor = "ffffffff",
        itemPercentMaxColor = "ffd700ff",
        requiredFlags = "",
        requirementsCheck = 0,
        priority = 0,
    }
}

--[[
controller.fieldOrder = {
    "x", "y",
    "atlas", "layers",
    "title", "showTitle", "subText1", "subText1Color", "subText2", "subText2Color",
    "music", "hideVanillaTimer",
    "startX", "startY", "centerX", "centerY", "offsetX", "offsetY", "slideDuration",
    "requiredTime", "showTime",
    "requiredStrawberries", "showStrawberries", "strawberriesColor", "strawberriesMaxColor",
    "requiredItemPercent", "showItemPercent", "itemPercentColor", "itemPercentMaxColor",
    "requiredFlags", "requirementsCheck", "priority",
}
]]

controller.fieldInformation = {
    atlas = atlasPath,
    layers = {
        fieldType = "CorreWithCare.endscreenLayers",
        tooltipText = layersTooltip,
    },
    subText1Color = {
        fieldType = "color",
        useAlpha = true,
    },
    subText2Color = {
        fieldType = "color",
        useAlpha = true,
    },
    strawberriesColor = {
        fieldType = "color",
        useAlpha = true,
    },
    strawberriesMaxColor = {
        fieldType = "color",
        useAlpha = true,
    },
    itemPercentColor = {
        fieldType = "color",
        useAlpha = true,
    },
    itemPercentMaxColor = {
        fieldType = "color",
        useAlpha = true,
    },
    slideDuration = {
        minimumValue = 0,
        allowEmpty = false,
    },
    requiredTime = {
        fieldType = "integer",
        minimumValue = 0,
    },
    requiredStrawberries = {
        fieldType = "integer",
        minimumValue = 0,
    },
    requiredItemPercent = {
        fieldType = "integer",
        minimumValue = 0,
        maximumValue = 100,
    },
    requirementsCheck = {
        fieldType = "integer",
        options = {
            ["Chapter"] = 0,
            ["Campaign"] = 1,
        },
        editable = false,
    },
    priority = {
        fieldType = "integer",
        minimumValue = 0,
    },
}

controller.fillColor = { 0.55, 0.97, 0.96, 0.4 }
controller.borderColor = { 0.99, 0.96, 0.47, 1.0 }

local drawableSprite = require("structs.drawable_sprite")

function controller.sprite(room, entity)
    local sprites = {}
    
    -- this entity has an "atlas" field, causing a conflict to the original "sprite" function
    -- changing this alternate format
    local iconSprite = drawableSprite.fromTexture("CorreWithCare/LoennIcons/END", {
        x = entity.x,
        y = entity.y,
    })

    table.insert(sprites, iconSprite)

    return sprites
end

return controller
