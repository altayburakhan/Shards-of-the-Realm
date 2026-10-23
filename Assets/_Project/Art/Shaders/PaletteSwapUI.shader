// Arayüz için palet değiştirme: dokudaki renk _SrcColors[i] ile eşleşirse _DstColors[i] olur (karakter yaratma
// ekranında ten, göz ve saç rengi). Renkler gama uzayında karşılaştırılır; proje lineer uzaydaysa örnek önce gamaya
// çevrilir, yeni renk de lineere. Gerisi Unity'nin UI/Default gölgelendiricisi gibidir (maske, kırpma).
Shader "Shards/UI Palette Swap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SwapCount ("Swap Count", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #define MAX_SWAPS 12

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _SwapCount;
            float4 _SrcColors[MAX_SWAPS];
            float4 _DstColors[MAX_SWAPS];

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.texcoord);
                float3 gamma = c.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                gamma = LinearToGammaSpace(c.rgb);
            #endif
                for (int k = 0; k < MAX_SWAPS; k++)
                {
                    if (k < _SwapCount && all(abs(gamma - _SrcColors[k].rgb) < 0.02))
                    {
                        float3 target = _DstColors[k].rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                        target = GammaToLinearSpace(target);
                    #endif
                        c.rgb = target;
                    }
                }
                c *= i.color;
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                clip(c.a - 0.001);
                return c;
            }
            ENDCG
        }
    }
}
