Shader "UI/WaveTransition"
{
    Properties
    {
        _MainTex ("Snapshot", 2D) = "white" {}
        _Tint ("Blue Tint", Color) = (0.05, 0.3, 1, 1)
        _TintAmount ("Tint Amount", Range(0,1)) = 0.85
        _RimColor ("Rim Color", Color) = (0.6, 0.9, 1, 1)
        _RimWidth ("Rim Width", Float) = 0.01
        _WaveAmp ("Wave Amplitude", Float) = 0.012
        _WaveFreq ("Wave Frequency", Float) = 18
        _WaveSpeed ("Wave Speed", Float) = 3
        _Wobble ("Blob Wobble", Range(0,0.4)) = 0.15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Tint, _RimColor;
            float _TintAmount, _RimWidth, _WaveAmp, _WaveFreq, _WaveSpeed, _Wobble;

            // set from script
            float2 _Origin;
            float _Aspect, _Radius1, _Radius2, _Seed1, _Seed2, _Scale, _T;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // Negative inside the blob, positive outside. Integer angular
            // frequencies keep the shape seamless across atan2's +-PI seam.
            float Blob (float2 uv, float seed, float radius)
            {
                float2 d = (uv - _Origin) * float2(_Aspect, 1);
                float a = atan2(d.y, d.x);
                float n = sin(a * 3 + seed + _T * 1.5) * 0.5
                        + sin(a * 5 - seed * 1.7 + _T * 2.1) * 0.3
                        + sin(a * 8 + seed * 2.3 - _T * 1.2) * 0.2;
                return length(d) - radius * (1 + _Wobble * n);
            }

            fixed4 SampleSnap (float2 uv)
            {
                fixed4 c = tex2D(_MainTex, uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                const float e = 0.0025; // edge softness (anti-aliasing)

                float d1 = Blob(uv, _Seed1, _Radius1);
                float d2 = Blob(uv, _Seed2, _Radius2);

                float inBlob1 = _Radius1 > 0.0001 ? 1 - smoothstep(-e, e, d1) : 0;
                float hole    = _Radius2 > 0.0001 ? 1 - smoothstep(-e, e, d2) : 0;

                // plain snapshot
                fixed4 plain = SampleSnap(uv);

                // distorted snapshot: scale up around origin + waves + blue tint
                float2 duv = (uv - _Origin) / _Scale + _Origin;
                duv.x += sin(uv.y * _WaveFreq + _T * _WaveSpeed) * _WaveAmp;
                duv.y += sin(uv.x * _WaveFreq * 0.8 - _T * _WaveSpeed * 1.3) * _WaveAmp;
                fixed4 dist = SampleSnap(duv);
                float lum = dot(dist.rgb, float3(0.299, 0.587, 0.114));
                dist.rgb = lerp(dist.rgb, _Tint.rgb * (0.45 + lum * 1.3), _TintAmount);

                fixed4 col = lerp(plain, dist, inBlob1);

                // light rim along blob 1's edge
                float rim = (1 - smoothstep(0, _RimWidth, abs(d1))) * step(0.0001, _Radius1);
                col.rgb = lerp(col.rgb, _RimColor.rgb, rim * 0.8);

                col.a = 1 - hole;
                return col;
            }
            ENDCG
        }
    }
}