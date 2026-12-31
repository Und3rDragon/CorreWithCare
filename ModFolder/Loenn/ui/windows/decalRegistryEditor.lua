local ui = require("ui")
local uiElements = require("ui.elements")
local uiUtils = require("ui.utils")
local form = require("ui.forms.form")
local widgetUtils = require("ui.widgets.utils")
local dropdowns = require("ui.widgets.dropdown")
local listWidgets = require("ui.widgets.lists")
local loadedState = require("loaded_state")
local utils = require("utils")
local mods = require("mods")
local registry = mods.requireFromPlugin("utils.decalRegistry")
local notifications = require("ui.notification")

-- Decal registry editor window
-- Loads the current mod's DecalRegistry.xml and writes it back only on Apply Registry

local editor = {}

local WINDOW_TITLE = "Registry Editor"
local MAX_HEIGHT = 620
local MAX_ATTRIBUTE_DROPDOWN_HEIGHT = 320

local group = uiElements.group({})

local activeWindow
local activeState
local rebuildScheduled = false
local windowX, windowY = 200, 120

local templateByName = {}

for _, template in ipairs(registry.Templates) do
    templateByName[template.name] = template
end

local createWindow
local closeWindow
local scheduleRebuild
local addDecal, deleteDecal, addAttribute, deleteAttribute, addParameter, applyRegistry

if not listWidgets._cwcDecalRegistryHeightWrapper then
    local originalGetMagicListHeight = listWidgets.getMagicListHeight

    listWidgets.getMagicListHeight = function(list, itemCount)
        local height = originalGetMagicListHeight(list, itemCount)

        if itemCount == nil and list._cwcDecalRegistryMaxHeight then
            return math.min(height, list._cwcDecalRegistryMaxHeight)
        end

        return height
    end

    listWidgets._cwcDecalRegistryHeightWrapper = true
end

local function notify(message)
    pcall(notifications.notify, message, 4, {
        tag = "CorreWithCare_DecalRegistry",
        clearSameTag = true,
    })
end

local function trim(value)
    return string.match(value or "", "^%s*(.-)%s*$")
end

local function clampIndex(index, count)
    if count <= 0 then
        return 0
    end

    index = tonumber(index) or 1
    index = math.floor(index)

    if index < 1 then
        return 1
    end

    if index > count then
        return count
    end

    return index
end

local function ensureSelection(state)
    local entries = state.document.entries

    if #entries == 0 then
        state.selectedDecal = 0
        state.selectedAttribute = 0
        return
    end

    state.selectedDecal = clampIndex(state.selectedDecal, #entries)

    local entry = entries[state.selectedDecal]
    local attributeCount = #entry.attributes

    if attributeCount == 0 then
        state.selectedAttribute = 0
    else
        state.selectedAttribute = clampIndex(state.selectedAttribute, attributeCount)
    end
end

local function resolveRegistryPath()
    local filename = loadedState.filename

    if not filename or filename == "" then
        return nil, "No map is loaded. Open a map in a mod first."
    end

    local modPath = mods.getFilenameModPath(filename)

    if not modPath then
        return nil, "The current map is not inside a mod folder."
    end

    return utils.joinpath(modPath, registry.FileName)
end

local function describeAttribute(attribute)
    local name = attribute.name

    if not name or name == "" then
        name = "(unnamed)"
    end

    local keys = {}

    for _, param in ipairs(attribute.params or {}) do
        if param.key and param.key ~= "" then
            table.insert(keys, param.key)
        end
    end

    if #keys > 0 then
        name = name .. " [" .. table.concat(keys, ", ") .. "]"
    end

    if #name > 72 then
        name = string.sub(name, 1, 69) .. "..."
    end

    return name
end

local function buildFormData(state)
    local data = {}
    local groups = {}
    local document = state.document
    local entries = document.entries

    local decalOptions = {}

    for index, entry in ipairs(entries) do
        local path = entry.path

        if not path or path == "" then
            path = "(empty path)"
        end

        decalOptions[string.format("%02d  %s", index, path)] = index
    end

    if #entries == 0 then
        decalOptions["(no decals)"] = 0
    end

    data.decalSel = state.selectedDecal

    table.insert(groups, {
        title = "Registry",
        fields = {
            decalSel = {
                fieldType = "integer",
                displayName = "Edit Decal",
                options = decalOptions,
                editable = false,
            },
        },
        fieldOrder = { "decalSel" },
    })

    local entry = entries[state.selectedDecal]

    if entry then
        data.dpath = entry.path or ""
        data.decalAdd = false
        data.decalDelete = false

        table.insert(groups, {
            title = "Decal",
            fields = {
                dpath = {
                    displayName = "Path",
                    tooltipText = "Path under Graphics/Atlases/Gameplay/decals. A trailing * selects a folder.",
                },
                decalAdd = {
                    fieldType = "CorreWithCare.registryButton",
                    buttonText = "Add Decal",
                    onClick = function()
                        addDecal(state)
                    end,
                },
                decalDelete = {
                    fieldType = "CorreWithCare.registryButton",
                    buttonText = "Delete Decal",
                    onClick = function()
                        deleteDecal(state)
                    end,
                },
            },
            fieldOrder = { "dpath", "decalAdd", "decalDelete" },
        })

        local attributes = entry.attributes
        local attributeOptions = {}

        for index, attribute in ipairs(attributes) do
            attributeOptions[string.format("%02d  %s", index, describeAttribute(attribute))] = index
        end

        if #attributes == 0 then
            attributeOptions["(no attributes)"] = 0
        end

        local attributeFields = {
            attrSel = {
                fieldType = "integer",
                displayName = "Edit Attribute",
                options = attributeOptions,
                editable = false,
            },
        }
        local attributeOrder = { "attrSel" }
        local attribute = attributes[state.selectedAttribute]

        data.attrSel = state.selectedAttribute

        if attribute then
            data.attrName = attribute.name or ""
            attributeFields.attrName = {
                displayName = "Attribute",
            }
            table.insert(attributeOrder, "attrName")
        end

        table.insert(groups, {
            title = "Attribute",
            fields = attributeFields,
            fieldOrder = attributeOrder,
        })

        if attribute and #attribute.params > 0 then
            local parameterFields = {}
            local parameterOrder = {}

            for index, param in ipairs(attribute.params) do
                local keyName = "paramKey" .. index
                local valueName = "paramValue" .. index

                data[keyName] = param.key or ""
                data[valueName] = param.value or ""

                parameterFields[keyName] = {
                    displayName = "Key " .. index,
                    tooltipText = "Clear the key to remove this parameter when applying the registry.",
                }
                parameterFields[valueName] = {
                    fieldType = "CorreWithCare.decalRegistryParamValue",
                    displayName = "Value " .. index,
                    placeholder = registry.getParameterTypeHint(attribute.name, param.key) or "",
                }

                table.insert(parameterOrder, keyName)
                table.insert(parameterOrder, valueName)
            end

            table.insert(groups, {
                title = "Parameters",
                fields = parameterFields,
                fieldOrder = parameterOrder,
            })
        end
    else
        data.decalAdd = false

        table.insert(groups, {
            title = "Decal",
            fields = {
                decalAdd = {
                    fieldType = "CorreWithCare.registryButton",
                    buttonText = "Add Decal",
                    onClick = function()
                        addDecal(state)
                    end,
                },
            },
            fieldOrder = { "decalAdd" },
        })
    end

    return data, groups
end

local function buildMissingFormData()
    local data = {
        registryStatus = "No DecalRegistry.xml found in this mod. Press Create Registry to create it.",
    }
    local groups = {
        {
            title = "Registry",
            fields = {
                registryStatus = {
                    displayName = "Registry",
                    editable = false,
                },
            },
            fieldOrder = { "registryStatus" },
        },
    }

    return data, groups
end

local function attachWindow(window)
    local holder = require("ui.windows").windows["decalRegistryEditor"]
    local parent = holder and holder.parent

    if parent then
        parent:addChild(window)
    else
        ui.root:addChild(window)
    end
end

local function syncFromForm(state, formFields)
    if not formFields then
        return false
    end

    local data = form.getFormData(formFields)
    local entries = state.document.entries
    local entry = entries[state.selectedDecal]

    if entry then
        if data.dpath ~= nil then
            entry.path = data.dpath
        end

        local attribute = entry.attributes[state.selectedAttribute]

        if attribute then
            if data.attrName ~= nil then
                attribute.name = data.attrName
            end

            for index, param in ipairs(attribute.params) do
                local key = data["paramKey" .. index]
                local value = data["paramValue" .. index]

                if key ~= nil then
                    param.key = key
                end

                if value ~= nil then
                    param.value = value
                end
            end
        end
    end

    local newDecal = data.decalSel

    if type(newDecal) == "number" and newDecal ~= state.selectedDecal then
        state.selectedDecal = clampIndex(newDecal, #entries)
        local newEntry = entries[state.selectedDecal]
        state.selectedAttribute = newEntry and #newEntry.attributes > 0 and 1 or 0
        return true
    end

    local attributes = entry and entry.attributes or {}
    local newAttribute = data.attrSel

    if type(newAttribute) == "number" and newAttribute ~= state.selectedAttribute then
        state.selectedAttribute = clampIndex(newAttribute, #attributes)
        return true
    end

    return false
end

local function rebuildWindow(state)
    closeWindow()
    createWindow(state)
end

addDecal = function(state, formFields)
    syncFromForm(state, formFields)
    table.insert(state.document.entries, registry.newEntry())
    state.selectedDecal = #state.document.entries
    state.selectedAttribute = 0
    rebuildWindow(state)
end

deleteDecal = function(state, formFields)
    syncFromForm(state, formFields)

    local entries = state.document.entries
    local index = state.selectedDecal

    if not entries[index] then
        return
    end

    table.remove(entries, index)
    state.selectedDecal = clampIndex(index, #entries)
    ensureSelection(state)
    rebuildWindow(state)
end

addAttribute = function(state, formFields)
    syncFromForm(state, formFields)

    local entry = state.document.entries[state.selectedDecal]

    if not entry then
        notify("Add or select a decal first.")
        return
    end

    local name = trim(state.newAttribute)

    if name == "" then
        notify("Choose an attribute template first.")
        return
    end

    local attribute = { name = name, params = {} }
    local template = templateByName[name]

    if template then
        for _, paramName in ipairs(template.params) do
            table.insert(attribute.params, { key = paramName, value = "" })
        end
    end

    table.insert(entry.attributes, attribute)
    state.selectedAttribute = #entry.attributes
    rebuildWindow(state)
end

deleteAttribute = function(state, formFields)
    syncFromForm(state, formFields)

    local entry = state.document.entries[state.selectedDecal]

    if not entry then
        return
    end

    local attributes = entry.attributes
    local index = state.selectedAttribute

    if not attributes[index] then
        return
    end

    table.remove(attributes, index)
    state.selectedAttribute = clampIndex(index, #attributes)
    rebuildWindow(state)
end

addParameter = function(state, formFields)
    syncFromForm(state, formFields)

    local entry = state.document.entries[state.selectedDecal]
    local attribute = entry and entry.attributes[state.selectedAttribute]

    if not attribute then
        notify("Select an attribute before adding a parameter.")
        return
    end

    table.insert(attribute.params, { key = "", value = "" })
    rebuildWindow(state)
end

applyRegistry = function(state, formFields)
    syncFromForm(state, formFields)

    local ok, errorMessage = registry.save(state.path, state.document)

    if not ok then
        notify("Failed to write DecalRegistry.xml: " .. tostring(errorMessage))
        return
    end

    local saved = registry.load(state.path)

    if saved then
        state.document = registry.applyTemplateDefaults(saved)
    end

    ensureSelection(state)
    notify(string.format("Applied DecalRegistry.xml (%d decals). Restart Celeste to load the changes.", #state.document.entries))
    rebuildWindow(state)
end

local function createRegistry(state)
    if state.exists then
        return
    end

    local ok, errorMessage = registry.save(state.path, state.document)

    if not ok then
        notify("Failed to create DecalRegistry.xml: " .. tostring(errorMessage))
        return
    end

    state.exists = true
    notify("Created DecalRegistry.xml. Add decals and use Apply Registry to save changes.")
    rebuildWindow(state)
end

local function buildAttributeDropdown(state)
    local items = {}
    local selectedIndex = 1

    for index, template in ipairs(registry.Templates) do
        table.insert(items, {
            text = string.format("%s  (%s)", template.name, template.dependency),
            data = template.name,
        })

        if template.name == state.newAttribute then
            selectedIndex = index
        end
    end

    local dropdown = dropdowns.fromList(function(_, selectedName)
        if selectedName and templateByName[selectedName] then
            state.newAttribute = selectedName
        end
    end, items, { initialItem = selectedIndex })

    if dropdown.list then
        dropdown.list._cwcDecalRegistryMaxHeight = MAX_ATTRIBUTE_DROPDOWN_HEIGHT
    end

    local selectedTemplate = registry.Templates[selectedIndex]

    if selectedTemplate then
        dropdown:setText(selectedTemplate.name)
    end

    return dropdown
end

closeWindow = function()
    if activeWindow and activeWindow.parent then
        activeWindow:removeSelf()
    end

    activeWindow = nil
    activeState = nil
end

createWindow = function(state)
    local data, groups

    if state.exists then
        data, groups = buildFormData(state)
    else
        data, groups = buildMissingFormData()
    end

    local buttons

    if not state.exists then
        buttons = {
            {
                text = "Create Registry",
                callback = function()
                    createRegistry(state)
                end,
            },
            {
                text = "Close",
                callback = function()
                    closeWindow()
                end,
            },
        }
    else
        buttons = {
        {
            text = "Add Attr",
            enabled = function()
                return state.selectedDecal > 0
            end,
            callback = function(formFields)
                addAttribute(state, formFields)
            end,
        },
        {
            text = "Del Attr",
            enabled = function()
                return state.selectedAttribute > 0
            end,
            callback = function(formFields)
                deleteAttribute(state, formFields)
            end,
        },
        {
            text = "Add Param",
            enabled = function()
                return state.selectedAttribute > 0
            end,
            callback = function(formFields)
                addParameter(state, formFields)
            end,
        },
        {
            text = "Apply Registry",
            callback = function(formFields)
                applyRegistry(state, formFields)
            end,
        },
        }
    end

    local options = {
        columns = 4,
        ignoreUnordered = true,
        groups = groups,
        formFieldChanged = function(formFields)
            if activeState ~= state then
                return
            end

            if syncFromForm(state, formFields) then
                scheduleRebuild(state)
            end
        end,
    }

    local body, formFields = form.getFormBody(data, options)
    local buttonRow, buttonElements = form.getFormButtonRow(buttons, formFields, options)

    if state.exists then
        table.insert(buttonRow.children, 1, buildAttributeDropdown(state))
    end

    form.addTabFocusing(formFields, buttonElements, options)

    local scrollableBody = uiElements.scrollbox(body)
    buttonRow:with(uiUtils.bottombound):with(uiUtils.fillWidth)
    scrollableBody:hook({
        calcWidth = function(orig, element)
            return element.inner.width
        end,
    }):with(uiUtils.fillHeight(true))

    local formElement = uiElements.column({ scrollableBody, buttonRow }):with(uiUtils.fillHeight(true))
    local window = uiElements.window(WINDOW_TITLE, formElement):with({
        x = windowX,
        y = windowY,
    })

    window:hook({
        update = function(orig, self, dt)
            orig(self, dt)

            windowX = self.x
            windowY = self.y
        end,
    })

    attachWindow(window)
    widgetUtils.addWindowCloseButton(window, closeWindow)
    widgetUtils.consumeKeyboardEvents(window)
    form.prepareScrollableWindow(window, MAX_HEIGHT)

    activeWindow = window
    activeState = state

    return window
end

scheduleRebuild = function(state)
    if rebuildScheduled then
        return
    end

    rebuildScheduled = true

    ui.runLate(function()
        rebuildScheduled = false

        if activeState == state and activeWindow then
            rebuildWindow(state)
        end
    end)
end

function editor.getWindow()
    return group
end

function editor.open()
    closeWindow()

    local path, pathError = resolveRegistryPath()

    if not path then
        notify(pathError or "Open a map in a mod first.")
        return
    end

    local file = io.open(path, "rb")
    local document

    if file then
        local text = file:read("*a")
        file:close()

        local ok, parsed = pcall(registry.parse, text)

        if not ok then
            notify("Failed to read DecalRegistry.xml: " .. tostring(parsed))
            return
        end

        document = registry.applyTemplateDefaults(parsed)
    else
        document = registry.newDocument()
    end

    local state = {
        path = path,
        exists = file ~= nil,
        document = document,
        selectedDecal = 0,
        selectedAttribute = 0,
        newAttribute = registry.Templates[1] and registry.Templates[1].name or "animation",
    }

    ensureSelection(state)
    createWindow(state)
end

return editor
