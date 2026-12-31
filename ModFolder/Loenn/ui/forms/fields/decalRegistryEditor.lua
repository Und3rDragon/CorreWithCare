local uiElements = require("ui.elements")
local registryEditor = require("mods").requireFromPlugin("ui.windows.decalRegistryEditor")

-- Entity property field that only shows the Registry Edit button
local registryField = {}

registryField.fieldType = "CorreWithCare.decalRegistryEditor"

function registryField.getElement(name, value, options)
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

    local editButton = uiElements.button("Registry Edit", function()
        registryEditor.open()
    end)

    formField.elements = { editButton }

    return formField
end

return registryField
