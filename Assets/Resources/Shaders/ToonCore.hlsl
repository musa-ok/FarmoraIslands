#ifndef FARM_TOON_CORE
#define FARM_TOON_CORE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
half4 _Tint;
half4 _ShadowTint;
half4 _RimColor;
half4 _OutlineColor;
half4 _Emission;
half4 _ColA;
half4 _ColB;
half4 _ColC;
half4 _ColD;
half _Spec;
half _Gloss;
half _Wind;
half _Bend;
half _Outline;
half _RampLo;
half _RampHi;
half _Flash;
CBUFFER_END

// Set once per frame from C# (Mats.cs / Game.cs)
float4 _FarmPlayer;     // xyz = player position, w = bend radius
float4 _FarmWind;       // xy = direction, z = speed
half4 _FarmSkyAmb;
half4 _FarmGroundAmb;
half4 _FarmHorizon;
float4 _FarmMapRect;    // xy = world origin, zw = 1 / world size

TEXTURE2D(_FarmMap);    SAMPLER(sampler_FarmMap);
TEXTURE2D(_FarmNoise);  SAMPLER(sampler_FarmNoise);

struct Attr
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    half4  color      : COLOR;
    float2 uv         : TEXCOORD0;
};

struct Vary
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3  normalWS   : TEXCOORD1;
    half3  color      : TEXCOORD2;
    float2 uv         : TEXCOORD3;
};

// Mesh colours are authored in sRGB; the project renders in linear.
half3 FarmSrgbToLinear(half3 c)
{
    return c * (c * (c * 0.305306011h + 0.682171111h) + 0.012522878h);
}

// Wind sway + bending away from the player. Vertex alpha is the sway weight.
float3 FarmDisplace(float3 posWS, half weight)
{
    float ph = posWS.x * 0.9 + posWS.z * 1.3;
    float tt = _Time.y * _FarmWind.z;
    float s = sin(tt + ph) + 0.5 * sin(tt * 2.3 + ph * 1.7);
    posWS.xz += _FarmWind.xy * (s * _Wind * weight);

    float2 d = posWS.xz - _FarmPlayer.xz;
    float dist = length(d);
    float push = saturate(1.0 - dist / max(_FarmPlayer.w, 0.01));
    push *= push * _Bend * weight;
    posWS.xz += (d / max(dist, 0.001)) * push;
    posWS.y -= push * 0.35;
    return posWS;
}

Vary FarmVert(Attr v)
{
    Vary o;
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    posWS = FarmDisplace(posWS, v.color.a);
    o.positionWS = posWS;
    o.positionCS = TransformWorldToHClip(posWS);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.color = FarmSrgbToLinear(v.color.rgb);
    o.uv = v.uv;
    return o;
}

half3 FarmLighting(half3 albedo, half3 N, float3 posWS)
{
    half3 V = normalize(GetWorldSpaceViewDir(posWS));
    float4 sc = TransformWorldToShadowCoord(posWS);
    Light L = GetMainLight(sc, posWS, half4(1, 1, 1, 1));

    half ndl = dot(N, L.direction);
    half lit = smoothstep(_RampLo, _RampHi, ndl) * L.shadowAttenuation;

    half3 amb = lerp(_FarmGroundAmb.rgb, _FarmSkyAmb.rgb, N.y * 0.5h + 0.5h);
    half3 col = albedo * lerp(_ShadowTint.rgb * amb, L.color, lit);

    half rim = saturate(1.0h - dot(N, V));
    rim = rim * rim * rim * _RimColor.a;
    col += _RimColor.rgb * rim * (0.35h + 0.65h * lit);

    half3 H = normalize(L.direction + V);
    half sp = pow(saturate(dot(N, H)), _Gloss);
    col += smoothstep(0.45h, 0.6h, sp) * _Spec * lit * L.color;

    col += _Emission.rgb;
    return lerp(col, half3(1, 1, 1), _Flash);
}

half4 FarmFrag(Vary i) : SV_Target
{
    half3 N = normalize(i.normalWS);
    half3 col = FarmLighting(i.color * _Tint.rgb, N, i.positionWS);
    return half4(col, 1);
}

// ---------------------------------------------------------------- shadow / depth
float3 _LightDirection;

float4 FarmShadowVert(Attr v) : SV_POSITION
{
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    posWS = FarmDisplace(posWS, v.color.a);
    float3 nWS = TransformObjectToWorldNormal(v.normalOS);
    float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
    return ApplyShadowClamping(posCS);
}

float4 FarmDepthVert(Attr v) : SV_POSITION
{
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    posWS = FarmDisplace(posWS, v.color.a);
    return TransformWorldToHClip(posWS);
}

half4 FarmNullFrag() : SV_Target
{
    return 0;
}

// ---------------------------------------------------------------- outline (inverted hull)
float4 FarmOutlineVert(Attr v) : SV_POSITION
{
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    posWS = FarmDisplace(posWS, v.color.a);
    float3 nWS = TransformObjectToWorldNormal(v.normalOS);
    posWS += nWS * _Outline;
    return TransformWorldToHClip(posWS);
}

half4 FarmOutlineFrag() : SV_Target
{
    return half4(lerp(_OutlineColor.rgb, half3(1, 1, 1), _Flash), 1);
}

#endif
