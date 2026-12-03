// World atmosphere and look globals (ADR 0080, Game.Rendering.WorldAtmosphere). No keywords: everything is gated by
// uniforms whose unset value (0) means "off", so scenes without EnvironmentLighting render as before minus Unity fog.
//
// 1. Aerial perspective: Beer-Lambert extinction with the horizon in-scatter colour (as before, Koschmieder from the
//    preset's visibility) plus a ground haze layer whose density falls off exponentially with height:
//        sigma(y) = beta * (1 + a * exp(-(y - y0) / H))
//    integrated analytically along the view ray. The optical depth is evaluated per vertex (linear in view depth on a
//    flat triangle, like URP's ComputeFogFactor) and exponentiated per pixel: the same fragment cost as MixFog (one exp,
//    one lerp).
// 2. Tone toe for the tiers without post-processing (Low): c' = g c (c + (1 - s) p) / (c + p), the contrast variant of
//    LookGrading.Toe. The post tiers get the same function through the grading LUT (master curve) and leave s = 0 here.
// 3. Wet surfaces: _KamionWet (x wetness 0..1, y puddle share 0..1) for KamionWetSurface (World PBR / World Surface).
#ifndef KAMION_ATMOSPHERE_INCLUDED
#define KAMION_ATMOSPHERE_INCLUDED

float4 _KamionHaze;        // x beta (1/m), y ground-layer factor a, z 1 / H (1/m), w layer base height y0 (world)
float4 _KamionHazeColor;   // rgb exposed in-scatter colour (horizon)
float4 _KamionTone;        // x toe strength s (0 = off), y p, z g - 1; w exposed white clip on post tiers (0 = off)
float4 _KamionWet;         // x wetness, y puddle share, z grass variation strength (ADR 0080), w unused
float4 _KamionFarFade;     // x fade start (view depth, m), y 1 / (end - start); 0 = off (ADR 0332)

// Optical depth from the camera to a world position with an optional extra foreshortened distance
// (ADR 0330 addendum, far_field 1-4 km): uses the exact same Koschmieder + ground-haze extinction (_KamionHaze)
// as terrain and sky (ADR 0332), while FarFade stays tied to rendered viewDepth so Low far-clip does not erase
// mid-ring stands. For extraDist == 0 this is bit-identical to the baseline KamionFogTau.
half KamionFogTauExtra(float3 pw, float viewDepth, float extraDist)
{
    float hc = max((_WorldSpaceCameraPos.y - _KamionHaze.w) * _KamionHaze.z, -1.0);
    float hp = max((pw.y - _KamionHaze.w) * _KamionHaze.z, -1.0);
    float dh = hp - hc;
    float ec = exp(-hc);
    // mean of exp(-h) along the ray: (e^-hc - e^-hp) / (hp - hc)
    float m = abs(dh) > 0.02 ? (ec - exp(-hp)) / dh : ec;
    float tau = _KamionHaze.x * max(viewDepth + max(extraDist, 0.0), 0.0) * (1.0 + _KamionHaze.y * m);
    // ADR 0332 (haze-s24): the terrain stops at the main camera's far clip (900-4000 m per tier), where the physical
    // haze is only 25-55 % (V 20 km), so a crisp field met the full fog colour of the sky below the horizon (= ground
    // at infinity): a hard field/haze line. Over the last 25 % of the far clip the optical depth ramps up by 4
    // (smoothstep), standing in for the 3-20 km of land past the clip. Unset (0) = off, mirrors are inside the start.
    float f = saturate((viewDepth - _KamionFarFade.x) * _KamionFarFade.y);
    return (half)(tau + 4.0 * f * f * (3.0 - 2.0 * f));
}

// Optical depth from the camera to a world position; viewDepth = positionCS.w of a perspective camera.
half KamionFogTau(float3 pw, float viewDepth)
{
    return KamionFogTauExtra(pw, viewDepth, 0.0);
}

float _KamionDimColourDesaturation;
float _KamionSkyCapOff; // Existing physical-capture bypass.

// dimScale (ADR 0197): 1 = full ADR 0108 dim-colour desaturation; the truck exterior passes 1 - (emissive share of the
// pixel), so self-luminous signal lamps (>= 1 300 cd/m2, seen photopically) keep their R48 red / amber at night - a red
// lamp has a low luma (0.2126 R) and was pulled toward grey (stop 148,67,67 sRGB; tail lamp fully grey).
half3 KamionToneScaled(half3 c, half dimScale)
{
    if (_KamionDimColourDesaturation > 0.0 && _KamionSkyCapOff < 0.5)
    {
        half y = dot(c,half3(0.2126h,0.7152h,0.0722h));
        half amount = (half)_KamionDimColourDesaturation * dimScale * (1.0h-smoothstep(0.02h,0.25h,y));
        c = lerp(c,y.xxx,amount);
    }
    half3 k = 1.0h - (half)_KamionTone.x * (half)_KamionTone.y / (c + (half)_KamionTone.y + 1e-4h);
    return c * k * (1.0h + (half)_KamionTone.z);
}

half3 KamionTone(half3 c) { return KamionToneScaled(c, 1.0h); }

// Replaces MixFog(color, fogFactor): fogFactor carries KamionFogTau.
half3 KamionMixFog(half3 c, half tau)
{
    c = lerp(_KamionHazeColor.rgb, c, exp(-tau));
    return KamionTone(c);
}

// KamionMixFog with the ADR 0197 dim-colour scale (see KamionToneScaled).
half3 KamionMixFogScaled(half3 c, half tau, half dimScale)
{
    c = lerp(_KamionHazeColor.rgb, c, exp(-tau));
    return KamionToneScaled(c, dimScale);
}

// Rain-wet surface (parameter, not weather simulation): water in the pores darkens rough materials (asphalt, concrete,
// paving: albedo x 0.55-0.75, Lekner and Dorf 1988 give ~0.5-0.7 for wet soil / asphalt, WORKING_VALUE), a water film
// raises the smoothness of up-facing faces, and standing water fills the low spots (pool: 0..1 from the macro map).
// Walls take a third of the effect (driven rain). No effect when _KamionWet.x = 0 (one uniform branch).
void KamionWetSurface(half3 n, half pool, half puddles, half film, inout half3 albedo, inout half smooth, inout half3 tn)
{
    if (_KamionWet.x <= 0.001) return;
    half up = saturate(n.y * 2.5h - 1.25h);
    half w = (half)_KamionWet.x * lerp(0.33h, 1.0h, up);
    half porous = saturate(1.0h - smooth * 1.6h);
    albedo *= lerp(1.0h, lerp(0.82h, 0.58h, porous), w * lerp(0.4h, 1.0h, film));
    smooth = lerp(smooth, max(smooth, 0.52h), w * up * film);   // film: 1 paved, ~0.15 grass / soil (no water sheet)
    half t = 1.0h - (half)_KamionWet.y * (half)_KamionWet.x;
    half pud = smoothstep(t, t + 0.05h, pool) * up * puddles;
    smooth = lerp(smooth, 0.96h, pud);
    albedo *= 1.0h - 0.25h * pud;
    tn = normalize(lerp(tn, half3(0.0h, 0.0h, 1.0h), pud * 0.92h));
}

#endif

