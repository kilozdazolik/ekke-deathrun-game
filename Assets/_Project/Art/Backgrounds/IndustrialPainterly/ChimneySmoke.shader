Shader "Deathrun/Chimney Smoke"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 t = frac(samplePosition);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(
                    lerp(Hash(cell), Hash(cell + float2(1.0, 0.0)), t.x),
                    lerp(Hash(cell + float2(0.0, 1.0)), Hash(cell + 1.0), t.x), t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2.0 - 1.0;
                float2 drift = _Time.y * float2(0.17, -0.23);
                float2 samplePosition = input.uv * 4.0 + drift;
                float cloudNoise = 0.7 * Noise(samplePosition) + 0.3 * Noise(samplePosition * 2.3 + 7.0);
                float radius = length(centered);
                float outline = saturate(1.0 - radius);
                float density = smoothstep(0.0, 0.65, outline) *
                    saturate((0.85 - radius + (cloudNoise - 0.5) * 0.45) * 2.0);
                return half4(input.color.rgb, input.color.a * density * lerp(0.55, 1.0, cloudNoise));
            }
            ENDHLSL
        }
    }
}
