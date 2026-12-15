#ifndef BACKGROUND_COMMON
#define BACKGROUND_COMMON

sampler2D _BgTex;
float4 _BgUVRect;   // region of the texture currently shown (x, y, w, h)
float4 _BgRect;     // background rect in screen pixels: xy = bottom-left, zw = size
float _BgFlipY;

fixed4 _WaterTint;
float _WaterOn, _WaterTime, _WaterTintStrength, _WaterDarken, _WaterZoom;
float _WaveAmount, _WaveFrequency, _WaveSpeed, _WaterShimmer;

// local = 0..1 across the background rect
fixed3 BackgroundColor(float2 local)
{
    float tm = _WaterTime * _WaveSpeed;

    if (_WaterOn > 0.5)
    {
        local = (local - 0.5) / _WaterZoom + 0.5;
        float2 wave;
        wave.x = sin(local.y * _WaveFrequency + tm) +
                 0.5 * sin(local.y * _WaveFrequency * 2.3 - tm * 1.3 + local.x * 3.0);
        wave.y = cos(local.x * _WaveFrequency * 0.8 + tm * 0.8) +
                 0.5 * cos(local.x * _WaveFrequency * 1.9 - tm + local.y * 2.0);
        local += wave * _WaveAmount;
    }

    local = clamp(local, 0.001, 0.999);

    float2 uv = _BgUVRect.xy + local * _BgUVRect.zw;
    fixed3 c = tex2D(_BgTex, uv).rgb;

    if (_WaterOn > 0.5)
    {
        c = lerp(c, c * _WaterTint.rgb, _WaterTintStrength);
        c *= (1.0 - _WaterDarken);
        float shimmer = sin(local.x * _WaveFrequency * 3.0 + tm * 1.5) *
                        sin(local.y * _WaveFrequency * 2.0 - tm * 1.1);
        c += shimmer * _WaterShimmer * _WaterTint.rgb * 0.5;
    }
    return c;
}

// Background color at a screen pixel (SV_POSITION.xy), used by the green holes
fixed3 BackgroundAtPixel(float2 pix)
{
    #if UNITY_UV_STARTS_AT_TOP
    pix.y = _ScreenParams.y - pix.y;
    #endif
    if (_BgFlipY > 0.5) pix.y = _ScreenParams.y - pix.y;
    float2 local = (pix - _BgRect.xy) / max(_BgRect.zw, 1.0);
    return BackgroundColor(local);
}
#endif