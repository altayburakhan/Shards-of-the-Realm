// Eşya tier efekti (TierGlow), piksel ölçekli: renk SpriteRenderer.color'dan, ışıktan etkilenmez.
// _Mode 0 (aura, eşyanın arkasında): görselin dışına 1 piksel net kenar, _GlowWidth piksel soluk parıltı; _Flicker
//          açıksa parıltı pikselleri alev gibi yukarı doğru titrer. Kenar dışarı taşabilsin diye dörtgen _Pad piksel
//          büyütülür (görseller kenara kadar kırpılı; FullRect, atlas yok).
// _Mode 1 (parlama, eşyanın önünde): görselin üstünden çapraz bir ışık şeridi geçer, _ShinePeriod saniyede bir.
// _Mode 2 (kıvılcım): görselin kendisi düz renkte.
Shader "Shards/SpriteTierAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Mode ("Mode", Float) = 0
        _Pad ("Pad (px)", Float) = 3
        _PixelsPerUnit ("Pixels Per Unit", Float) = 32
        _OutlineAlpha ("Outline Alpha", Float) = 0.9
        _GlowWidth ("Glow Width (px)", Float) = 0
        _GlowAlpha ("Glow Alpha", Float) = 0.35
        _Flicker ("Flicker", Float) = 0
        _ShinePeriod ("Shine Period", Float) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex AuraVertex
            #pragma fragment AuraFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            float4 _MainTex_TexelSize;
            float _Mode;
            float _Pad;
            float _PixelsPerUnit;
            float _OutlineAlpha;
            float _GlowWidth;
            float _GlowAlpha;
            float _Flicker;
            float _ShinePeriod;

            Varyings AuraVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                if (_Mode < 0.5)
                {
                    // Dörtgeni köşelerinden dışarı büyüt: konum ve uv aynı oranda (piksel başına 1/PPU birim).
                    float2 dir = sign(input.uv - 0.5);
                    input.positionOS.xy += dir * _Pad / max(1.0, _PixelsPerUnit);
                    input.uv += dir * _Pad * _MainTex_TexelSize.xy;
                }
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            half AlphaAt(float2 pixel)
            {
                float2 uv = (pixel + 0.5) * _MainTex_TexelSize.xy;
                if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0)
                    return 0;
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a > 0.5 ? 1 : 0;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // (dx, dy) uzaklığındaki komşulardan biri dolu mu (Manhattan halkası).
            half Ring(float2 pixel, int distance)
            {
                half any = 0;
                [unroll(3)]
                for (int k = 0; k < distance; k++)
                {
                    int j = distance - k;
                    any = max(any, AlphaAt(pixel + float2(k, j)));
                    any = max(any, AlphaAt(pixel + float2(j, -k)));
                    any = max(any, AlphaAt(pixel + float2(-k, -j)));
                    any = max(any, AlphaAt(pixel + float2(-j, k)));
                }
                return any;
            }

            half4 AuraFragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.uv * _MainTex_TexelSize.zw);
                half3 tint = input.color.rgb;
                half inside = AlphaAt(pixel);

                if (_Mode > 1.5)
                {
                    half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                    return half4(tint, a * input.color.a);
                }

                if (_Mode > 0.5)
                {
                    if (inside < 0.5)
                        return 0;
                    // Çapraz şerit: dönemin ilk yarısında görselin bir ucundan öbürüne geçer, sonra bekler.
                    float2 size = _MainTex_TexelSize.zw;
                    float s = (pixel.x + pixel.y) / max(1.0, size.x + size.y);
                    float t = frac(_Time.y / max(0.1, _ShinePeriod)) * 2.0 - 0.25;
                    float d = abs(s - t);
                    half band = d < 0.05 ? 0.75 : (d < 0.1 ? 0.35 : 0);
                    return half4(lerp(tint, half3(1, 1, 1), 0.65), band * input.color.a);
                }

                if (inside > 0.5)
                    return 0;
                half alpha = 0;
                half3 color = tint;
                if (Ring(pixel, 1) > 0.5)
                {
                    alpha = _OutlineAlpha;
                    color = lerp(tint, half3(1, 1, 1), 0.25);
                }
                else if (_GlowWidth >= 1 && Ring(pixel, 2) > 0.5)
                    alpha = _GlowAlpha;
                else if (_GlowWidth >= 2 && Ring(pixel, 3) > 0.5)
                    alpha = _GlowAlpha * 0.45;

                if (_Flicker > 0.5 && alpha > 0 && alpha < _OutlineAlpha)
                {
                    // Saniyede 10 kare, pikseller yukarı akar: alev gibi titreme.
                    float frame = floor(_Time.y * 10.0);
                    float n = Hash(float2(pixel.x, pixel.y - frame));
                    alpha *= n > 0.35 ? 1.25 : 0.25;
                }
                return half4(color, saturate(alpha) * input.color.a);
            }
            ENDHLSL
        }
    }
}
