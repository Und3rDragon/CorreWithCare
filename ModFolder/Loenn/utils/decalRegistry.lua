local registry = {}

registry.FileName = "DecalRegistry.xml"

-- Known DecalRegistry attribute templates and their suggested parameters.
registry.Templates = {
    { name = "animation", group = "Everest", params = { "frames" } },
    { name = "animationSpeed", group = "Everest", params = { "value" } },
    { name = "banner", group = "Everest", params = { "speed", "amplitude", "sliceSize", "sliceSinIncrement", "easeDown", "offset", "onlyIfWindy" } },
    { name = "floaty", group = "Everest", params = {} },
    { name = "smoke", group = "Everest", params = { "offsetX", "offsetY", "inbg" } },
    { name = "parallax", group = "Everest", params = { "amount" } },
    { name = "sound", group = "Everest", params = { "event" } },
    { name = "bloom", group = "Everest", params = { "offsetX", "offsetY", "alpha", "radius" } },
    { name = "light", group = "Everest", params = { "offsetX", "offsetY", "color", "alpha", "startFade", "endFade" } },
    { name = "lightOcclude", group = "Everest", params = { "x", "y", "width", "height", "alpha" } },
    { name = "overlay", group = "Everest", params = {} },
    { name = "scale", group = "Everest", params = { "multiplyX", "multiplyY" } },
    { name = "randomizeFrame", group = "Everest", params = {} },
    { name = "coreSwap", group = "Everest", params = { "coldPath", "hotPath" } },
    { name = "flagSwap", group = "Everest", params = { "flag", "offPath", "onPath" } },
    { name = "mirror", group = "Everest", params = { "keepOffsetsClose" } },
    { name = "staticMover", group = "Everest", params = { "x", "y", "width", "height" } },
    { name = "scared", group = "Everest", params = { "hideRange", "showRange", "hideFrames", "showFrames", "idleFrames", "hiddenFrames" } },
    { name = "solid", group = "Everest", params = { "x", "y", "width", "height", "index", "blockWaterfalls", "safe" } },
    { name = "depth", group = "Everest", params = { "value" } },

    { name = "adamsaddons.rotate", group = "Adam's Add-Ons", params = { "speed", "addX", "addY", "addWind" } },
    { name = "adamsaddons.oscillate", group = "Adam's Add-Ons", params = { "speed", "offset", "backPath" } },
    { name = "adamsaddons.aim", group = "Adam's Add-Ons", params = { "theo" } },
    { name = "adamsaddons.pendulum", group = "Adam's Add-Ons", params = { "speed", "offset", "angle" } },
    { name = "adamsaddons.shake", group = "Adam's Add-Ons", params = { "delay", "height", "width" } },
    { name = "adamsaddons.move", group = "Adam's Add-Ons", params = { "amount", "width", "height", "locked" } },
    { name = "adamsaddons.randomize", group = "Adam's Add-Ons", params = { "frame", "flipX", "flipY", "rotations", "colors", "shrink", "chance" } },
    { name = "adamsaddons.fade", group = "Adam's Add-Ons", params = { "alphaFrom", "alphaTo", "randomize", "speed", "offset" } },
    { name = "adamsaddons.wobble", group = "Adam's Add-Ons", params = { "width", "height", "speed", "offset", "randomize" } },
    { name = "adamsaddons.depthChange", group = "Adam's Add-Ons", params = { "depthFrom", "depthTo", "speed", "relativeX" } },
    { name = "adamsaddons.playerAttach", group = "Adam's Add-Ons", params = { "offsetX", "offsetY", "facing", "hairOffset", "copyScale", "flag", "preSpawn" } },
    { name = "adamsaddons.cameraAttach", group = "Adam's Add-Ons", params = { "offsetX", "offsetY", "flag", "preSpawn" } },
    { name = "adamsaddons.debris", group = "Adam's Add-Ons", params = { "path", "sound", "fromPlayer", "fromBadeline" } },
    { name = "adamsaddons.global", group = "Adam's Add-Ons", params = { "transitionUpdate", "frozenUpdate", "pauseUpdate" } },
    { name = "adamsaddons.animateOnFlag", group = "Adam's Add-Ons", params = { "flag", "singleFrame" } },
    { name = "adamsaddons.mouseAttach", group = "Adam's Add-Ons", params = { "offsetX", "offsetY", "flag" } },

    { name = "frosthelper.rainbow", group = "Other Mods", params = {} },
    { name = "jungleHelper_rainbow", group = "Other Mods", params = {} },
    { name = "XaphanHelper_flagsHide", group = "Other Mods", params = { "flags", "room", "inverted" } },
    { name = "koseihelper.kill", group = "Other Mods", params = { "offsetX", "offsetY", "width", "height" } },
    { name = "koseihelper.moving", group = "Other Mods", params = { "xSpeed", "ySpeed", "moveWithWind", "collideWithSolids", "width", "height", "offsetX", "offsetY" } },
    { name = "koseihelper.trail", group = "Other Mods", params = { "color", "duration", "spawnInterval" } },
}

for _, template in ipairs(registry.Templates) do
    if template.group == "Everest" then
        template.dependency = "Everest"
    elseif template.group == "Adam's Add-Ons" then
        template.dependency = "AdamsAddons"
    elseif template.name == "frosthelper.rainbow" then
        template.dependency = "FrostHelper"
    elseif template.name == "jungleHelper_rainbow" then
        template.dependency = "JungleHelper"
    elseif string.match(template.name, "^XaphanHelper_") then
        template.dependency = "XaphanHelper"
    elseif string.match(template.name, "^koseihelper%.") then
        template.dependency = "KoseiHelper"
    else
        template.dependency = "Unknown"
    end
end

registry.TemplateByName = {}

for _, template in ipairs(registry.Templates) do
    registry.TemplateByName[template.name] = template
end

local dependencyPrefixes = {
    { "adamsaddons.", "AdamsAddons" },
    { "koseihelper.", "KoseiHelper" },
    { "frosthelper.", "FrostHelper" },
    { "jungleHelper_", "JungleHelper" },
    { "XaphanHelper_", "XaphanHelper" },
    { "sorbetHelper_", "SorbetHelper" },
    { "chronia.", "ChroniaHelper" },
}

local function dependencyForAttributeName(name)
    local template = registry.TemplateByName[name]

    if template and template.dependency and template.dependency ~= "Everest" then
        return template.dependency
    end

    for _, entry in ipairs(dependencyPrefixes) do
        if string.sub(name, 1, #entry[1]) == entry[1] then
            return entry[2]
        end
    end
end

-- Helper dependencies required by the attributes used in a registry document.
function registry.collectHelperDependencies(document)
    local found = {}

    for _, entry in ipairs(document.entries or {}) do
        for _, attribute in ipairs(entry.attributes or {}) do
            local dependency = dependencyForAttributeName(attribute.name)

            if dependency then
                found[dependency] = true
            end
        end
    end

    local dependencies = {}

    for name in pairs(found) do
        table.insert(dependencies, name)
    end

    table.sort(dependencies)
    return dependencies
end

local function trim(value)
    return string.match(value or "", "^%s*(.-)%s*$")
end

local function escapeXml(value)
    value = tostring(value or "")
    value = value:gsub("&", "&amp;")
    value = value:gsub("<", "&lt;")
    value = value:gsub(">", "&gt;")
    value = value:gsub('"', "&quot;")
    value = value:gsub("'", "&apos;")
    return value
end

local function unescapeXml(value)
    value = tostring(value or "")
    value = value:gsub("&quot;", '"')
    value = value:gsub("&apos;", "'")
    value = value:gsub("&lt;", "<")
    value = value:gsub("&gt;", ">")
    value = value:gsub("&amp;", "&")
    return value
end

local function splitLines(text)
    text = tostring(text or "")
    text = text:gsub("\r\n", "\n"):gsub("\r", "\n")
    local lines = {}
    local start = 1

    while true do
        local position = string.find(text, "\n", start, true)

        if not position then
            table.insert(lines, string.sub(text, start))
            break
        end

        table.insert(lines, string.sub(text, start, position - 1))
        start = position + 1
    end

    while #lines > 0 and trim(lines[#lines]) == "" do
        table.remove(lines)
    end

    return lines
end

local ATTRIBUTE_PATTERN = '([%a_][%w_:.%-]*)%s*=%s*"([^"]*)"'

local function readAttribute(line, name)
    for key, value in string.gmatch(line, ATTRIBUTE_PATTERN) do
        if key == name then
            return unescapeXml(value)
        end
    end

    return ""
end

local function parseAttribute(line)
    local attribute = { name = "", params = {}, unknown = {} }
    local trimmed = trim(line)
    local name = string.match(trimmed, "^<%s*([^%s/>]+)")

    if not name then
        table.insert(attribute.unknown, line)
        return attribute
    end

    attribute.name = name

    for key, value in string.gmatch(trimmed, ATTRIBUTE_PATTERN) do
        table.insert(attribute.params, { key = key, value = unescapeXml(value) })
    end

    return attribute
end

local function extractTags(line)
    local tags = {}
    local position = 1

    while true do
        local tagStart = string.find(line, "<", position, true)

        if not tagStart then
            break
        end

        local quote
        local index = tagStart + 1
        local tagEnd

        while index <= #line do
            local character = string.sub(line, index, index)

            if quote then
                if character == quote then
                    quote = nil
                end

            elseif character == '"' or character == "'" then
                quote = character

            elseif character == ">" then
                tagEnd = index
                break
            end

            index = index + 1
        end

        if not tagEnd then
            break
        end

        local tag = string.sub(line, tagStart, tagEnd)

        if not string.match(tag, "^<%s*/") then
            table.insert(tags, tag)
        end

        position = tagEnd + 1
    end

    return tags
end

local function buildAttribute(attribute)
    local parts = {}

    for _, param in ipairs(attribute.params or {}) do
        if param.key and param.key ~= "" and param.value and param.value ~= "" then
            table.insert(parts, string.format('%s="%s"', param.key, escapeXml(param.value)))
        end
    end

    if #parts == 0 then
        return "<" .. (attribute.name or "") .. "/>"
    end

    return "<" .. (attribute.name or "") .. " " .. table.concat(parts, " ") .. "/>"
end

function registry.newDocument()
    return { header = {}, entries = {}, trailing = {}, footer = {} }
end

function registry.newEntry()
    return { path = "", leading = {}, attributes = {}, unknown = {} }
end

-- Ensure every known attribute exposes all of its template parameters, blank by default.
function registry.applyTemplateDefaults(document)
    for _, entry in ipairs(document.entries or {}) do
        for _, attribute in ipairs(entry.attributes or {}) do
            local template = registry.TemplateByName[attribute.name]

            if template then
                attribute.params = attribute.params or {}
                local present = {}

                for _, param in ipairs(attribute.params) do
                    if param.key then
                        present[param.key] = true
                    end
                end

                for _, paramName in ipairs(template.params) do
                    if not present[paramName] then
                        table.insert(attribute.params, { key = paramName, value = "" })
                    end
                end
            end
        end
    end

    return document
end

-- Parse DecalRegistry.xml while keeping comments and unknown lines for writing back.
function registry.parse(text)
    local document = registry.newDocument()

    if type(text) ~= "string" then
        return document
    end

    if string.sub(text, 1, 3) == "\239\187\191" then
        text = string.sub(text, 4)
    end

    local lines = splitLines(text)
    local startIndex

    for index, line in ipairs(lines) do
        if string.match(line, "^%s*<decals") then
            startIndex = index
            break
        end
    end

    if not startIndex then
        document.header = lines
        return document
    end

    for index = 1, startIndex - 1 do
        table.insert(document.header, lines[index])
    end

    local endIndex = #lines

    for index = #lines, startIndex + 1, -1 do
        if string.match(lines[index], "^%s*</decals") then
            endIndex = index
            break
        end
    end

    for index = endIndex + 1, #lines do
        table.insert(document.footer, lines[index])
    end

    local current
    local pendingLeading = {}
    local commentTarget
    local inComment = false

    local function handleComment(line, insideDecal)
        if not commentTarget then
            if insideDecal then
                commentTarget = current.unknown
            else
                commentTarget = pendingLeading
            end
        end

        table.insert(commentTarget, line)

        if string.find(line, "-->", 1, true) then
            commentTarget = nil
            inComment = false
        end
    end

    for index = startIndex + 1, endIndex - 1 do
        local line = lines[index]
        local trimmed = trim(line)

        if inComment then
            handleComment(line, commentTarget == (current and current.unknown))

        else
            if string.match(trimmed, "^<decal ") or trimmed == "<decal>" then
                local entry = {
                    path = readAttribute(trimmed, "path"),
                    leading = pendingLeading,
                    attributes = {},
                    unknown = {},
                }
                pendingLeading = {}
                table.insert(document.entries, entry)

                if string.match(trimmed, "/%s*>$") then
                    current = nil
                else
                    current = entry
                end

            elseif string.match(trimmed, "^</decal") then
                current = nil

            elseif string.sub(trimmed, 1, 4) == "<!--" then
                commentTarget = nil
                if not string.find(line, "-->", 1, true) then
                    inComment = true
                end
                handleComment(line, current ~= nil)

            elseif current == nil then
                table.insert(pendingLeading, line)

            elseif string.sub(trimmed, 1, 1) == "<" then
                local foundTag = false

                for _, tag in ipairs(extractTags(line)) do
                    foundTag = true
                    table.insert(current.attributes, parseAttribute(tag))
                end

                if not foundTag then
                    table.insert(current.unknown, line)
                end

            elseif trimmed ~= "" then
                table.insert(current.unknown, line)
            end
        end
    end

    document.trailing = pendingLeading

    return document
end

function registry.build(document)
    local output = {}

    for _, line in ipairs(document.header or {}) do
        table.insert(output, line)
    end

    table.insert(output, "<decals>")

    for _, entry in ipairs(document.entries or {}) do
        for _, line in ipairs(entry.leading or {}) do
            table.insert(output, line)
        end

        table.insert(output, string.format('    <decal path="%s">', escapeXml(entry.path)))

        for _, attribute in ipairs(entry.attributes or {}) do
            if attribute.name and attribute.name ~= "" then
                table.insert(output, "        " .. buildAttribute(attribute))
            end
        end

        for _, line in ipairs(entry.unknown or {}) do
            table.insert(output, line)
        end

        table.insert(output, "    </decal>")
    end

    for _, line in ipairs(document.trailing or {}) do
        table.insert(output, line)
    end

    table.insert(output, "</decals>")

    for _, line in ipairs(document.footer or {}) do
        table.insert(output, line)
    end

    return table.concat(output, "\n") .. "\n"
end

function registry.load(path)
    local file, errorMessage = io.open(path, "rb")

    if not file then
        return nil, errorMessage
    end

    local text = file:read("*a")
    file:close()

    return registry.parse(text)
end

function registry.save(path, document)
    local file, errorMessage = io.open(path, "wb")

    if not file then
        return false, errorMessage
    end

    local ok, writeError = file:write(registry.build(document))
    file:close()

    if not ok then
        return false, writeError
    end

    return true
end

return registry
