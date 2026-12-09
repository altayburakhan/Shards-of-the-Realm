// Duvar ve kaya karoları için ışıklı sprite: görseldeki anahtar renkli (tam magenta, 255,0,255) pikseller, dünya
// konumuna göre tek bir kesintisiz kaya dokusundan (_RockTex, _RockSize birimde bir tekrar) boyanır. Böylece duvar
// üstleri, derindeki kaya ve köşe dolguları karo sınırı göstermeden aynı kaya kütlesi olur; kenar çizgileri ve tuğla yüz
// karonun kendi renginde kalır. _RockTint kaya dokusunu tonlar (atmosfer katmanı derindeki kayayı koyulaştırır, SHA-190). URP'nin Sprite-Lit-Default'u örnek alındı (ışık, aynalama ve renk aynı).
Shader "Shards/RockFill"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _RockTex("Rock", 2D) = "gray" {}
        _RockSize("Rock Size (units)", Float) = 12
        _RockTint("Rock Tint", Color) = (1,1,1,1)
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex RockVertex
            #pragma fragment RockFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half2 lightingUV   : TEXCOORD1;
                float2 worldXY     : TEXCOORD2;
                half4 color        : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            TEXTURE2D(_RockTex);
            SAMPLER(sampler_RockTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _RockSize;
                half4 _RockTint;
            CBUFFER_END

            Varyings RockVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.uv = input.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 RockFragment(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (texel.a > 0.5 && texel.r > 0.99 && texel.g < 0.01 && texel.b > 0.99)
                    texel.rgb = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, frac(input.worldXY / _RockSize)).rgb * _RockTint.rgb;
                const half4 main = input.color * texel;
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, half3(0, 0, 1), surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }
    }
}
