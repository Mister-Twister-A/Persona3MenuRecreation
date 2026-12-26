Shader "UI/GreenScreenMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Green Key)]
        _Threshold ("Threshold (lower = removes more green)", Range(-0.15,1)) = 0.0
        _Smoothness ("Edge Smoothness", Range(0.01,0.5)) = 0.08
        _Spill ("Edge Spill Removal", Range(0,1)) = 0.8
        _SpillWidth ("Spill Width (texels)", Range(0,4)) = 2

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
            sampler2D _BackgroundCapture;   // all backgrounds, rendered by BackgroundCapture.cs
            float4 _BackgroundTintInv; // 0 = no tint
            fixed4 _Color;
            float4 _ClipRect;
            float _Threshold, _Smoothness, _Spill, _SpillWidth;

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

            float GreenKey(float2 uv)
            {
                fixed4 c = tex2D(_MainTex, uv);
                return smoothstep(_Threshold, _Threshold + _Smoothness, c.g - max(c.r, c.b));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, i.uv);
                float key = GreenKey(i.uv);

                float2 w = _MainTex_TexelSize.xy * max(_SpillWidth, 0.01);
                float near = GreenKey(i.uv + float2( w.x, 0));
                near = max(near, GreenKey(i.uv + float2(-w.x, 0)));
                near = max(near, GreenKey(i.uv + float2(0,  w.y)));
                near = max(near, GreenKey(i.uv + float2(0, -w.y)));
                near = max(near, GreenKey(i.uv + float2( w.x,  w.y)));
                near = max(near, GreenKey(i.uv + float2(-w.x, -w.y)));
                near = max(near, GreenKey(i.uv + float2( w.x, -w.y)));
                near = max(near, GreenKey(i.uv + float2(-w.x,  w.y)));
                float limitedG = min(sprite.g, max(sprite.r, sprite.b));
                sprite.g = lerp(sprite.g, limitedG, _Spill * near);

                // return fixed4(key, key, key, 1); // DEBUG: white = keyed, black = kept

                // Everything the backgrounds look like at this screen position
                float2 suv = i.screenPos.xy / i.screenPos.w;
                fixed4 bg = tex2D(_BackgroundCapture, suv);
                bg.rgb *= 1 - _BackgroundTintInv.rgb;

                fixed4 col;
                col.rgb = lerp(sprite.rgb, bg.rgb, key);
                col.a = sprite.a * lerp(1.0, saturate(bg.a), key);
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