Shader "UI/StylizedWater"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Gradient)]
        _ColorTop ("Top Color", Color) = (0.2, 0.85, 1, 1)
        _ColorBottom ("Bottom Color", Color) = (0.02, 0.25, 0.85, 1)
        _GradientPower ("Gradient Power", Range(0.3, 3)) = 1.2

        [Header(Light Patches)]
        _LightColor ("Light Color", Color) = (0.6, 1, 1, 1)
        _LightStrength ("Light Strength", Range(0,1)) = 0.7
        _CausticScale ("Patch Scale", Range(1, 12)) = 4
        _Stretch ("Horizontal Stretch (higher = flatter)", Range(1, 4)) = 2.2
        _CausticThreshold ("Patch Amount (higher = fewer)", Range(0.2, 0.8)) = 0.55
        _EdgeSoftness ("Edge Softness (0 = hard cel edge)", Range(0.001, 0.2)) = 0.02
        _CausticHeight ("Patch Height (how far down they reach)", Range(0.1, 1)) = 0.6

        [Header(Dark Bands)]
        _DarkColor ("Dark Band Color", Color) = (0.45, 0.7, 1, 1)
        _DarkStrength ("Dark Strength", Range(0,1)) = 0.5
        _DarkThreshold ("Dark Amount (higher = fewer)", Range(0.2, 0.8)) = 0.6

        [Header(Light Rays)]
        _RayStrength ("Ray Strength", Range(0,1)) = 0.25
        _RayFrequency ("Ray Frequency", Range(1, 40)) = 12
        _RaySharpness ("Ray Sharpness", Range(1, 30)) = 10
        _RayTilt ("Ray Tilt", Range(-1, 1)) = 0.1

        [Header(Motion)]
        _Speed ("Speed", Range(0, 2)) = 0.35
        _Aspect ("Aspect (width / height of the image)", Float) = 1.78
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 worldPos : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            fixed4 _Color, _ColorTop, _ColorBottom, _LightColor, _DarkColor;
            float4 _ClipRect;
            float _GradientPower, _LightStrength, _CausticScale, _Stretch, _CausticThreshold, _EdgeSoftness, _CausticHeight;
            float _DarkStrength, _DarkThreshold;
            float _RayStrength, _RayFrequency, _RaySharpness, _RayTilt;
            float _Speed, _Aspect;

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

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += a * vnoise(p);
                    p = p * 2.03 + 17.1;
                    a *= 0.5;
                }
                return v / 0.875;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _Speed;

                // ---- Gradient: bright cyan at the surface, deep blue below ----
                float g = pow(saturate(uv.y), _GradientPower);
                float3 col = lerp(_ColorBottom.rgb, _ColorTop.rgb, g);

                // ---- Flat cel-shaded light patches (stretched horizontally, near the top) ----
                float2 p = float2(uv.x * _Aspect * _CausticScale, uv.y * _CausticScale * _Stretch);
                float2 warp = float2(vnoise(p * 0.7 + float2(t * 0.3, 0.0)),
                                     vnoise(p * 0.7 + float2(5.2, t * 0.25)));
                p += (warp - 0.5) * 1.5;

                float mask = smoothstep(1.0 - _CausticHeight, 1.0, uv.y);

                float n  = fbm(p + float2(t * 0.4, t * 0.15));
                float lightShape = smoothstep(_CausticThreshold - _EdgeSoftness, _CausticThreshold + _EdgeSoftness, n);
                col = lerp(col, _LightColor.rgb, lightShape * mask * _LightStrength);

                // ---- Darker bands between the patches ----
                float n2 = fbm(p * 1.3 + float2(-t * 0.3, 7.7 + t * 0.1));
                float darkShape = smoothstep(_DarkThreshold - _EdgeSoftness, _DarkThreshold + _EdgeSoftness, n2);
                col = lerp(col, col * _DarkColor.rgb, darkShape * mask * _DarkStrength);

                // ---- Soft vertical light rays, strongest at the top ----
                float rx = uv.x * _Aspect + uv.y * _RayTilt;
                float r = sin(rx * _RayFrequency + sin(rx * 2.3 + t * 0.5) * 1.5 + t * 0.3) * 0.5 + 0.5;
                r = pow(r, _RaySharpness);
                float rayFade = pow(saturate(uv.y), 1.5);
                col += _LightColor.rgb * r * rayFade * _RayStrength;

                fixed4 c = fixed4(saturate(col), 1.0) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}