Shader "DangoMew/UI/RarityGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Glow)]
        _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _GlowWidth ("Glow Width (sprite px)", Range(0, 20)) = 4
        _GlowSoftness ("Glow Softness", Range(0.01, 5)) = 1.0
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.5

        [Header(Sprite Info from CSharp)]
        _SpriteUVStep ("Sprite UV Step (auto)", Vector) = (0.015625, 0.015625, 0, 0)

        // UI Stencil / Masking 支持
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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _GlowColor;
            half _GlowWidth;
            half _GlowSoftness;
            half _GlowIntensity;
            float4 _SpriteUVStep; // xy = 精灵一像素在 UV 空间的步距（由 C# 计算）
            float4 _ClipRect;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half2 uv = i.texcoord;
                fixed4 mainTex = tex2D(_MainTex, uv);
                half centerAlpha = mainTex.a;

                // ── 采样步距 ──
                // _SpriteUVStep.xy = 精灵的一像素在纹理 UV 中的大小
                // _GlowWidth = 以精灵像素为单位的光晕宽度
                half2 step = _GlowWidth * _SpriteUVStep.xy;

                // ── 多方向采样：3 层环（近/中/远）× 8 方向 = 24 次采样 ──
                static const half2 dirs[8] = {
                    half2( 1,  0), half2(-1,  0), half2( 0,  1), half2( 0, -1),
                    half2( 0.707,  0.707), half2(-0.707,  0.707),
                    half2( 0.707, -0.707), half2(-0.707, -0.707)
                };

                static const half rings[3] = { 0.35, 0.7, 1.0 };
                static const half ringWeights[3] = { 1.0, 0.7, 0.4 };

                half innerEdge = 0.0;   // 内边缘检测（不透明像素，邻域有透明）
                half outerAccum = 0.0;  // 外围光晕（透明像素，邻域有不透明）
                half outerWeight = 0.0;

                for (int r = 0; r < 3; r++)
                {
                    half dist = rings[r];
                    half w = ringWeights[r];

                    for (int d = 0; d < 8; d++)
                    {
                        half2 sampleUV = uv + dirs[d] * step * dist;
                        half sampleAlpha = tex2D(_MainTex, sampleUV).a;

                        // 内边缘：当前像素不透明，邻域像素更透明 → 接近边缘
                        half drop = centerAlpha - sampleAlpha;
                        innerEdge = max(innerEdge, saturate(drop) * w);

                        // 外围：收集邻域 alpha（用于透明区域的外发光）
                        outerAccum += sampleAlpha * w;
                        outerWeight += w;
                    }
                }

                // ── 内边缘光晕 ──
                // innerEdge 高 = 当前像素是不透明的，但旁边有透明区域 → 精灵边缘
                half innerGlow = smoothstep(0.0, _GlowSoftness, innerEdge);
                innerGlow *= centerAlpha; // 只在不透明像素上显示

                // ── 外围光晕 ──
                // 透明区域，但邻域有不透明像素 → 精灵外围
                half avgNeighborAlpha = outerAccum / max(outerWeight, 0.001);
                half outerGlow = avgNeighborAlpha * (1.0 - centerAlpha);
                outerGlow = smoothstep(0.0, _GlowSoftness, outerGlow);

                // ── 合并 ──
                half edgeFactor = max(innerGlow, outerGlow) * _GlowIntensity;

                // 光晕颜色（预乘 alpha）
                half glowA = _GlowColor.a * saturate(edgeFactor);
                fixed4 glow = fixed4(_GlowColor.rgb * glowA, glowA);

                // 原始精灵（预乘 alpha）
                fixed4 sprite = mainTex * i.color;
                sprite.rgb *= sprite.a;

                // 合成：精灵覆盖在光晕之上
                fixed4 result;
                result.rgb = sprite.rgb + glow.rgb * (1.0 - sprite.a);
                result.a = saturate(sprite.a + glow.a * (1.0 - sprite.a));

                // ── UI 裁剪 ──
                #ifdef UNITY_UI_CLIP_RECT
                half clipAlpha = UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                result.a *= clipAlpha;
                result.rgb *= clipAlpha;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif

                return result;
            }
            ENDCG
        }
    }
}
