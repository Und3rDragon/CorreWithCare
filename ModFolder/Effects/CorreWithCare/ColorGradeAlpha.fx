//#include "Common.fxh"

#define DECLARE_TEXTURE(Name, index) \
    texture Name: register(t##index); \
    sampler Name##Sampler: register(s##index)

#define SAMPLE_TEXTURE(Name, texCoord) tex2D(Name##Sampler, texCoord)

#define PS_3_SHADER_COMPILER ps_3_0
#define PS_2_SHADER_COMPILER ps_2_0

#define SV_TARGET0 COLOR0

// Color grade for a premultiplied render target: undo the premultiplication
// before looking up the grade, then apply the original alpha again.
DECLARE_TEXTURE(text, 0);
DECLARE_TEXTURE(gradeFrom, 1)
{
    AddressU = Clamp;
    AddressV = Clamp;
};
DECLARE_TEXTURE(gradeTo, 2)
{
    AddressU = Clamp;
    AddressV = Clamp;
};
float percent;

float4 PS_ColorGradeAlpha(float4 inPosition : SV_Position, float4 inColor : COLOR0, float2 uv : TEXCOORD0) : SV_TARGET0
{
    float4 color = SAMPLE_TEXTURE(text, uv) * inColor;
    float alpha = max(color.a, 0.00001);
    float3 straight = saturate(color.rgb / alpha);

    float size = 16.0;
    float sqrd = size * size;
    float offX = straight.x * (1.0 / sqrd) * (size - 1.0) + (1.0 / sqrd) * 0.5;
    float offY = straight.y + (1.0 / size) * 0.5;
    float zSlice0 = min(floor(straight.z * size), size - 1.0);
    float zSlice1 = min(zSlice0 + 1.0, size - 1.0);

    float2 index0 = float2(offX + zSlice0 / size, offY);
    float2 index1 = float2(offX + zSlice1 / size, offY);
    float3 from0 = SAMPLE_TEXTURE(gradeFrom, index0).xyz;
    float3 from1 = SAMPLE_TEXTURE(gradeFrom, index1).xyz;
    float3 to0 = SAMPLE_TEXTURE(gradeTo, index0).xyz;
    float3 to1 = SAMPLE_TEXTURE(gradeTo, index1).xyz;

    float zOffset = fmod(straight.z * size, 1.0);
    float3 from = lerp(from0, from1, zOffset);
    float3 to = lerp(to0, to1, zOffset);

    return float4(lerp(from, to, percent) * color.a, color.a);
}

float4 PS_ColorGradeAlpha_Single(float4 inPosition : SV_Position, float4 inColor : COLOR0, float2 uv : TEXCOORD0) : SV_TARGET0
{
    float4 color = SAMPLE_TEXTURE(text, uv) * inColor;
    float alpha = max(color.a, 0.00001);
    float3 straight = saturate(color.rgb / alpha);

    float size = 16.0;
    float sqrd = size * size;
    float offX = straight.x * (1.0 / sqrd) * (size - 1.0) + (1.0 / sqrd) * 0.5;
    float offY = straight.y + (1.0 / size) * 0.5;
    float zSlice0 = min(floor(straight.z * size), size - 1.0);
    float zSlice1 = min(zSlice0 + 1.0, size - 1.0);

    float3 sample0 = SAMPLE_TEXTURE(gradeFrom, float2(offX + zSlice0 / size, offY)).xyz;
    float3 sample1 = SAMPLE_TEXTURE(gradeFrom, float2(offX + zSlice1 / size, offY)).xyz;

    return float4(lerp(sample0, sample1, fmod(straight.z * size, 1.0)) * color.a, color.a);
}

technique ColorGradeAlpha
{
    pass
    {
        PixelShader = compile PS_2_SHADER_COMPILER PS_ColorGradeAlpha();
    }
}

technique ColorGradeAlphaSingle
{
    pass
    {
        PixelShader = compile PS_2_SHADER_COMPILER PS_ColorGradeAlpha_Single();
    }
}

// Aliases so the engine's ColorGrade.Set can configure this effect while it is swapped in.
technique ColorGrade
{
    pass
    {
        PixelShader = compile PS_2_SHADER_COMPILER PS_ColorGradeAlpha();
    }
}

technique ColorGradeSingle
{
    pass
    {
        PixelShader = compile PS_2_SHADER_COMPILER PS_ColorGradeAlpha_Single();
    }
}
