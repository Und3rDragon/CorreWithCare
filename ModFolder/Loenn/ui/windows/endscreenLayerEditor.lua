local ui = require("ui")
local uiElements = require("ui.elements")
local form = require("ui.forms.form")
local widgetUtils = require("ui.widgets.utils")

-- 结算画面图层编辑器
-- 用 Loenn 自己的表单窗口渲染：每个图层是一组字段，底部按钮做增删与调序
-- An editor surface copying from Loenn's original editor codes

local editor = {}

local WINDOW_TITLE = "Endscreen Layers"
local MAX_HEIGHT = 620

local group = uiElements.group({})

local activeWindow
local windowX, windowY = 200, 120

local propertyFields = {
    { key = "type", name = "Type", fieldType = "integer", options = { ["Image"] = 0, ["UI"] = 1 }, editable = false },
    { key = "img", name = "Image" },
    { key = "posX", name = "X" },
    { key = "posY", name = "Y" },
    { key = "scrollX", name = "Scroll X" },
    { key = "scrollY", name = "Scroll Y" },
    { key = "fps", name = "Frame Rate" },
    { key = "alpha", name = "Alpha" },
    { key = "scale", name = "Scale" },
    { key = "speedX", name = "Speed X" },
    { key = "speedY", name = "Speed Y" },
    { key = "loop", name = "Loop" },
}

-- 建一个默认图层。
local function defaultLayer()
    return {
        type = 0,
        img = "",
        posX = 0,
        posY = 0,
        scrollX = 0,
        scrollY = 0,
        fps = 6,
        alpha = 1,
        scale = 1,
        speedX = 0,
        speedY = 0,
        loop = true,
    }
end

-- 转数字，失败时回退默认值。
local function toNumber(value, defaultValue)
    local number = tonumber(value)

    if number == nil then
        return defaultValue
    end

    return number
end

-- 数字转字符串，整数不带小数点。
local function formatNumber(value)
    if value == nil then
        return "0"
    end

    if math.floor(value) == value then
        return tostring(math.floor(value))
    end

    return tostring(value)
end

-- 解析 "x,y" 形式的值。
local function parseVector(value)
    local x, y = string.match(value or "", "^%s*([^,]+)%s*,%s*([^,]+)%s*$")

    return toNumber(x, 0), toNumber(y, 0)
end

-- 解析控制器字段的字符串
-- 解析控制器字段的字符串（格式与 C# 侧一致）。
local function parseLayers(raw)
    local layers = {}

    for chunk in string.gmatch(raw or "", "([^|]+)") do
        local layer = defaultLayer()

        for pair in string.gmatch(chunk, "([^;]+)") do
            local key, value = string.match(pair, "^%s*([%w_]+)%s*=%s*(.-)%s*$")

            if key then
                if key == "img" then
                    layer.img = value
                elseif key == "type" then
                    layer.type = value == "ui" and 1 or 0
                elseif key == "pos" then
                    layer.posX, layer.posY = parseVector(value)
                elseif key == "scroll" then
                    layer.scrollX, layer.scrollY = parseVector(value)
                elseif key == "speed" then
                    layer.speedX, layer.speedY = parseVector(value)
                elseif key == "fps" then
                    layer.fps = toNumber(value, 6)
                elseif key == "alpha" then
                    layer.alpha = toNumber(value, 1)
                elseif key == "scale" then
                    layer.scale = toNumber(value, 1)
                elseif key == "loop" then
                    layer.loop = value ~= "false" and value ~= "0"
                end
            end
        end

        table.insert(layers, layer)
    end

    return layers
end

-- 拼回控制器字段的字符串（默认值不写，保持可读）
-- 拼回控制器字段的字符串，默认值不写以保持可读。
local function serializeLayers(layers)
    local chunks = {}

    for _, layer in ipairs(layers) do
        local parts = {}

        if layer.type == 1 then
            table.insert(parts, "type=ui")
        end

        if layer.img ~= "" then
            table.insert(parts, "img=" .. layer.img)
        end

        table.insert(parts, "pos=" .. formatNumber(layer.posX) .. "," .. formatNumber(layer.posY))
        table.insert(parts, "scroll=" .. formatNumber(layer.scrollX) .. "," .. formatNumber(layer.scrollY))

        if layer.fps ~= 6 then
            table.insert(parts, "fps=" .. formatNumber(layer.fps))
        end

        if layer.alpha ~= 1 then
            table.insert(parts, "alpha=" .. formatNumber(layer.alpha))
        end

        if layer.scale ~= 1 then
            table.insert(parts, "scale=" .. formatNumber(layer.scale))
        end

        if layer.speedX ~= 0 or layer.speedY ~= 0 then
            table.insert(parts, "speed=" .. formatNumber(layer.speedX) .. "," .. formatNumber(layer.speedY))
        end

        if not layer.loop then
            table.insert(parts, "loop=false")
        end

        table.insert(chunks, table.concat(parts, ";"))
    end

    return table.concat(chunks, "|")
end

-- 列表里显示的图层名。
local function layerName(layer)
    return layer.img ~= "" and layer.img or "(no image)"
end

-- 把图层列表摊成表单数据与分组（来源：Lönn 表单 groups 用法）。
local function buildFormData(state)
    local data = {}
    local groups = {}

    local selectOptions = {}

    for index, layer in ipairs(state.layers) do
        selectOptions[string.format("%02d", index) .. ". " .. layerName(layer)] = index
    end

    if #state.layers == 0 then
        selectOptions["(no layers)"] = 0
    end

    data.lsel = #state.layers > 0 and state.selected or 0

    table.insert(groups, {
        title = "Layer List",
        fields = {
            lsel = {
                fieldType = "integer",
                displayName = "Edit Layer",
                options = selectOptions,
                editable = false,
            },
        },
        fieldOrder = { "lsel" },
    })

    for index, layer in ipairs(state.layers) do
        local prefix = "l" .. index .. "_"
        local fields = {}
        local fieldOrder = {}

        for _, definition in ipairs(propertyFields) do
            local name = prefix .. definition.key

            data[name] = layer[definition.key]
            fields[name] = {
                fieldType = definition.fieldType,
                displayName = definition.name,
                options = definition.options,
                editable = definition.editable,
            }

            table.insert(fieldOrder, name)
        end

        table.insert(groups, {
            title = "Layer " .. index .. ": " .. layerName(layer),
            fields = fields,
            fieldOrder = fieldOrder,
        })
    end

    return data, groups
end

-- 把窗口挂到 Lönn 的 UI 上（来源：Lönn 原版窗口写法）。
local function attachWindow(window)
    local holder = require("ui.windows").windows["endscreenLayerEditor"]
    local parent = holder and holder.parent

    if parent then
        parent:addChild(window)
    else
        ui.root:addChild(window)
    end
end

-- 关闭并清空当前窗口。
local function closeWindow()
    if activeWindow and activeWindow.parent then
        activeWindow:removeSelf()
    end

    activeWindow = nil
end

local createWindow

-- 建窗口：按钮、表单与位置记忆（来源：Lönn selection_context_window 的写法）。
createWindow = function(state)
    local data, groups = buildFormData(state)

    -- 增删或调序后先写回实体属性，再重建窗口。
    local function rebuild()
        state.onChange(serializeLayers(state.layers))
        closeWindow()
        createWindow(state)
    end

    local buttons = {
        {
            text = "Add Layer",
            callback = function()
                table.insert(state.layers, defaultLayer())
                state.selected = #state.layers
                rebuild()
            end,
        },
        {
            text = "Delete Layer",
            enabled = function()
                return #state.layers > 0
            end,
            callback = function()
                if #state.layers == 0 then
                    return
                end

                local index = math.max(1, math.min(state.selected or 1, #state.layers))

                table.remove(state.layers, index)
                state.selected = math.max(1, math.min(index, #state.layers))
                rebuild()
            end,
        },
        {
            text = "Move Up",
            enabled = function()
                return state.selected > 1
            end,
            callback = function()
                local index = state.selected

                if index > 1 then
                    state.layers[index], state.layers[index - 1] = state.layers[index - 1], state.layers[index]
                    state.selected = index - 1
                    rebuild()
                end
            end,
        },
        {
            text = "Move Down",
            enabled = function()
                return state.selected < #state.layers
            end,
            callback = function()
                local index = state.selected

                if index < #state.layers then
                    state.layers[index], state.layers[index + 1] = state.layers[index + 1], state.layers[index]
                    state.selected = index + 1
                    rebuild()
                end
            end,
        },
        {
            text = "Close",
            callback = function()
                closeWindow()
            end,
        },
    }

    local options = {
        columns = 4,
        ignoreUnordered = true,
        groups = groups,
        formFieldChanged = function(formFields)
            local newData = form.getFormData(formFields)

            local selected = newData.lsel

            if type(selected) == "number" then
                state.selected = selected
            end

            for index, layer in ipairs(state.layers) do
                local prefix = "l" .. index .. "_"

                for _, definition in ipairs(propertyFields) do
                    local newValue = newData[prefix .. definition.key]

                    if newValue ~= nil then
                        layer[definition.key] = newValue
                    end
                end
            end

            state.onChange(serializeLayers(state.layers))
        end,
    }

    local formElement = form.getForm(buttons, data, options)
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

    return window
end

-- 窗口注册入口，Lönn 用它取挂载分组。
function editor.getWindow()
    return group
end

-- 打开编辑器窗口，解析现有图层串。
function editor.open(value, onChange)
    closeWindow()

    local layers = parseLayers(value)

    createWindow({
        layers = layers,
        selected = 1,
        onChange = onChange,
    })
end

return editor
