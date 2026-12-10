Shader "UI/GreenScreenMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Background)]
        _BackgroundTex ("Background Image", 2D) = "white" {}
        [Toggle] _ScreenSpace ("Fixed To Screen (ignores image size)", Float) = 1
        _BgScale ("Background Scale", Range(0.1, 5)) = 1
        _BgOffset ("Background Offset", Vector) = (0,0,0,0)

        [Header(Green Key)]
        _Threshold ("Threshold (lower = removes more green)", Range(-0.15,1)) = 0.0
        _Smoothness ("Edge Smoothness", Range(0.01,0.5)) = 0.08
        _Spill ("Edge Spill Removal", Range(0,1)) = 0.8
        _SpillWidth ("Spill Width (texels)", Range(0,4)) = 2
        _Choke ("Choke (texels, 0 = off)", Range(0,3)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex    : SV_POSITION;
                fixed4 color     : COLOR;
                float2 uv        : TEXCOORD0;
                float4 worldPos  : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _BackgroundTex;
            float4 _BackgroundTex_TexelSize;
            fixed4 _Color;
            float4 _BgOffset, _ClipRect;
            float _Threshold, _Smoothness, _Spill, _SpillWidth, _Choke;
            float _ScreenSpace, _BgScale;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // 1 = green, 0 = keep (color decision only, alpha is handled in frag)
            float GreenKey(float2 uv)
            {
                fixed4 c = tex2D(_MainTex, uv);
                return smoothstep(_Threshold, _Threshold + _Smoothness, c.g - max(c.r, c.b));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, i.uv);

                float key = GreenKey(i.uv);

                // Optional choke: only key where neighbors are green too (0 = off)
                if (_Choke > 0.001)
                {
                    float2 t = _MainTex_TexelSize.xy * _Choke;
                    key = min(key, GreenKey(i.uv + float2( t.x, 0)));
                    key = min(key, GreenKey(i.uv + float2(-t.x, 0)));
                    key = min(key, GreenKey(i.uv + float2(0,  t.y)));
                    key = min(key, GreenKey(i.uv + float2(0, -t.y)));
                }

                // How close this pixel is to green areas (0 = far, 1 = touching green)
                float2 w = _MainTex_TexelSize.xy * max(_SpillWidth, 0.01);
                float near = GreenKey(i.uv + float2( w.x, 0));
                near = max(near, GreenKey(i.uv + float2(-w.x, 0)));
                near = max(near, GreenKey(i.uv + float2(0,  w.y)));
                near = max(near, GreenKey(i.uv + float2(0, -w.y)));
                near = max(near, GreenKey(i.uv + float2( w.x,  w.y)));
                near = max(near, GreenKey(i.uv + float2(-w.x, -w.y)));
                near = max(near, GreenKey(i.uv + float2( w.x, -w.y)));
                near = max(near, GreenKey(i.uv + float2(-w.x,  w.y)));

                // Spill removal ONLY on edge pixels, so the eye / fur are not changed
                float limitedG = min(sprite.g, max(sprite.r, sprite.b));
                sprite.g = lerp(sprite.g, limitedG, _Spill * near);

                // return fixed4(key, key, key, 1); // DEBUG: white = keyed, black = kept

                // Background UV
                float2 bgUV;
                if (_ScreenSpace > 0.5)
                {
                    float2 s = i.screenPos.xy / i.screenPos.w;
                    float texAspect = _BackgroundTex_TexelSize.z / _BackgroundTex_TexelSize.w;
                    float screenAspect = _ScreenParams.x / _ScreenParams.y;
                    float2 fit = (screenAspect > texAspect)
                        ? float2(1.0, texAspect / screenAspect)
                        : float2(screenAspect / texAspect, 1.0);
                    bgUV = (s - 0.5) * fit / _BgScale + 0.5 + _BgOffset.xy;
                }
                else
                {
                    bgUV = (i.uv - 0.5) / _BgScale + 0.5 + _BgOffset.xy;
                }

                fixed4 bg = tex2D(_BackgroundTex, bgUV);

                fixed4 col;
                col.rgb = lerp(sprite.rgb, bg.rgb, key);
                // Transparent pixels stay transparent; semi-transparent green edge pixels
                // take the background color and fade out with their original alpha
                col.a = lerp(sprite.a, bg.a * sprite.a, key);
                col *= i.color;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}