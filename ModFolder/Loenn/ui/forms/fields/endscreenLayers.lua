local uiElements = require("ui.elements")
local stringField = require("ui.forms.fields.string")
local layerEditor = require("mods").requireFromPlugin("ui.windows.endscreenLayerEditor")

-- 结算画面图层字段：文本框保存图层字符串，右侧按钮打开图层编辑窗口
local layersField = {}

layersField.fieldType = "CorreWithCare.endscreenLayers"

-- 生成字段：右侧按钮打开图层编辑窗口，文本仍可手改
-- Code inspired from SorbetHelper buttons and Loenn editor src
function layersField.getElement(name, value, options)
    local formField = stringField.getElement(name, value, options)

    local editButton = uiElements.button("Edit Layers...", function()
        local currentValue = formField:getValue() or ""

        layerEditor.open(currentValue, function(newValue)
            formField:setValue(newValue)
            formField:notifyFieldChanged()
        end)
    end)

    formField.button = editButton
    formField.width = 3
    formField.elements = {
        formField.label, formField.field, editButton
    }

    return formField
end

return layersField
