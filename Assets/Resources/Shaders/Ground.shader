Shader "Farm/Ground"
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
            #pragma fragment GroundFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "ToonCore.hlsl"

            // uv.x = 1 on the walkable top face, 0 on the island skirt.
            // _ColA = second grass tone, _ColB = path, _ColC = path stones
            half4 GroundFrag(Vary i) : SV_Target
            {
                half3 N = normalize(i.normalWS);
                half3 alb = i.color;
                float2 p = i.positionWS.xz;
                half top = i.uv.x;

                float2 q = sin(p * 3.14159265);
                float v = q.x * q.y;
                float w = max(fwidth(v), 0.0001);
                half chk = smoothstep(-w, w, v);

                half4 nLo = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, p * 0.031);
                half3 grass = lerp(alb, alb * _ColA.rgb, chk);
                grass *= lerp(0.93h, 1.06h, nLo.b);

                float2 muv = (p - _FarmMapRect.xy) * _FarmMapRect.zw;
                half4 m = SAMPLE_TEXTURE2D(_FarmMap, sampler_FarmMap, muv);

                // soft highlight along the island rim
                half inside = (m.r - 0.5h) * 4.0h;
                grass *= 1.0h + 0.10h * (1.0h - smoothstep(0.0h, 0.16h, inside));

                // paths (signed distance in m.g, 0.5 = edge)
                half aa = fwidth(m.g) + 0.0005h;
                half path = smoothstep(0.5h - aa, 0.5h + aa, m.g);
                half4 st = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, p * 0.27);
                half stone = smoothstep(0.07h, 0.14h, st.r);
                half3 pathCol = lerp(_ColB.rgb, _ColC.rgb * lerp(0.95h, 1.05h, st.g), stone);
                pathCol *= lerp(0.90h, 1.0h, smoothstep(0.5h, 0.60h, m.g));
                // thin darker lip where grass meets the path
                grass *= lerp(1.0h, 0.90h, smoothstep(0.40h, 0.5h, m.g));

                alb = lerp(alb, lerp(grass, pathCol, path), top);
                half3 col = FarmLighting(alb, N, i.positionWS);
                return half4(col, 1);
            }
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
