Shader "UI/CausticsBubblesAdditive"
{
    Properties
    {
        _PatternTex ("Pattern (tileable, Repeat)", 2D) = "white" {}
        _PatternMask ("Pattern Mask", 2D) = "white" {}
        _BubblesTex ("Bubbles (tileable, Repeat)", 2D) = "white" {}
        _BubblesMask ("Bubbles Mask", 2D) = "black" {}

        [HDR] _Color ("Color", Color) = (1,1,1,1)

        _VelMain ("Velocity Main", Vector) = (0, 0.04, 0, 0)
        _VelSecond ("Velocity Second", Vector) = (0, 0.04, 0, 0)
        _VelBubbles ("Velocity Bubbles", Vector) = (0, 0.04, 0, 0)

        _ScaleMain ("Scale Main", Vector) = (1, 1, 0, 0)
        _ScaleSecond ("Scale Second", Vector) = (1, 1, 0, 0)
        _ScaleBubbles ("Scale Bubbles", Vector) = (1, 1, 0, 0)

        _Cut ("Cut", Range(0,1)) = 0.5
        _UpdatesPerSecond ("Updates Per Second", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha One  
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _PatternTex, _PatternMask, _BubblesTex, _BubblesMask;
            fixed4 _Color;
            float4 _VelMain, _VelSecond, _VelBubbles;
            float4 _ScaleMain, _ScaleSecond, _ScaleBubbles;
            float _Cut, _UpdatesPerSecond;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;   
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = floor(_Time.y * _UpdatesPerSecond) / _UpdatesPerSecond;

                float p1 = tex2D(_PatternTex, _ScaleMain.xy   * i.uv       + _VelMain.xy   * t).r;
                float p2 = tex2D(_PatternTex, _ScaleSecond.xy * i.uv + 0.5 + _VelSecond.xy * t).r;
                float bubbles = tex2D(_BubblesTex, _ScaleBubbles.xy * i.uv + 0.5 + _VelBubbles.xy * t).r;

                float patternMask = tex2D(_PatternMask, i.uv).r;
                float bubblesMask = tex2D(_BubblesMask, i.uv).r;

                float pattern = step(_Cut, patternMask - abs(p1 - p2));
                float b1 = step(_Cut, bubbles - pattern - bubblesMask);
                float b2 = step(1.0 - _Cut, pattern - bubbles * (1.0 - saturate(bubblesMask * 2.5)));

                float a = saturate(b1 + b2) * _Color.a * i.color.a;
                return fixed4(_Color.rgb * i.color.rgb, a);
            }
            ENDCG
        }
    }
}