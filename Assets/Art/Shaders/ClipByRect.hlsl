// ClipByRect — Shader Graph Custom Function
// 用于 Sprite-Lit-Clipped Shader Graph 中的矩形裁剪。
// ClipRect 格式: (xMin, yMin, xMax, yMax) 世界坐标。
// 返回 ClipAlpha: 1.0 在矩形内, 0.0 在矩形外。

void ClipByRect_float(float2 WorldPos, float4 ClipRect, float Enabled, out float ClipAlpha)
{
    if (Enabled < 0.5)
    {
        ClipAlpha = 1.0;
        return;
    }
    float2 inside = step(ClipRect.xy, WorldPos) * step(WorldPos, ClipRect.zw);
    ClipAlpha = inside.x * inside.y;
}

void ClipByRect_half(half2 WorldPos, half4 ClipRect, half Enabled, out half ClipAlpha)
{
    if (Enabled < 0.5)
    {
        ClipAlpha = 1.0;
        return;
    }
    half2 inside = step(ClipRect.xy, WorldPos) * step(WorldPos, ClipRect.zw);
    ClipAlpha = inside.x * inside.y;
}
