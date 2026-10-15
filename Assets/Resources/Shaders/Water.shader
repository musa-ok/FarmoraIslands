Shader "Farm/Water"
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
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex FarmVert
            #pragma fragment WaterFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "ToonCore.hlsl"

            // _ColA = deep, _ColB = shallow glow, _ColC = caustic light, _ColD.xy = horizon fade range
            half4 WaterFrag(Vary i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float t = _Time.y;

                float2 muv = (p - _FarmMapRect.xy) * _FarmMapRect.zw;
                half land = SAMPLE_TEXTURE2D(_FarmMap, sampler_FarmMap, muv).r;
                half d = (0.5h - land) * 4.0h;

                // slow warp so the caustic net wobbles instead of looking like cracked glass
                half4 w0 = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, p * 0.041 + t * float2(0.006, 0.004));
                float2 warp = (w0.ba - 0.5) * 2.4;
                half4 n1 = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, (p + warp) * 0.105 + t * float2(0.013, 0.009));
                half4 n2 = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, (p - warp * 1.3) * 0.061 - t * float2(0.011, 0.006));
                half c1 = 1.0h - smoothstep(0.0h, 0.17h, n1.r);
                half c2 = 1.0h - smoothstep(0.0h, 0.22h, n2.r);

                half3 col = _ColA.rgb * lerp(0.92h, 1.08h, w0.b);
                col += (c1 * c1 * 0.075h + c2 * c2 * 0.05h) * _ColC.rgb;

                half shal = 1.0h - smoothstep(0.1h, 1.7h, d);
                col = lerp(col, _ColB.rgb, shal * shal * 0.85h);

                half wob = n1.b - 0.5h;
                half ring = sin((d * 2.6h - t * 0.5h + wob * 0.8h) * 6.2831853h);
                half rings = smoothstep(0.5h, 0.92h, ring) * (1.0h - smoothstep(0.6h, 1.5h, d)) * smoothstep(0.34h, 0.5h, d);
                half edge = 1.0h - smoothstep(0.33h, 0.40h, d + wob * 0.12h);
                half foam = saturate(max(rings * 0.5h, edge));
                col = lerp(col, half3(1, 1, 1), foam);

                half glint = smoothstep(0.80h, 0.86h, n1.g) * smoothstep(0.70h, 0.80h, n2.a) * (0.5h + 0.5h * sin(t * 3.0h + n1.g * 40.0h));
                col += glint * 0.35h;

                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1));
                col *= lerp(_ShadowTint.rgb, half3(1, 1, 1), L.shadowAttenuation);

                float dist = distance(p, _WorldSpaceCameraPos.xz);
                col = lerp(col, _FarmHorizon.rgb, smoothstep(_ColD.x, _ColD.y, dist));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
