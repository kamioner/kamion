// ADR 0192: lit windows at dusk / night (Kamion/World PBR _NIGHTWIN, Kamion/World Surface _FAR_FACADE).
// - Which window a pixel belongs to: the window cell centre is known in UV (atlas id texture, or the bay grid of the
//   far facades); its position on the facade comes from the screen derivatives of the (affine, per triangle) UV ->
//   position map, so every pixel of one window computes the same anchor without any mesh data. The anchor is taken
//   in object space (independent of the camera and of floating-origin shifts) and hashed on a 1 m lattice: the
//   decision is fixed per window, frame after frame (no flicker); derivative noise is ~1e-4 m, so a window sits
//   within reach of a lattice edge with p ~ 1e-4.
// - Lit or dark: windows of one flat (6 m x one storey cell) switch together (P(window | flat lit) 0.75, stray rooms
//   0.06); offices per window (ADR 0199 clock), halls by 30 m cells; stairwells alone. Shares per class come from
//   NightWindows.cs (sun elevation), the switch-on is progressive (h < p x on): no checkerboard, no global pulse.
// - Light: colour temperature per window (2700 / 3200 / 4000 K by class), luminance x 0.55-1.45 per window,
//   x pane transmission (clear glass shows the room, net curtains glow, blinds / drapes mostly block and tint).
// WORKING_VALUE shares and luminance (see NightWindows.cs).
#ifndef KAMION_NIGHT_WINDOWS_INCLUDED
#define KAMION_NIGHT_WINDOWS_INCLUDED

float4 _KamionWindows;      // share of lit windows: x flat, y office, z hall, w stairwell (already x switch-on)
float4 _KamionWindowsLum;   // x mean lit-window luminance x exposure (display units), y > 0 = on

// Float hash (Hoskins "hash without sine", 3 -> 1) of a lattice cell: no integer ops - Kamion/World Surface compiles at
// target 3.0, where uint math next to half code hit D3D11 X8000 (min-precision int). Cells are wrapped to +-4096 first
// so frac() keeps its precision.
float KamionNwHash(float3 cell, float salt)
{
    float3 p3 = frac((fmod(cell, 4096.0) + salt * float3(17.13, 31.71, 47.37)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

// Position (space of `base`) of the UV point c, from a pixel at uv; dRel* = screen derivatives of a camera-relative
// position (precise), dUv* of the UV. Degenerate (edge-on) triangles keep the pixel's own position.
float3 KamionNwAnchor(float3 base, float3 dRelX, float3 dRelY, float2 uv, float2 dUvX, float2 dUvY, float2 c)
{
    float det = dUvX.x * dUvY.y - dUvY.x * dUvX.y;
    if (abs(det) < 1e-12) return base;
    float2 d = c - uv;
    float a = (dUvY.y * d.x - dUvY.x * d.y) / det;
    float b = (-dUvX.y * d.x + dUvX.x * d.y) / det;
    return base + dRelX * a + dRelY * b;
}

float3 KamionNwColour(float cls, float u)
{
    // linear Rec.709, luminance 1: 2700 K, 3200 K, 4000 K, 4500 K (CIE daylight / Planck locus, rounded)
    const float3 k2700 = float3(1.35, 0.93, 0.52), k3200 = float3(1.25, 0.96, 0.66), k4000 = float3(1.12, 0.99, 0.85),
                k4500 = float3(1.07, 1.0, 0.92);
    if (cls < 1.5) return u < 0.62 ? k2700 : (u < 0.88 ? k3200 : k4000);
    if (cls < 2.5) return u < 0.5 ? k4000 : k2700;
    if (cls < 3.5) return u < 0.8 ? k4000 : k3200;
    return k4500;
}

// Emitted display colour of one window pixel. anchor: window centre (object space); cls 1 flat, 2 stairwell,
// 3 office, 4 hall (float); trn: pane transmission (0 frame / wall); cov: fabric coverage (tints by the albedo there).
float3 KamionNightWindowEmission(float3 anchor, float cls, float trn, float cov, float3 albedo, float pane)
{
    if (cls < 0.5 || trn <= 0.004) return 0;   // cls is a float: an int next to float math hits D3D11 X8000 (min-precision int)
    float3 w = floor(anchor);
    float hw = KamionNwHash(w, 1.0);
    // B-087: use the same object-space key as brightness and colour. At night the
    // old floor/stray mixture also undershot the clock share (stray scaled after q).
    if (cls == 3.0 && (pane <= 0.004 || hw >= _KamionWindows.y)) return 0;
    if (cls != 3.0)
    {
        float p, inLit = 0.75, stray = 0.06;
        float3 group = float3(6.0, 2.8, 6.0);
        if (cls < 1.5) p = _KamionWindows.x;
        else if (cls < 2.5) { p = _KamionWindows.w; group = float3(1.0, 1.0, 1.0); inLit = 1.0; stray = 0.0; }
        else { p = _KamionWindows.z; group = float3(30.0, 6.0, 30.0); inLit = 0.8; stray = 0.0; }
        // group lit with q so that the window share stays p: p = q inLit + (1 - q) stray
        float q = saturate((p - stray) / max(inLit - stray, 1e-3));
        float hg = KamionNwHash(floor(anchor / group), 2.0 + cls);
        bool lit = hg < q ? hw < inLit : hw < stray * saturate(p * 4.0);
        if (!lit) return 0;
    }
    float3 c = KamionNwColour(cls, KamionNwHash(w, 7.0));
    float k = 0.55 + 0.9 * KamionNwHash(w, 9.0);
    // fabric in front of the lamp passes its own colour (red drapes glow red), normalised to luminance 1
    float la = max(dot(albedo, float3(0.2126, 0.7152, 0.0722)), 0.02);
    float3 tint = lerp(float3(1, 1, 1), clamp(albedo / la, 0.0, 2.5), cov * 0.8);
    return c * tint * (trn * k * _KamionWindowsLum.x);
}

#if defined(_NIGHTWIN)
// WorldPBR declares the textures after this include. Expand at its call site,
// where auv, ts (ID grid) and farRows are available. Both transmission maps
// have twice the ID resolution. Keep filtered light, veto opaque office texels.
#define KAMION_NW_PANE_TX int2(auv * (2.0 * ts.zw))
#define KamionNightWindow(anchor, cls, trn, cov, albedo) \
    KamionNightWindowEmission(anchor, cls, trn, cov, albedo, (cls) == 3.0 ? \
        (farRows ? LOAD_TEXTURE2D(_KamionNightFarT, KAMION_NW_PANE_TX).r \
                 : LOAD_TEXTURE2D(_KamionNightAtlasT, KAMION_NW_PANE_TX).r) : 1.0)
#endif

#endif
