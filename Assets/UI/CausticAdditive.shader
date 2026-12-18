Shader "UI/CausticsAdditive"
{
    Properties
    {
        _PatternTex ("Pattern (tileable, Repeat)", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _VelMain ("Velocity Main", Vector) = (0, 0.04, 0, 0)
        _VelSecond ("Velocity Second", Vector) = (0, 0.04, 0, 0)
        _ScaleMain ("Scale Main", Vector) = (1, 1, 0, 0)
        _ScaleSecond ("Scale Second", Vector) = (1, 1, 0, 0)
        _Cut ("Cut", Range(0,1)) = 0.5
        _UpdatesPerSecond ("Updates Per Second", Float) = 6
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

            sampler2D _PatternTex, _MaskTex;
            fixed4 _Color;
            float4 _VelMain, _VelSecond, _ScaleMain, _ScaleSecond;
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
                float mask = tex2D(_MaskTex, i.uv).r;

                float pattern = step(_Cut, mask - abs(p1 - p2));

                return fixed4(_Color.rgb * i.color.rgb, pattern * _Color.a * i.color.a);
            }
            ENDCG
        }
    }
}