local drawableSprite = require("structs.drawable_sprite")
local drawableRectangle = require("structs.drawable_rectangle")
local utils = require("utils")

local defaultActiveBack = "000000ff"
local defaultDisabledBack = "1f2e2dff"
local defaultActiveLine = "ffffffff"
local defaultDisabledLine = "6a8480ff"

-- 方向对应的箭头贴图（与 C# 侧按角度取帧的映射一致）
local arrowTextures = {
    right = "objects/CommunalHelper/dreamMoveBlock/arrow00",
    left = "objects/CommunalHelper/dreamMoveBlock/arrow04",
    up = "objects/CommunalHelper/dreamMoveBlock/arrow02",
    down = "objects/CommunalHelper/dreamMoveBlock/arrow06"
}

-- 取颜色，字段留空时回退默认值；六位写法补足 alpha
local getColor = function(value, fallback)
    if value == nil or value == "" then
        value = fallback
    end

    local color = utils.getColor(value) or utils.getColor(fallback)

    if color and #color < 4 then
        color[4] = 1
    end

    return color
end

local sampleDreamMoveBlock = {
    name = "CorreWithCare/SampleDreamMoveBlock",
    depth = -11000,
    minimumSize = { 16, 16 },
    canResize = { true, true },
    fieldInformation = {
        direction = {
            fieldType = "string",
            allowEmpty = false,
            editable = false,
            options = { "right", "left", "up", "down" }
        },
        activeBackColor = {
            fieldType = "color",
            useAlpha = true
        },
        disabledBackColor = {
            fieldType = "color",
            useAlpha = true
        },
        activeLineColor = {
            fieldType = "color",
            useAlpha = true
        },
        disabledLineColor = {
            fieldType = "color",
            useAlpha = true
        }
    },
    fieldOrder = {},
    placements = {
        name = "default",
        data = {
            width = 16,
            height = 16,
            direction = "right",
            moveSpeed = 60,
            canSteer = false,
            noCollide = false,
            noCollideSteer = false,
            crashTime = 0.15,
            regenTime = 3,
            shakeOnCollision = true,
            noDebris = false,
            oneUse = false,
            speed = 240,
            allowRedirects = false,
            allowSameDirectionDash = false,
            sameDirectionSpeedMultiplier = 2,
            conserveSpeed = false,
            activeBackColor = defaultActiveBack,
            disabledBackColor = defaultDisabledBack,
            activeLineColor = defaultActiveLine,
            disabledLineColor = defaultDisabledLine,
            particlePath = "objects/dreamblock/particles",
            depth = -100
        }
    },
    sprite = function(room, entity)
        local x = entity.x or 0
        local y = entity.y or 0
        local width = entity.width or 16
        local height = entity.height or 16

        local backColor = getColor(entity.activeBackColor, defaultActiveBack)
        local lineColor = getColor(entity.activeLineColor, defaultActiveLine)

        local sprites = {
            drawableRectangle.fromRectangle("fill", x, y, width, height, backColor),
            drawableRectangle.fromRectangle("line", x, y, width, height, lineColor)
        }

        local arrowTexture = arrowTextures[entity.direction or "right"] or arrowTextures.right
        local arrow = drawableSprite.fromTexture(arrowTexture, entity)

        if arrow ~= nil then
            arrow:setJustification(0.5, 0.5)
            arrow:setPosition(x + width / 2, y + height / 2)
            table.insert(sprites, arrow)
        end

        return sprites
    end,
    selection = function(room, entity)
        return utils.rectangle(entity.x or 0, entity.y or 0, entity.width or 16, entity.height or 16)
    end
}

sampleDreamMoveBlock.associatedMods = { "CorreWithCare", "CommunalHelper" }

return sampleDreamMoveBlock
