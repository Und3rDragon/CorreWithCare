local stringField = require("ui.forms.fields.string")

-- Registry parameter value field with a grey type hint in the placeholder
local valueField = {}

valueField.fieldType = "CorreWithCare.decalRegistryParamValue"

function valueField.getElement(name, value, options)
    local formField = stringField.getElement(name, value, options)
    formField.field:setPlaceholder(options.placeholder or "")
    return formField
end

return valueField
