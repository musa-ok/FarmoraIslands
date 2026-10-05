Shader "Farm/Sky"
{
    Properties
    {
        _Zenith("Zenith", Color) = (0.25,0.55,1,1)
        _Horizon("Horizon", Color) = (0.7,0.9,1,1)
        _Cloud("Cloud", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Zenith;
            half4 _Horizon;
            half4 _Cloud;
            CBUFFER_END

            TEXTURE2D(_FarmNoise); SAMPLER(sampler_FarmNoise);

            struct V2F { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V2F vert(float4 positionOS : POSITION)
            {
                V2F o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }

            half4 frag(V2F i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half y = saturate(d.y);
                half3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(y, 0.55h));

                float2 uv = d.xz / (d.y + 0.22) * 0.11 + _Time.y * float2(0.0025, 0.001);
                half a = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, uv).b;
                half b = SAMPLE_TEXTURE2D(_FarmNoise, sampler_FarmNoise, uv * 2.7 + 0.31).a;
                half c = a * 0.7h + b * 0.3h;
                half cloud = smoothstep(0.52h, 0.60h, c) * smoothstep(0.03h, 0.16h, d.y) * (1.0h - smoothstep(0.55h, 0.9h, d.y));
                half shade = smoothstep(0.56h, 0.74h, c);
                col = lerp(col, lerp(_Cloud.rgb * half3(0.86h, 0.92h, 1.0h), _Cloud.rgb, shade), cloud * 0.95h);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
