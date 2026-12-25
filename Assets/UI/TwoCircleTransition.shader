Shader "UI/TwoCircleTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Old Screen", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _CenterA, _CenterB;
            float4 _RimColor;
            float _Radius, _RimWidth, _Aspect, _Wobble, _T;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // Distance to the wobbly circle edge (negative = inside).
            float CircleDistance(float2 uv, float2 center, float seed)
            {
                float2 d = (uv - center) * float2(_Aspect, 1);
                float a = atan2(d.y, d.x);
                float w = 0.6 * sin(3 * a + seed + _T * 6) + 0.4 * sin(5 * a - seed - _T * 4);
                return length(d) - _Radius * (1 + _Wobble * w);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float dist = min(CircleDistance(i.uv, _CenterA.xy, 1.3),
                                 CircleDistance(i.uv, _CenterB.xy, 4.1));
                float aa = max(fwidth(dist), 0.0001);

                // 0 inside a circle (new screen shows through), 1 outside (old screen).
                float outside = smoothstep(-aa, aa, dist);
                float rim = 1 - smoothstep(_RimWidth - aa, _RimWidth + aa, dist);

                fixed4 col = tex2D(_MainTex, i.uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                // The screenshot holds gamma values; convert so it isn't brightened twice.
                col.rgb = GammaToLinearSpace(col.rgb);
                #endif
                col.rgb = lerp(col.rgb, _RimColor.rgb, rim * _RimColor.a);
                col.a = outside;
                return col;
            }
            ENDCG
        }
    }
}