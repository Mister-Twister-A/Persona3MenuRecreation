#ifndef UNDERWATER_COMMON
#define UNDERWATER_COMMON

sampler2D _WaterBgTex;
fixed4 _WaterTint;
float4 _WaterRect;   // school rect in screen pixels: xy = bottom-left, zw = size
float _WaterTintStrength, _WaterDarken, _WaterZoom;
float _WaveAmount, _WaveFrequency, _WaveSpeed, _WaterShimmer, _WaterFlipY;

// uv = 0..1 across the school background
fixed3 UnderwaterColor(float2 uv)
{
    uv = (uv - 0.5) / _WaterZoom + 0.5;

    float tm = _Time.y * _WaveSpeed;
    float2 wave;
    wave.x = sin(uv.y * _WaveFrequency + tm) +
             0.5 * sin(uv.y * _WaveFrequency * 2.3 - tm * 1.3 + uv.x * 3.0);
    wave.y = cos(uv.x * _WaveFrequency * 0.8 + tm * 0.8) +
             0.5 * cos(uv.x * _WaveFrequency * 1.9 - tm + uv.y * 2.0);
    uv += wave * _WaveAmount;

    fixed3 c = tex2D(_WaterBgTex, uv).rgb;
    c = lerp(c, c * _WaterTint.rgb, _WaterTintStrength);
    c *= (1.0 - _WaterDarken);

    float shimmer = sin(uv.x * _WaveFrequency * 3.0 + tm * 1.5) *
                    sin(uv.y * _WaveFrequency * 2.0 - tm * 1.1);
    c += shimmer * _WaterShimmer * _WaterTint.rgb * 0.5;
    return c;
}

// Water color at a screen pixel (SV_POSITION.xy), matching the school RawImage
fixed3 UnderwaterAtPixel(float2 pix)
{
    #if UNITY_UV_STARTS_AT_TOP
    pix.y = _ScreenParams.y - pix.y;
    #endif
    if (_WaterFlipY > 0.5) pix.y = _ScreenParams.y - pix.y;
    float2 uv = (pix - _WaterRect.xy) / max(_WaterRect.zw, 1.0);
    return UnderwaterColor(uv);
}
#endif