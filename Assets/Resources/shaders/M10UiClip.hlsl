#ifndef M10_UI_CLIP_INCLUDED
#define M10_UI_CLIP_INCLUDED

half4 M10ClipCanvas(half4 color, float2 localPosition)
{
    #if defined(UNITY_UI_CLIP_RECT)
        float2 inside = min(localPosition - _ClipRect.xy, _ClipRect.zw - localPosition);
        float2 pixel = max(fwidth(localPosition), 0.00001);
        float2 softness = float2(_UIMaskSoftnessX, _UIMaskSoftnessY);
        float2 coverage = saturate(inside / (pixel * max(1.0, softness + 1.0)));
        color.a *= coverage.x * coverage.y;
    #endif
    #if defined(UNITY_UI_ALPHACLIP)
        clip(color.a - 0.001h);
    #endif
    return color;
}

#endif
