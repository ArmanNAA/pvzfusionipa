#ifndef M10_ICE_SURFACE_INCLUDED
#define M10_ICE_SURFACE_INCLUDED

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    half4 _Color;
    half4 _IceColor;
    half4 _RimColor;
    float _FrostAmount;
    float _FrostScale;
    float _FrostSpeed;
    float _GlossIntensity;
    float _GlossPower;
    float _SparkleSpeed;
    float _SparkleIntensity;
    float _RimPower;
    float _RimIntensity;
    float _Layer1Intensity;
    float _Layer2Intensity;
    float _LayerSpeed;
    float _RefractionAmount;
    float _Brightness;
CBUFFER_END

float M10IceHash(float2 cell)
{
    return frac(sin(dot(cell, float2(67.3, 43.7))) * 25731.7);
}

float M10IceGrain(float2 uv)
{
    float2 cell = floor(uv);
    float2 fraction = frac(uv);
    fraction = fraction * fraction * (3.0 - 2.0 * fraction);
    float lower = lerp(M10IceHash(cell), M10IceHash(cell + float2(1, 0)), fraction.x);
    float upper = lerp(M10IceHash(cell + float2(0, 1)), M10IceHash(cell + float2(1, 1)), fraction.x);
    return lerp(lower, upper, fraction.y);
}

half4 M10IceSurface(M10Varyings input, float coating, float glintStrength)
{
    float time = _Time.y;
    float2 uv = TRANSFORM_TEX(input.uv, _MainTex);
    float2 crystals = input.uv * max(1.0, _FrostScale);
    float grain = M10IceGrain(crystals + float2(0.35, -0.2) * time * _FrostSpeed);
    float frost = smoothstep(1.0 - _FrostAmount, 1.12 - _FrostAmount, grain);
    float firstLayer = M10IceGrain(crystals * 1.64 + float2(0.44, 0.13) * time * _LayerSpeed);
    float secondLayer = M10IceGrain(crystals.yx * 2.65 - float2(0.29, 0.51) * time * _LayerSpeed);
    float layers = firstLayer * _Layer1Intensity + secondLayer * _Layer2Intensity;
    float2 flow = float2(grain - 0.5, firstLayer - secondLayer);

    half4 frame = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
    half4 bent = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + flow * _RefractionAmount);
    half3 painted = lerp(frame.rgb, bent.rgb, bent.a) * _Color.rgb;

    // A shallow curved surface gives a view-facing sprite a Fresnel-like rim.
    float2 surface = input.uv * 2.0 - 1.0;
    float dome = sqrt(saturate(1.0 - dot(surface, surface)));
    float rim = pow(saturate(1.0 - dome), max(1.0, _RimPower)) * _RimIntensity;
    float sweep = 0.5 + 0.5 * cos((input.uv.x + input.uv.y) * 11.0 - time * (0.6 + _LayerSpeed));
    float gloss = pow(saturate(sweep * lerp(0.52, 1.0, firstLayer)), max(1.0, _GlossPower));
    float seed = M10IceHash(floor(crystals * 2.5));
    float pulse = 0.5 + 0.5 * sin(time * _SparkleSpeed + seed * TWO_PI);
    float sparkle = pow(saturate(pulse), 16.0) * smoothstep(0.75, 0.99, seed) * _SparkleIntensity;

    half3 color = lerp(painted, _IceColor.rgb, saturate(coating * (frost + layers) * _IceColor.a));
    color += _IceColor.rgb * (gloss * _GlossIntensity + sparkle * glintStrength);
    color += _RimColor.rgb * _RimColor.a * rim;
    return half4(color * _Brightness, frame.a * _Color.a) * input.color;
}

#endif
