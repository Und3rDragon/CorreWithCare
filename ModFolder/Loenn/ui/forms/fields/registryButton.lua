local uiElements = require("ui.elements")

-- Inline button field used by the Registry Editor window
local buttonField = {}

buttonField.fieldType = "CorreWithCare.registryButton"

function buttonField.getElement(name, value, options)
    local formField = {
        name = name,
        initialValue = value,
        currentValue = value,
        width = 1,
    }

    function formField:getValue()
        return self.currentValue
    end

    function formField:setValue(newValue)
        self.currentValue = newValue
    end

    function formField:fieldValid()
        return true
    end

    function formField:fieldWarning()
        return true
    end

    local button = uiElements.button(options.buttonText or name, function()
        if options.onClick then
            options.onClick()
        end
    end)

    formField.elements = { button }

    return formField
end

return buttonField
