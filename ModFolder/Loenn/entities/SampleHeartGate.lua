local drawableSprite = require("structs.drawable_sprite")
local drawableRectangle = require("structs.drawable_rectangle")
local drawableLine = require("structs.drawable_line")
local utils = require("utils")

-- 心门贴图固定取自游戏内置资源，横向实体靠旋转适配
local edgeTexture = "objects/heartdoor/edge"
local capTexture = "objects/heartdoor/top"

local defaultColor = "18668fff"

-- 切割面标记线的颜色
local cutColor = { 1, 1, 1, 0.7 }

-- 张开后两块实心块边缘的标记线颜色
local openColor = { 1, 0, 0, 0.85 }

-- 张开距离：与 C# 侧一致，默认 32，放了节点时取节点到实体的轴向距离
local gateOpenDistance = function(entity, horizontal)
    local node = entity.nodes and entity.nodes[1]

    if node == nil then
        return 32
    end

    if horizontal then
        return math.abs((node.x or entity.x or 0) - (entity.x or 0))
    end

    return math.abs((node.y or entity.y or 0) - (entity.y or 0))
end

local halfPi = math.pi / 2

-- 取实体的填充色，字段留空时回退默认值；补足 alpha 使六位写法也带完整透明度
local gateColor = function(entity)
    local value = entity.customColor
    if value == nil or value == "" then
        value = defaultColor
    end

    local color = utils.getColor(value) or utils.getColor(defaultColor)

    if color and #color < 4 then
        color[4] = 1
    end

    return color
end

local gateFieldInformation = function(horizontal)
    local sideOptions = horizontal and { "down", "up" } or { "left", "right" }

    return {
        condition = {
            fieldType = "string",
            allowEmpty = false,
            editable = false,
            options = { "heartGem", "strawberry", "goldenStrawberry", "dash", "jump", "counter" }
        },
        requires = {
            fieldType = "integer",
            allowEmpty = false,
            minimumValue = 1
        },
        triggerDistance = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        loadingDistance = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        side = {
            fieldType = "string",
            allowEmpty = false,
            editable = false,
            options = sideOptions
        },
        customColor = {
            fieldType = "color",
            useAlpha = true
        }
    }
end

local gateFieldOrder = function(horizontal)
    return {
        "x",
        "y",
        horizontal and "height" or "width",
        "condition",
        "requires",
        "triggerDistance",
        "loadingDistance",
        "side",
        "customColor",
        "startHidden",
        "accelerate"
    }
end

-- 纵向门：竖墙，左右两条边贴 edge，上下两端贴 top
local verticalSprite = function(room, entity)
    local x = entity.x or 0
    local y = entity.y or 0
    local width = entity.width or 8
    local roomHeight = room.height
    local color = gateColor(entity)

    local sprites = { drawableRectangle.fromRectangle("fill", x, 0, width, roomHeight, color) }

    local sample = drawableSprite.fromTexture(edgeTexture, entity)
    local thickness = sample and sample.meta.height or 8

    for i = 0, roomHeight - 1, thickness do
        local left = drawableSprite.fromTexture(edgeTexture, entity)
        left:setJustification(0.5, 0.5)
        left:setScale(-1, 1)
        left:setPosition(x + thickness / 2, i + thickness / 2)

        local right = drawableSprite.fromTexture(edgeTexture, entity)
        right:setJustification(0.5, 0.5)
        right:setPosition(x + width - thickness / 2, i + thickness / 2)

        table.insert(sprites, left)
        table.insert(sprites, right)
    end

    for j = 0, width - 1, thickness do
        local top = drawableSprite.fromTexture(capTexture, entity)
        top:setJustification(0.5, 0.5)
        top:setPosition(x + j + thickness / 2, thickness / 2)

        local bottom = drawableSprite.fromTexture(capTexture, entity)
        bottom:setJustification(0.5, 0.5)
        bottom:setScale(1, -1)
        bottom:setPosition(x + j + thickness / 2, roomHeight - thickness / 2)

        table.insert(sprites, top)
        table.insert(sprites, bottom)
    end

    -- 切割面：两块实心块的交界，横向一条线贯穿门厚
    table.insert(sprites, drawableLine.fromPoints({ x, y, x + width, y }, cutColor, 1))

    -- 张开后的上下边缘
    local openDistance = gateOpenDistance(entity, false)
    table.insert(sprites, drawableLine.fromPoints({ x, y - openDistance, x + width, y - openDistance }, openColor, 1))
    table.insert(sprites, drawableLine.fromPoints({ x, y + openDistance, x + width, y + openDistance }, openColor, 1))

    return sprites
end

-- 横向门：横墙，上下两条边贴旋转 90° 的 edge，左右两端贴旋转 90° 的 top
local horizontalSprite = function(room, entity)
    local x0 = entity.x or 0
    local y = entity.y or 0
    local height = entity.height or 8
    local roomWidth = room.width
    local color = gateColor(entity)

    local sprites = { drawableRectangle.fromRectangle("fill", 0, y, roomWidth, height, color) }

    local sample = drawableSprite.fromTexture(edgeTexture, entity)
    local thickness = sample and sample.meta.height or 8

    for i = 0, roomWidth - 1, thickness do
        local top = drawableSprite.fromTexture(edgeTexture, entity)
        top:setJustification(0.5, 0.5)
        top:setPosition(i + thickness / 2, y + thickness / 2)
        top.rotation = -halfPi

        local bottom = drawableSprite.fromTexture(edgeTexture, entity)
        bottom:setJustification(0.5, 0.5)
        bottom:setPosition(i + thickness / 2, y + height - thickness / 2)
        bottom.rotation = halfPi

        table.insert(sprites, top)
        table.insert(sprites, bottom)
    end

    for j = 0, height - 1, thickness do
        local left = drawableSprite.fromTexture(capTexture, entity)
        left:setJustification(0.5, 0.5)
        left:setPosition(thickness / 2, y + j + thickness / 2)
        left.rotation = halfPi

        local right = drawableSprite.fromTexture(capTexture, entity)
        right:setJustification(0.5, 0.5)
        right:setPosition(roomWidth - thickness / 2, y + j + thickness / 2)
        right.rotation = -halfPi

        table.insert(sprites, left)
        table.insert(sprites, right)
    end

    -- 切割面：两块实心块的交界，纵向一条线贯穿门厚
    table.insert(sprites, drawableLine.fromPoints({ x0, y, x0, y + height }, cutColor, 1))

    -- 张开后的左右边缘
    local openDistance = gateOpenDistance(entity, true)
    table.insert(sprites, drawableLine.fromPoints({ x0 - openDistance, y, x0 - openDistance, y + height }, openColor, 1))
    table.insert(sprites, drawableLine.fromPoints({ x0 + openDistance, y, x0 + openDistance, y + height }, openColor, 1))

    return sprites
end

local verticalSelection = function(room, entity)
    local x = entity.x or 0
    local width = entity.width or 8

    return utils.rectangle(x, 0, width, room.height)
end

local horizontalSelection = function(room, entity)
    local y = entity.y or 0
    local height = entity.height or 8

    return utils.rectangle(0, y, room.width, height)
end

-- 旋转时在横竖两态间切换：换轴交换宽高，检测侧映射到新方向的对应侧
local toVerticalSide = { down = "left", up = "right" }
local toHorizontalSide = { left = "down", right = "up" }

local rotateGate = function(room, entity, rotationDirection)
    local horizontal = entity._name == "CorreWithCare/SampleHeartGateHorizontal"

    if horizontal then
        entity._name = "CorreWithCare/SampleHeartGate"
        entity.side = toVerticalSide[entity.side] or "left"
    else
        entity._name = "CorreWithCare/SampleHeartGateHorizontal"
        entity.side = toHorizontalSide[entity.side] or "down"
    end

    entity.width, entity.height = entity.height or 8, entity.width or 8

    return true
end

local gate = {
    name = "CorreWithCare/SampleHeartGate",
    depth = 0,
    minimumSize = { 8, 8 },
    canResize = { true, false },
    fieldInformation = gateFieldInformation(false),
    fieldOrder = gateFieldOrder(false),
    placements = {
        name = "normal",
        data = {
            width = 8,
            condition = "heartGem",
            requires = 1,
            triggerDistance = 100,
            loadingDistance = 80,
            side = "left",
            customColor = defaultColor,
            startHidden = true,
            directory = "objects/heartdoor/",
            accelerate = false,
        }
    },
    sprite = verticalSprite,
    selection = verticalSelection,
    rotate = rotateGate
}

local horizontalGate = {
    name = "CorreWithCare/SampleHeartGateHorizontal",
    depth = 0,
    minimumSize = { 8, 8 },
    canResize = { false, true },
    fieldInformation = gateFieldInformation(true),
    fieldOrder = gateFieldOrder(true),
    placements = {
        name = "horizontal",
        data = {
            height = 8,
            condition = "heartGem",
            requires = 1,
            triggerDistance = 100,
            loadingDistance = 80,
            side = "down",
            customColor = defaultColor,
            startHidden = true,
            directory = "objects/heartdoor/",
            accelerate = false,
        }
    },
    sprite = horizontalSprite,
    selection = horizontalSelection,
    rotate = rotateGate
}

return { gate, horizontalGate }
