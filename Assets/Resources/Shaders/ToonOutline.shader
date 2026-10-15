Shader "Farm/ToonOutline"
{
    Properties
    {
        _Tint("Tint", Color) = (1,1,1,1)
        _ShadowTint("Shadow Tint", Color) = (0.60,0.66,0.92,1)
        _RimColor("Rim", Color) = (1,1,1,0.2)
        _OutlineColor("Outline Color", Color) = (0.12,0.09,0.2,1)
        _Emission("Emission", Color) = (0,0,0,0)
        _ColA("Col A", Color) = (1,1,1,1)
        _ColB("Col B", Color) = (1,1,1,1)
        _ColC("Col C", Color) = (1,1,1,1)
        _ColD("Col D", Vector) = (0,0,0,0)
        _Spec("Specular", Float) = 0
        _Gloss("Gloss", Float) = 40
        _Wind("Wind", Float) = 0
        _Bend("Bend", Float) = 0
        _Outline("Outline Width", Float) = 0.02
        _RampLo("Ramp Lo", Float) = -0.32
        _RampHi("Ramp Hi", Float) = 0.82
        _Flash("Flash", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex FarmVert
            #pragma fragment FarmFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "ToonCore.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex FarmOutlineVert
            #pragma fragment FarmOutlineFrag
            #include "ToonCore.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex FarmShadowVert
            #pragma fragment FarmNullFrag
            #include "ToonCore.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex FarmDepthVert
            #pragma fragment FarmNullFrag
            #include "ToonCore.hlsl"
            ENDHLSL
        }
    }
}
