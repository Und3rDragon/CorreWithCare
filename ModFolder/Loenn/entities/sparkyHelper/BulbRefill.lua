local sparkRefill = {
    name = "SparkyHelper/BulbRefill",
    placements = {
        {
            name = "BulbRefill",
            data = {
                sprite = "SparkyHelper_BulbRefill",
                spriteColor = "ffffff",
                outlineColor = "000000",
                outlineWidth = 1,
                bloomAlpha = 0.8,
                bloomRadius = 16,
                waveFrequency = 0.6,
                waveRadius = 2,
                waveMode = "Vertical",
                depth = -100,
                respawnTime = 2.5,
                onlyOnce = false,
                -- bulbDashes = 1,
                -- particleShatterColor1 = "d3ffd4",
                -- particleShatterColor2 = "d3ffd4",
                -- particleRegenColor1 = "a5fff7",
                -- particleRegenColor2 = "a5fff7",
                -- particleGlowColor1 = "a5fff7",
                -- particleGlowColor2 = "a5fff7",
                -- touchSound = "",
                -- respawnSound = ""
            }
        }
    },
    fieldInformation = {
        sprite = {
            fieldType = "string",
            allowEmpty = false
        },
        spriteColor = {
            fieldType = "color",
            allowXNAColors = true,
            useAlpha = true,
            allowEmpty = false
        },
        outlineColor = {
            fieldType = "color",
            allowXNAColors = true,
            useAlpha = true,
            allowEmpty = false
        },
        outlineWidth = {
            fieldType = "integer",
            allowEmpty = false,
            minimumValue = 0
        },
        bloomAlpha = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        bloomRadius = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveFrequency = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveRadius = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0
        },
        waveMode = {
            fieldType = "string",
            allowEmpty = false,
            editable = false,
            options = {
                "None",
                "Vertical",
                "Horizontal",
                "ForwardSlash",
                "BackSlash",
                "Clockwise",
                "CounterClockwise"
            }
        },
        depth = {
            fieldType = "integer",
            allowEmpty = false
        },
        respawnTime = {
            fieldType = "number",
            allowEmpty = false,
            minimumValue = 0.0167
        }
    },
    fieldOrder = {
        "x",
        "y",
        "sprite",
        "spriteColor",
        "respawnTime",
        "onlyOnce",
        "outlineColor",
        "outlineWidth",
        "bloomAlpha",
        "bloomRadius",
        "waveFrequency",
        "waveRadius",
        "waveMode",
        "depth"
    },
    texture = function(room, entity)
        return "SparkyHelper/BulbRefill/idle00"
    end,
    depth = function(room, entity)
        return entity.depth
    end
}

return sparkRefill
