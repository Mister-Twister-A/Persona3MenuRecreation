Shader "UI/UnderwaterBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Image", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _WaterTint ("Water Tint", Color) = (0.35, 0.6, 1, 1)
        _TintStrength ("Tint Strength", Range(0,1)) = 0.6
        _Darken ("Darken", Range(0,1)) = 0.15
        _Zoom ("Zoom", Range(1,1.3)) = 1.05
        _WaveAmount ("Wave Amount", Range(0,0.05)) = 0.008
        _WaveFrequency ("Wave Frequency", Range(1,40)) = 8
        _WaveSpeed ("Wave Speed", Range(0,3)) = 0.6
        _Shimmer ("Light Shimmer", Range(0,0.5)) = 0.08
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 worldPos : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex;
            fixed4 _Color, _WaterTint;
            float4 _ClipRect;
            float _TintStrength, _Darken, _Zoom, _WaveAmount, _WaveFrequency, _WaveSpeed, _Shimmer;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = (i.uv - 0.5) / _Zoom + 0.5;
                float tm = _Time.y * _WaveSpeed;
                float2 wave;
                wave.x = sin(uv.y * _WaveFrequency + tm) + 0.5 * sin(uv.y * _WaveFrequency * 2.3 - tm * 1.3 + uv.x * 3.0);
                wave.y = cos(uv.x * _WaveFrequency * 0.8 + tm * 0.8) + 0.5 * cos(uv.x * _WaveFrequency * 1.9 - tm + uv.y * 2.0);
                uv += wave * _WaveAmount;

                fixed4 c = tex2D(_MainTex, uv);
                c.rgb = lerp(c.rgb, c.rgb * _WaterTint.rgb, _TintStrength);
                c.rgb *= (1.0 - _Darken);
                float shimmer = sin(uv.x * _WaveFrequency * 3.0 + tm * 1.5) * sin(uv.y * _WaveFrequency * 2.0 - tm * 1.1);
                c.rgb += shimmer * _Shimmer * _WaterTint.rgb * 0.5;

                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}