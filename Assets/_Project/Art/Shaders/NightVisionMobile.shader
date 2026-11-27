Shader "YemenTactical/URP/NightVisionMobile"
{
    Properties
    {
        _PhosphorColor ("Phosphor Tint", Color) = (0.18, 1.0, 0.36, 1.0)
        _Brightness ("Gain Brightness", Range(1.0, 5.0)) = 2.6
        _NoiseIntensity ("Film Grain", Range(0.0, 0.35)) = 0.09
        _VignetteStrength ("Goggle Vignette", Range(0.2, 2.5)) = 1.25
        _ScanlineDensity ("Scanline Density", Range(100.0, 600.0)) = 320.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        ZWrite Off
        Cull Off

        Pass
        {
            Name "NightVisionPass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D_X(_BlitTexture);
            SAMPLER(sampler_LinearClamp);

            CBUFFER_START(UnityPerMaterial)
                half4 _PhosphorColor;
                half _Brightness;
                half _NoiseIntensity;
                half _VignetteStrength;
                half _ScanlineDensity;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 uv = float2((input.vertexID << 1) & 2, input.vertexID & 2);
                output.positionHCS = float4(uv * 2.0 - 1.0, 0.0, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                output.uv = float2(uv.x, 1.0 - uv.y);
                #else
                output.uv = uv;
                #endif
                return output;
            }

            half Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.uv).rgb;

                half lum = dot(src, half3(0.299h, 0.587h, 0.114h));
                half amplified = saturate(pow(max(lum * _Brightness, 0.0001h), 0.82h));

                half grain = (Hash12(input.uv * 512.0 + _Time.y * 43.0) - 0.5h) * _NoiseIntensity;
                half scan = sin(input.uv.y * _ScanlineDensity) * 0.025h;

                float2 centered = (input.uv - 0.5) * 2.0;
                half vignette = saturate(1.0h - dot(centered, centered) * _VignetteStrength * 0.45h);

                half3 finalCol = (amplified + grain + scan) * _PhosphorColor.rgb * vignette;
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }
    }
}
