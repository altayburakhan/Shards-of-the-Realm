// Arayüz parıltısı (SHA-194): görselin üstünden ara sıra çapraz ("/") bir ışık süzülür; önde kalın, arkasında ince
// iki şerit. Piksel adımlı: konum öğenin kendi çizim pikseline yuvarlanır (piksel sanatıyla aynı ızgara). Konum atlas
// UV'sinden değil, UIShine bileşeninin TEXCOORD1'e yazdığı yerel koordinattan gelir (atlastaki sprite'larda da doğru):
//   xy = öğe alanında 0..1, z = genişlik (piksel; tam kısmı) + faz (kesir kısmı), w = yükseklik (piksel).
// Zaman _ShineTime (ölçeksiz, UIShine her kare yazar): oyun duraklatılmışken de süzülür. Yalnız dolu piksellerde görünür.
// Unity'nin UI/Default'u örnek alındı (stencil maskesi, RectMask2D kırpması aynı).
Shader "Shards/UIShine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _ShineColor ("Shine Color", Color) = (1, 0.96, 0.86, 0.45)
        _ShineWidth ("Band Width (fraction of span)", Float) = 0.07
        _ShineTrail ("Trail Width (fraction of span)", Float) = 0.025
        _ShineGap ("Trail Gap (fraction of span)", Float) = 0.03
        _ShineSweep ("Sweep Seconds", Float) = 0.75
        _ShinePeriod ("Period Seconds", Float) = 4.5
        _ShineSlope ("Slope", Float) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 local    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 local         : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _ShineColor;
            float _ShineWidth;
            float _ShineTrail;
            float _ShineGap;
            float _ShineSweep;
            float _ShinePeriod;
            float _ShineSlope;
            float _ShineTime;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                o.local = v.local;
                return o;
            }

            // Parıltının bu pikseldeki gücü (0, 0.6 ya da 1): sert kenarlı iki şerit, piksel ızgarasında.
            float Shine(float4 local)
            {
                float2 size = max(float2(floor(local.z), local.w), 1.0);
                float phase = frac(local.z);
                float2 px = floor(saturate(local.xy) * size);
                px = min(px, size - 1.0);
                float span = size.x + size.y * _ShineSlope;
                float width = max(1.0, round(span * _ShineWidth));
                float trail = max(1.0, round(span * _ShineTrail));
                float gap = max(1.0, round(span * _ShineGap));
                float t = fmod(_ShineTime + phase * _ShinePeriod, _ShinePeriod);
                float progress = t / max(_ShineSweep, 0.01);
                if (progress > 1.0)
                    return 0.0;
                // "/" çizgileri: x - y*eğim sabit. Baş soldan sağa ilerler; iz arkada kalır.
                float total = width + gap + trail;
                float head = floor(lerp(-size.y * _ShineSlope, size.x + total, progress));
                float d = px.x - px.y * _ShineSlope;
                float behind = head - d;
                if (behind >= 0.0 && behind < width)
                    return 1.0;
                if (behind >= width + gap && behind < total)
                    return 0.6;
                return 0.0;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;
                color.rgb += _ShineColor.rgb * (_ShineColor.a * Shine(IN.local));

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                return color;
            }
        ENDCG
        }
    }
}
