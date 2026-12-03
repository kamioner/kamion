// TRAKT exterior (track A7): one opaque PBR shader for the Paint / Trim / Metal / Lights atlas slots.
// Contract: art-source/truck/exterior/export/truck_exterior_manifest.json "shader_contract".
// - _CMap: RGB albedo (sRGB), A roughness. _NMap: tangent normal (OpenGL +Y). _MMap: R AO, G dirt mask, B metallic
//   (Paint: B = paint mask). Paint: albedo = C.rgb * _PaintColor where the paint mask is set; TRAKT wordmark from the
//   decal atlas on uv1. Dirt: lerp to _DirtColor by M.g * _Dirt; dust is dielectric and rougher.
// - Lights slot (_KAMION_TRUCK_LAMPS): emission = _TruckLightState[uv2.x] (RGB luminance / _TruckLightNitsScale, written by
//   TruckLights) * _TruckLightNitsScale * uv2.y * _KamionExposure, decoded in float (EnvironmentLighting). Lamps are therefore in the same
//   exposed units as the sun and sky: a DRL is bright, a tail lamp is a dim red by day, both read correctly at dusk.
//   Display limits: DRL = luminance shoulder (ADR 0115); all other groups = hue-preserving max-channel shoulder (ADR 0178),
//   taken at the group's reference level from the state alpha where set (ADR 0197: stop : tail kept after the limit).
// - Lighting: URP UniversalFragmentPBR (main light + cascaded shadows, SH ambient x AO, reflection probe / custom
//   environment). Tyre deflection: renderers with rendering layer bit 8 (TruckVisualRig.TyreRenderingLayer, the wheel
//   meshes, origin = wheel centre) or bit 9 (TrailerVisualRig.TyreRenderingLayer, trailer wheels) are flattened in the vertex shader at _KamionTyreFlatRadius below the wheel centre
//   (world down) - the free-radius model tyre (0.538 m) on a 0.51 m physics rolling radius otherwise sinks ~2.8 cm into
//   the road. All passes (colour, shadow, depth) use the same displaced position.
// - Clear coat (Paint slot, review r3 E1): a second, smooth dielectric GGX layer (F0 0.04, _ClearCoatRoughness) over the
//   base paint, as in URP Complex Lit but without its extra variants: base * (1 - Fc) + coat env reflection * Fc (reflection
//   probe / environment, AO as specular occlusion) + coat sun highlight. Mask = paint mask * (1 - dust): dust sits on top
//   of the lacquer. Global _KamionClearCoatOff (QualityProfile.clearCoat false -> 1) is the tier switch. Optional metallic
//   flake (_Flake, off for the fleet white): mip-faded sparkle in the base specular, for dark metallic liveries.
// - Coated paint (ADR 0038, review r4 E1): under the coat the pigmented base is a rough scatterer, not a second glossy
//   plastic: its own specular lobe is widened to _CoatedBaseRoughness (the 0.36 base lobe was the "grey plastic" sheen).
//   The coat normal carries an orange-peel ripple (vehicle-frame position, ~6 mm wavelength, slope _OrangePeel) that fades
//   into the coat roughness once a ripple is below a pixel; the coat reflection gets a horizon occlusion (no sky through
//   the body). Solid fleet white -> no flake (manifest liveries.white).
// - Road grime (ADR 0038, review r4 E4): coverage = _Dirt x (baked M.g + procedural). Procedural part in the vehicle
//   frame published by ContactShadowCaster (globals _KamionGrime*, slot = renderer user value 1..4): height above the
//   wheel-contact plane (wavy top edge at _GrimeHeight), wheel-arch spray rings around each axle (biased rearwards),
//   vertical streak noise, x cavity (1 - AO). Heavier on non-paint slots (chassis, tanks) and on the wheels (radial
//   sidewall dust). Without a frame (slot 0) only the baked mask is used. Tier switch _KamionGrimeDetailOff (1 = height
//   gradient only, no arch loop / streak noise).
// - r6 (ADR 0038 addendum): coat env through KamionVehicleEnv.hlsl (analytic ground below the horizon on Low/Medium),
//   orange-peel lobe added in alpha, fp16-safe coat GGX, curtain soiling model (_CurtainGrime, trailer object frame).
// - ADR 0182: rear-face soiling model (_RearGrime, trailer vehicle frame) replaces the baked mask on the rear doors, the
//   portal posts and the contour tapes (trailer object frame; door leaves = rendering layer bit 11): wake film densest at the bottom, dirt held at the hinge posts and the centre seal,
//   gravity runoff from the header and below the hinges, per-leaf seeds (the two leaves differ). Same on every tier.
Shader "Kamion/Truck Exterior"
{
    Properties
    {
        _CMap ("Albedo (RGB sRGB) + roughness (A)", 2D) = "white" {}
        _NMap ("Normal (OpenGL +Y)", 2D) = "bump" {}
        _MMap ("Mask (R AO, G dirt, B metallic / paint mask)", 2D) = "white" {}
        _DecalMap ("Decal atlas (uv1, Paint only)", 2D) = "black" {}
        _NormalStrength ("Normal strength", Range(0, 2)) = 1
        [Toggle] _IsPaint ("Paint slot (B = paint mask, decal on uv1)", Float) = 0
        _PaintColor ("Paint colour (linear)", Color) = (0.78, 0.785, 0.78, 1)
        _PaintRoughness ("Paint base roughness (under the clear coat)", Range(0, 1)) = 0.36
        _ClearCoat ("Clear coat amount", Range(0, 1)) = 1
        _ClearCoatRoughness ("Clear coat perceptual roughness", Range(0.02, 0.5)) = 0.08
        _Flake ("Metallic flake (0 = solid paint)", Range(0, 1)) = 0
        _FlakeScale ("Flake cells per atlas UV", Float) = 2500
        _PaintMetallic ("Paint metallic", Range(0, 1)) = 0
        _DecalColor ("Decal colour (linear)", Color) = (0.1, 0.104, 0.11, 1)
        _DecalMetallic ("Decal metallic", Range(0, 1)) = 1
        _DecalRoughness ("Decal roughness", Range(0, 1)) = 0.3
        _DirtColor ("Dirt colour (linear)", Color) = (0.15, 0.135, 0.11, 1)
        _GrazingDust ("Grazing dust film (ADR 0340): optical depth of the dust layer at _Dirt = 1, seen along the normal; 0 = off", Range(0, 0.6)) = 0.12
        _Dirt ("Dirt amount (0 washed, 0.5 fleet, 1 very dirty)", Range(0, 1)) = 0.5
        _CoatedBaseRoughness ("Base roughness under a full clear coat", Range(0, 1)) = 0.6
        _OrangePeel ("Orange peel slope (coat normal)", Range(0, 0.05)) = 0.012
        _GrimeHeight ("Road grime height above the wheel contact (m)", Range(0, 2)) = 0.8
        _GrimeChassis ("Grime multiplier on non-paint slots", Range(0, 3)) = 1.3
        _CurtainGrime ("Curtain soiling model: on, bottom y, top y, rear z (object space m; 0 = off)", Vector) = (0, 1.31, 3.88, -12)
        _CurtainAxles ("Curtain soiling: axle z (object space m) x3", Vector) = (-6.32, -7.63, -8.94, 0)
        _CurtainPosts ("Curtain soiling: post pitch, first post from rear, streak strength, overall scale", Vector) = (3.4, 0, 0.22, 0.7)
        _RearGrime ("Rear-face soiling (ADR 0182): on, rear z, door bottom y, door top y (trailer object frame m; 0 = off)", Vector) = (0, -12, 1.335, 3.865)
        _RearGrime2 ("Rear-face soiling: door half width, amount, non-paint scale, -", Vector) = (1.135, 0.85, 0.6, 0)
        _RearGrime3 ("Rear-face soiling: door hinge pivot |x|, y, z in the trailer frame (leaves: rendering layer bit 11)", Vector) = (1.147, 2.6, -12.014, 0)
        _RearGrimeColor ("Rear-face deposit colour (linear) and max coverage (a) - dried road spray (ADR 0182 r5)", Color) = (0.17, 0.13, 0.08, 0.7)
        [Toggle(_KAMION_TRUCK_LAMPS)] _Lamps ("Lamp emission from uv2 (Lights slot)", Float) = 0
        _DrlHighlightShoulder ("DRL exposed HDR highlight shoulder (0 = off)", Range(0, 2)) = 0.8
        _LampHueKnee ("Signal lamps: hue-preserving shoulder knee (max channel, exposed units)", Range(0, 2)) = 0.4
        _LampHueCeiling ("Signal lamps: hue-preserving ceiling of max(r,g,b) (0 = off)", Range(0, 4)) = 0.8
        _LensDetail ("Lamp lens optics from uv1 (ADR 0181; 0 = flat lenses)", Range(0, 1)) = 1
        _PlateIllum ("Number plate luminance / plate lamp luminance at the top edge (ADR 0181, 0197)", Range(0, 0.1)) = 0.006
        _PlateDisplayMax ("Number plate: display shoulder of the lit plate, exposed luminance (ADR 0297; 0 = off)", Range(0, 2)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _CMap_ST;
            float4 _CMap_TexelSize;   // ADR 0181 r2: lens chamber inset of the atlas lookup (KamionLensInsetUV)
            float4 _PaintColor, _DecalColor, _DirtColor;
            float _NormalStrength, _IsPaint, _PaintRoughness, _PaintMetallic, _DecalMetallic, _DecalRoughness, _Dirt, _Lamps;
            float _ClearCoat, _ClearCoatRoughness, _Flake, _FlakeScale;
            float _DrlHighlightShoulder;
            float _LampHueKnee, _LampHueCeiling;
            float _LensDetail, _PlateIllum;   // ADR 0181
            float _PlateDisplayMax;           // ADR 0297
            float _CoatedBaseRoughness, _OrangePeel, _GrimeHeight, _GrimeChassis;
            float4 _CurtainGrime, _CurtainAxles, _CurtainPosts, _RearGrime, _RearGrime2, _RearGrime3, _RearGrimeColor;
            float _GrazingDust;               // ADR 0340
        CBUFFER_END
        float _KamionTyreFlatRadius;          // global (TruckVisualRig: tractor physics rolling radius 0.51 m), 0 = off
        float _KamionTrailerTyreFlatRadius;   // global (TrailerVisualRig: trailer physics rolling radius 0.515 m), 0 = off

        // ADR0087 candidate: bit10 is an explicit DOOR_L/R renderer semantic (all3LODs), bit0 stays set.
        // A shallow stamped-panel crown missing from the exactly planar source FBX/normal atlas.
        // 3.6mm/.65m and <1degree slope are qualitative WORKING_VALUE, not measured photo depth.
        // Door-object coordinates follow its hinge, cab suspension and world rebase; no world-position mask.
        float _KamionDoorCrownOff; // diagnostic ablation only; default0, no material/keyword variant
        float3 KamionDoorCrownGradient(float3 pOS, float3 normalOS, float paintMask, uint renderingLayer)
        {
            if (_KamionDoorCrownOff > 0.5 || (renderingLayer & (1u << 10)) == 0u || paintMask < 0.001)
                return float3(0,0,0);
            // Hinges from the source manifest: height1.6m, forward4.8902m; flat exterior skin at localx0.
            float2 uv = (pOS.zy - float2(-1.7402, -0.315)) / float2(1.3, 0.65);
            if (any(uv <= 0.0) || any(uv >= 1.0)) return float3(0,0,0);
            float skin = (1.0 - smoothstep(0.002, 0.008, abs(pOS.x))) * smoothstep(0.90, 0.98, abs(normalOS.x));
            float2 sn = sin(PI * uv), cs = cos(PI * uv);
            // h=A*sin(pi*u)^2*sin(pi*v)^2: both height and derivative are zero at every patch boundary.
            float2 derivative = 0.0036 * (2.0 * PI) * sn * cs * sn.yx * sn.yx / float2(1.3, 0.65);
            return float3(0, derivative.y, derivative.x) * (skin * saturate(paintMask));
        }

        // Loaded-tyre contact patch: clamp the part of the tyre below the contact plane onto it.
        // Rendering layer bit 8 = tractor wheels, bit 9 = trailer wheels (different tyre size, different rolling radius).
        float3 KamionTyreFlatten(float3 positionWS)
        {
            uint layer = GetMeshRenderingLayer();
            float r = (layer & (1u << 8)) != 0u ? _KamionTyreFlatRadius : ((layer & (1u << 9)) != 0u ? _KamionTrailerTyreFlatRadius : 0.0);
            if (r > 0.0)
            {
                float floorY = UNITY_MATRIX_M._m13 - r;
                positionWS.y = max(positionWS.y, floorY);
            }
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma shader_feature_local _KAMION_TRUCK_LAMPS
            #pragma multi_compile_fog
            #define _NORMALMAP 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "KamionLampPools.hlsl"
            #include "Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl"   // ADR 0080 height haze, Low tone toe, wetness
            #include "KamionVehicleEnv.hlsl"
            #include "KamionToeParity.hlsl"
            #include "Assets/_Project/Rendering/Shaders/KamionLampLens.hlsl"   // ADR 0181 lens optics (Lights slot, uv1 lens frame)

            TEXTURE2D(_CMap); SAMPLER(sampler_CMap);
            TEXTURE2D(_NMap);
            TEXTURE2D(_MMap);
            TEXTURE2D(_DecalMap); SAMPLER(sampler_DecalMap);
            TEXTURE2D(_TruckLightState); SAMPLER(sampler_point_clamp);
            // Lamp-state texture width (texel x = light group id). ADR 0197: 32 (ids 16 TAIL / 17 STOP of the trailer).
            // Must equal LampPhotometry.StateTexels (TruckLights writes it).
            #define KAMION_LAMP_TEXELS 32.0
            float _KamionExposure;
            float _TruckLightNitsScale; // TruckLights: nits per RGBAHalf encoded unit
            float3 TruckLampRadiance(float3 encoded)
            {
                // Keep both operations in float; expanding to nits in half would overflow before exposure.
                return encoded * (_TruckLightNitsScale * _KamionExposure);
            }
            // ADR 0115: local display calibration for the DRL guide only. Fixed low nits made the guide look unlit in sun,
            // while the D23 hard white clip erased the overcast guide. A luminance shoulder retains hue and the existing
            // emitter mask, before fp16 conversion and MSAA. WORKING_VALUE in exposed scene units, not lamp photometry.
            float3 TruckDrlHighlight(float3 radiance, float shoulder)
            {
                if (shoulder <= 0.0) return radiance;
                float y = max(dot(radiance, float3(0.2126, 0.7152, 0.0722)), 0.0);
                return radiance / (1.0 + y / max(shoulder, 1e-5));
            }
            // ADR 0178: hue-preserving limit for every non-DRL lamp group. The exposed radiance of a red / amber lamp at dusk is
            // 10-100x the display range; the per-channel D23 clip (0.7 High, 1.0 Low) and the High lum-vs-sat desaturation then
            // push the secondary channels up until the core is white. One common RGB scale bounds max(r,g,b): identity up to
            // the knee, then a rational shoulder that approaches the ceiling. Channel ratios (chromaticity) are untouched.
            // ceiling <= knee or <= 0 disables it. Lamp pixels only (_KAMION_TRUCK_LAMPS, uv2 group != 0). WORKING_VALUEs.
            // ADR 0197: the common scale is taken at r = max(refMax, m), refMax = the exposed max channel of the group's
            // brightest state (state texel alpha, LampPhotometry.LimiterReferenceNits). Every state of the group then shares
            // one gain and keeps its linear ratio to that state: tail stays 1 / 15.4 of the stop after the limit (UN R148
            // 4.8.11 >= 5 : 1; the per-pixel limit gave 1 : 1 at dusk). refMax = 0 is ADR 0178. Output max channel is still
            // <= ceiling (m <= r). Mirrors LampPhotometry.HueLimitScale (plain C#, tools/lamp-check).
            float3 TruckLampHueLimitRef(float3 radiance, float refMax, float knee, float ceiling)
            {
                if (ceiling <= 0.0 || ceiling <= knee) return radiance;
                float m = max(max(radiance.r, radiance.g), radiance.b);
                float r = max(refMax, m);
                if (r <= knee) return radiance; // identity below the knee (review O1)
                float over = max(r - knee, 0.0);
                float limited = min(r, knee) + over / (1.0 + over / (ceiling - knee));
                return radiance * (limited / max(r, 1e-6));
            }
            float3 TruckLampHueLimit(float3 radiance, float knee, float ceiling)
            {
                return TruckLampHueLimitRef(radiance, 0.0, knee, ceiling);
            }
            float _KamionClearCoatOff;
            half4 _CabShadowLift;   // cab-view local shadow lift (CabInteriorLighting; 0 outside the cab view)
            // Grime vehicle frames (ContactShadowCaster): per slot right / up / forward with w = -dot(axis, origin); origin on
            // the wheel-contact plane. Axles: x = forward offset, y = wheel-centre height, z = radius, w = 1 valid.
            float4 _KamionGrimeRight[4], _KamionGrimeUp[4], _KamionGrimeFwd[4];
            float4 _KamionGrimeAxle[16];
            float _KamionGrimeDetailOff;   // tier switch (QualityProfileApplier): 0 = full (unset global), 1 = height only

            float KHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float KNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(KHash(i), KHash(i + float2(1, 0)), f.x), lerp(KHash(i + float2(0, 1)), KHash(i + float2(1, 1)), f.x), f.y);
            }

            // Procedural road grime 0..~1 in the vehicle frame lp (x right, y height above contact, z forward).
            half KamionGrime(float3 lp, uint slot, half detail)
            {
                float h = lp.y;
                // Wavy top edge: 1D noise along the body (~0.6 m features), +-25 %.
                float edge = _GrimeHeight * (0.75 + 0.5 * KNoise(float2(lp.z * 1.7 + lp.x * 0.9, 3.1)));
                edge = max(edge, 0.05);
                // Solid band up to ~40 % of the edge, fading to the edge, then a light dust film up to twice the edge.
                half g = 1.0 - smoothstep(0.4 * edge, edge, h);
                g += 0.18 * (1.0 - smoothstep(edge, 2.0 * edge, h));
                if (detail > 0.5)
                {
                    half arch = 0;
                    [unroll] for (uint k = 0u; k < 4u; k++)
                    {
                        float4 A = _KamionGrimeAxle[(slot - 1u) * 4u + k];
                        float dz = lp.z - A.x, dy = h - A.y;
                        float d = sqrt(dz * dz + dy * dy);
                        // Ring just outside the tyre (inner arch, mudguard, step), wider and stronger behind the wheel.
                        half behind = saturate(0.5 - dz / max(A.z, 0.1));
                        half ring = saturate(1.0 - abs(d - A.z - 0.1) / (0.25 + 0.3 * behind)) * (0.55 + 0.45 * behind);
                        arch = max(arch, ring * A.w);
                    }
                    g = max(g, arch);
                    // Vertical streaks / splatter (8 cm across, 0.7 m tall), faded to its mean below a pixel.
                    float2 q = float2((lp.z + lp.x) * 12.0, h * 1.4);
                    half fw = saturate(1.5 - 24.0 * max(fwidth(lp.z), fwidth(lp.x)));
                    half n = 0.65 * KNoise(q) + 0.35 * KNoise(q * 2.7 + 5.3);
                    g *= lerp(1.0, 0.55 + 0.9 * n, fw);
                }
                return g;
            }

            // Curtain soiling (review r6 T-N1: the baked mask put a dark blotchy "mould" on the rear third, 1.5-2.5 m up).
            // A PVC curtain gets dirty from where the dirt comes from, at low frequency only (no texel noise on the face):
            // (1) tyre spray band along the curtain bottom, 0.3-0.5 m with an undulating top edge (>= 1.5 m wavelength),
            //     densest ~0.9 m behind each axle and from the bogie to the rear end; (2) the wake film of the rear 1.3 m
            //     (low-pressure zone behind the box), heavier low; (3) runoff streaks down from the roof rail at the posts
            //     behind the curtain, fading over 1.3 m, energy-preserving when narrower than a pixel. Object space = the
            //     trailer frame (origin on the ground below the kingpin, +Z forward). Values WORKING_VALUE.
            half CurtainGrime(float3 os, half detail)
            {
                float hb = os.y - _CurtainGrime.y;
                float H = max(_CurtainGrime.z - _CurtainGrime.y, 0.5);
                float edge = lerp(0.30, 0.50, KNoise(float2(os.z * 0.55, 7.3)));
                half along = 0.45;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float dz = (os.z - (_CurtainAxles[k] - 0.9)) / 1.3;
                    along = max(along, exp(-dz * dz));
                }
                along = max(along, 0.85 * smoothstep(_CurtainAxles.z - 0.6, _CurtainAxles.z - 1.6, os.z));
                half spray = along * ((1.0 - smoothstep(0.55 * edge, edge, hb)) + 0.15 * (1.0 - smoothstep(edge, 1.6 * edge, hb)));
                float dr = os.z - _CurtainGrime.w;
                half wake = (1.0 - smoothstep(0.0, 1.3, dr)) * (0.18 + 0.22 * (1.0 - saturate(hb / H)));
                half g = max(spray, wake);
                if (detail > 0.5)
                {
                    float pitch = max(_CurtainPosts.x, 0.5);
                    float dzp = abs(frac((dr - _CurtainPosts.y) / pitch + 0.5) - 0.5) * pitch;
                    float width = max(0.08, fwidth(os.z) * 1.5);
                    half streak = saturate(exp(-dzp * dzp / (width * width)) * (0.08 / width));
                    half down = 1.0 - smoothstep(0.0, 1.3, _CurtainGrime.z - os.y);
                    g = max(g, streak * down * _CurtainPosts.z);
                }
                return g * _CurtainPosts.w;
            }

            // ADR 0182 (review s18 0175 P2: the baked door dirt was one noise cloud, identical on both leaves, with a hard
            // upper edge; the tapes were spotless; Low was paler than High). Rear-face soiling in the vehicle frame lp
            // (trailer object frame: x right, y above the ground, z forward; rear face at _RearGrime.y). Sources, as on photos of
            // box / curtain trailers: (1) the wake behind the box pulls the tyre spray onto the rear face - a film densest at
            // the sill, fading up with an undulating edge; (2) dirt held along the hinge posts and the centre seal (edge
            // vortices, rubber); (3) cavities (baked AO) under the grooves, guides and straps; (4) gravity runoff - streaks
            // washed down from the header by rain, short dark runs under the hinge straps. Each leaf has its own seed and
            // amount. Streaks are energy-preserving below a pixel (no shimmer, Low = High in the mean). WORKING_VALUE.
            half RearGrime(float3 lp, half ao)
            {
                float y0 = _RearGrime.z, y1 = _RearGrime.w, hw = max(_RearGrime2.x, 0.3);
                bool right = lp.x >= 0.0;
                float seed = right ? 3.7 : 11.3;
                half leaf = right ? 1.0 : 0.82;
                float ax = abs(lp.x);
                float u = saturate(ax / hw);
                float hb = lp.y - y0;
                float H = max(y1 - y0, 0.5);
                // (1) wake film with an undulating top (~0.7 m features) and broad blotches (~0.3 m)
                float topVar = 0.7 + 0.6 * KNoise(float2(lp.x * 1.4 + seed, 1.7));
                half film = 1.05 * exp(-max(hb, 0.0) / (0.85 * topVar)) + 0.10;
                film *= 0.8 + 0.4 * KNoise(float2(lp.x * 3.1 + seed * 2.0, lp.y * 2.3));
                // after3 render loop: the film read as a faint gradient. Spray settles in vertical runs (water carries it down
                // before it dries): vertically stretched modulation, ~6 cm across x ~0.6 m tall, fading out by ~1 m.
                // Mean-preserving (noise mean 0.5); faded out when a run is under ~3 px wide (no shimmer at distance / on Low).
                half runs = saturate(1.0 - hb / 1.1) * saturate(1.5 - fwidth(lp.x) * 16.0 * 3.0);
                film *= 1.0 + 0.5 * (KNoise(float2(lp.x * 16.0 + seed * 3.0, lp.y * 1.6)) - 0.5) * runs;
                // (2) hinge posts and centre seal
                float e = 1.0 - u;
                half edge = 0.30 * exp(-e * e / 0.006) + 0.22 * exp(-u * u / 0.0025);
                edge *= 0.55 + 0.45 * saturate(1.0 - hb / H);
                // (3) cavities
                half cav = 0.45 * (1.0 - ao);
                // B-083: a continuous spray film at and below the sill, with fine variation around its mean.
                // The old threshold on 1 cm cells gave the sill and R70 panels hard camouflage patches.
                half sw = 1.0 - smoothstep(0.0, 0.14, hb);
                float2 sprayUV = lp.xy * 160.0 + seed * 7.0;
                half spAa = saturate(1.5 - 3.0 * max(fwidth(sprayUV.x), fwidth(sprayUV.y)));
                film += sw * (0.18 + 0.16 * (KNoise(sprayUV) - 0.5) * spAa);
                // (4) runoff (review s19 P1-3: the even 7.5 cm rhythm read as corrugated sheet / curtain). A sparse set of
                // 7.5 cm columns carries a streak: clustered at the hinges and the centre seal, rare in the open panel,
                // patchy along the panel (low-frequency cluster noise); length 15-70 % of the door height, broken runs,
                // random width 0.6-2.6 cm; ~25 % are washed (lighter than their surroundings).
                const float pitch = 0.075;
                float col = floor(lp.x / pitch);
                float r1 = KHash(float2(col, seed)), r2 = KHash(float2(col + 17.0, seed * 1.9)), r3 = KHash(float2(col - 5.0, seed + 5.1));
                float r4 = KHash(float2(col + 41.0, seed * 0.7));
                float cu = saturate((col + 0.5) * pitch / hw * (right ? 1.0 : -1.0));
                half pCarry = (0.03 + 0.18 * smoothstep(0.78, 0.95, cu) + 0.16 * (1.0 - smoothstep(0.04, 0.16, cu)))
                            * (0.4 + 1.2 * KNoise(float2(col * 0.31 + seed, 0.5)));
                float w0 = 0.006 + 0.020 * r4 * r4;
                float width = max(w0, fwidth(lp.x) * 1.5);
                float dx = lp.x - (col + 0.25 + 0.5 * r3) * pitch;
                half across = exp(-dx * dx / (width * width)) * (w0 / width);
                float fromTop = y1 - lp.y;
                float len = H * (0.15 + 0.55 * r2);
                half fromHeader = saturate(fromTop / 0.04) * (1.0 - smoothstep(0.55 * len, len, fromTop))
                                * smoothstep(0.22, 0.42, KNoise(float2(col * 3.7 + seed, lp.y * 5.0)));
                half streak = step(r1, pCarry) * fromHeader * (0.22 + 0.30 * r2) * (frac(r1 * 7.31 + r3) < 0.25 ? -0.7 : 1.0);
                // Short runs anchored to the underside of individual hinge straps (trailer_build.py).
                float hingeIndex = clamp(ceil((lp.y - 1.525) / 0.75), 0.0, 3.0);
                float hingeY = min(1.525 + 0.75 * hingeIndex, 3.675);
                float below = hingeY - lp.y;
                float hingeSeed = KHash(float2(hingeIndex, seed));
                float hingeDx = ax - (hw - lerp(0.06, 0.15, hingeSeed));
                float hingeWidth = max(0.012, fwidth(lp.x) * 1.5);
                half hinge = exp(-hingeDx * hingeDx / (hingeWidth * hingeWidth)) * (0.012 / hingeWidth)
                           * smoothstep(0.0, 0.025, below) * (1.0 - smoothstep(0.05, lerp(0.10, 0.24, hingeSeed), below));
                return max(leaf * (film + edge + cav) + streak * across + 0.28 * hinge, 0.0) * _RearGrime2.y;
            }

            // GGX specular of one smooth dielectric layer for the main light (D * Vis * F * NdotL), Unity light units.
            half3 CoatDirect(Light L, half3 n, half3 v, half rough, half F0)
            {
                // r6: float, not half. With alpha^2 ~ 4e-5 the half term NoH^2 (a2 - 1) + 1 cancels to ~0 or below at the
                // highlight centre and the peak (~1 / a2) overflows half: inf / NaN = the black blotches on the sun-grazed
                // cab side and curtain top at low sun (already speckled before; a sharper coat made them solid). On phone
                // GPUs half is real fp16, so the fix matters more there. The alpha floor 0.01 is the sun disc (0.53 deg)
                // seen as an area light: a mirror cannot concentrate the sun below its own angular size.
                float3 h = SafeNormalize(float3(L.direction) + float3(v));
                float NoH = saturate(dot(float3(n), h)), NoL = saturate(dot(n, L.direction)), LoH = saturate(dot(float3(L.direction), h));
                float a = max(rough * rough, 0.01), a2 = a * a;
                float d = 1.0 - NoH * NoH * (1.0 - a2);
                float F = F0 + (1.0 - F0) * Pow4(1.0 - LoH) * (1.0 - LoH);
                // Normalised GGX * Kelemen visibility (as URP DirectBRDFSpecular), * PI because Unity lights carry no 1/PI.
                float spec = a2 / (4.0 * d * d * max(0.1, LoH * LoH));
                return L.color * (half)min(spec * F * NoL * L.distanceAttenuation * L.shadowAttenuation, 2048.0);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv01 : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                float2 uv2 : TEXCOORD5;
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 pw = KamionTyreFlatten(TransformObjectToWorld(v.positionOS.xyz));
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                float4 pcs = TransformWorldToHClip(pw);
                o.positionCS = pcs;
                o.positionWS = pw;
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv01 = float4(v.uv0, v.uv1);
                o.uv2 = v.uv2;
                o.fogFactor = KamionFogTau(pw, pcs.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv01.xy;
            #if defined(_KAMION_TRUCK_LAMPS)
                // Keep the mip footprint of the original atlas interpolation. Neighbouring lanes may clamp
                // to different chambers, so differentiating the clamped UV can fetch a contaminated coarse mip.
                float2 atlasDx = ddx(uv);
                float2 atlasDy = ddy(uv);
                if (_LensDetail > 0.5) uv = KamionLensInsetUV(uv, i.uv01.zw, _CMap_TexelSize.zw, atlasDx, atlasDy);
                half4 c = SAMPLE_TEXTURE2D_GRAD(_CMap, sampler_CMap, uv, atlasDx, atlasDy);
                half4 m = SAMPLE_TEXTURE2D_GRAD(_MMap, sampler_CMap, uv, atlasDx, atlasDy);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_NMap, sampler_CMap, uv, atlasDx, atlasDy), _NormalStrength);
            #else
                half4 c = SAMPLE_TEXTURE2D(_CMap, sampler_CMap, uv);
                half4 m = SAMPLE_TEXTURE2D(_MMap, sampler_CMap, uv);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NMap, sampler_CMap, uv), _NormalStrength);
            #endif

                uint renderingLayer = GetMeshRenderingLayer();
                half isTyre = (renderingLayer & ((1u << 8) | (1u << 9))) != 0u ? 1.0 : 0.0;
                uint slot = unity_RendererUserValue;
                bool hasFrame = slot >= 1u && slot <= 4u;
                float3 lp = i.positionWS;
                if (hasFrame)
                {
                    float3 pw = i.positionWS;
                    lp = float3(dot(pw, _KamionGrimeRight[slot - 1u].xyz) + _KamionGrimeRight[slot - 1u].w,
                                dot(pw, _KamionGrimeUp[slot - 1u].xyz) + _KamionGrimeUp[slot - 1u].w,
                                dot(pw, _KamionGrimeFwd[slot - 1u].xyz) + _KamionGrimeFwd[slot - 1u].w);
                }
                half3 albedo = c.rgb;
                half rough = c.a;
                half metal = m.b;
                half coat = 0;
                if (_IsPaint > 0.5)
                {
                    half paint = m.b;
                    coat = paint * _ClearCoat * (1.0 - _KamionClearCoatOff);
                    albedo = lerp(albedo, albedo * _PaintColor.rgb, paint);
                    rough = lerp(rough, _PaintRoughness, paint);
                    // Pigmented base under the lacquer: a wide lobe, the gloss belongs to the coat.
                    rough = lerp(rough, max(rough, _CoatedBaseRoughness), coat);
                    metal = _PaintMetallic * paint;
                    half4 d = SAMPLE_TEXTURE2D(_DecalMap, sampler_DecalMap, i.uv01.zw);
                    albedo = lerp(albedo, _DecalColor.rgb, d.a);
                    metal = lerp(metal, _DecalMetallic, d.a);
                    rough = lerp(rough, _DecalRoughness, d.a);
                }
                half outerLens = 0;   // ADR 0181 r2: smooth outer lens (excluded from the gloss-trim env term below)
            #if defined(_KAMION_TRUCK_LAMPS)
                // B-063: the moulded housing has a neutral material. Use its authored values even when
                // the coarse atlas mip includes texels from an adjacent coloured optical surface.
                if (i.uv2.y < -0.5)
                {
                    albedo = half3(0.025h, 0.025h, 0.027h);
                    rough = 0.45h;
                }
                // ADR 0181: lens optics under the dirt film - gasket, pillow / flute / Fresnel relief, emitter cups, reflex cubes.
                KamionLens lens = KamionLensEval(i.uv01.zw);
                if (_LensDetail < 0.5) { lens.shade = 1; lens.slope = 0; lens.hdr = 1; lens.disp = 1; }
                albedo *= lens.shade;
                // ADR 0181 r2 (review s20 P2-4): the optics sit behind a smooth PMMA outer lens. Relief stays in the albedo
                // (inner layer); the specular sees the flat outer surface - a glossy clear lens with the sky in it, which
                // the road film below (grime, later in this pass) roughens again. Plate keeps its own normal / roughness.
                if (_LensDetail > 0.5 && lens.style > 0.5 && lens.style < 4.5)
                {
                    nTS = half3(0, 0, 1);
                    rough = (half)0.2;   // WORKING_VALUE: a clean PMMA lobe, widened by the road film below
                    outerLens = 1;
                }
            #endif
                half grime = m.g;
                if (hasFrame)
                {
                    half proc;
                    if (isTyre > 0.5)
                    {
                        // Sidewall dust: radial (rotation invariant), heaviest at the tread shoulder; rim gets brake dust.
                        float rr = length(i.positionWS - float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23));
                        proc = 0.55 + 0.45 * smoothstep(0.25, 0.5, rr);
                    }
                    else
                        proc = KamionGrime(lp, slot, 1.0 - _KamionGrimeDetailOff) * (_IsPaint > 0.5 ? 1.0 : _GrimeChassis);
                    // Gloss trim (baked roughness < ~0.3: piano-black mask, lamp surrounds) sheds the light dust film: the
                    // chassis-weighted film (x _GrimeChassis) turned the gloss-black TRAKT mask matte grey (ADR 0047 r2).
                    // Only above the spray band: in the solid band and the wheel arches (polished tanks, chrome steps,
                    // lamp lenses at bumper height) wet road spray sticks to gloss surfaces too (ADR 0047 r3).
                    if (_IsPaint < 0.5 && isTyre < 0.5)
                    {
                        half shed = lerp(0.25, 1.0, smoothstep(0.18, 0.42, c.a));
                        half spray = 1.0 - smoothstep(0.5 * _GrimeHeight, 1.1 * _GrimeHeight, lp.y);
                        proc *= lerp(shed, 1.0, spray);
                    }
                    // AO still controls cavity retention. The whole recessed tread has low AO;
                    // its raised metal faces must shed independently of that broad cavity shadow.
                    half exposedMetalTop = _IsPaint < 0.5 ? m.b * (1.0 - isTyre) * smoothstep(0.55, 0.9, normalize(i.normalWS).y) : 0.0;
                    proc *= lerp(1.4, 0.85, m.r) * lerp(1.0, 0.25, exposedMetalTop);
                    grime = max(grime * 0.8, proc);
                }
                half rearW = 0.0;   // ADR 0182 r5: weight of the rear-face soiling (its own deposit colour and coverage cap)
                if (_RearGrime.x > 0.5 && isTyre < 0.5)
                {
                    // Trailer object frame (origin on the ground below the kingpin, +Z forward), as CurtainGrime. The rear
                    // door leaves (rendering layer bit 11) have their origin on the hinge: shift back to the trailer frame in
                    // the closed pose (the leaf extends from its hinge toward the centre), so the dirt stays on the door
                    // when it swings open.
                    float3 os = TransformWorldToObject(i.positionWS);
                    float3 nos = TransformWorldToObjectDir(float3(i.normalWS));
                    bool rearDoor = (renderingLayer & (1u << 11)) != 0u;
                    if (rearDoor)
                        os += float3(os.x < 0.0 ? _RearGrime3.x : -_RearGrime3.x, _RearGrime3.y, _RearGrime3.z);
                    half facing = smoothstep(0.5, 0.8, -nos.z);
                    // Lower door hardware catches spray around its curved shoulders as well as on the rear-facing strip.
                    if (rearDoor && _IsPaint < 0.5)
                    {
                        half lowerHardware = 1.0 - smoothstep(_RearGrime.z + 0.30, _RearGrime.z + 0.55, os.y);
                        facing = max(facing, smoothstep(-0.15, 0.55, -nos.z) * lowerHardware);
                    }
                    half zone = facing * (1.0 - smoothstep(0.15, 0.35, os.z - _RearGrime.y))
                              * (1.0 - smoothstep(_RearGrime2.x + 0.15, _RearGrime2.x + 0.3, abs(os.x)))
                              * smoothstep(0.25, 0.45, os.y) * (1.0 - smoothstep(_RearGrime.w + 0.15, _RearGrime.w + 0.3, os.y));
                    if (zone > 0.001)
                    {
                        half rg = RearGrime(os, m.r) * (_IsPaint > 0.5 ? 1.0 : _RearGrime2.z);
                        // ADR 0181 r2: on a smooth outer lens the spray dries to an even film, heavier towards the bottom
                        // edge - the panel's deposit blobs read as camouflage patches on the reverse lens and as lumpy
                        // LED cups (after3-5). WORKING_VALUE: fit the haze gradient to the B-064 lens (0.867–0.974 m).
                        half lensHeight = saturate((os.y - 0.867) / 0.107);
                        rg = lerp(rg, _RearGrime2.z * lerp(0.72, 0.58, lensHeight), outerLens);
                        grime = lerp(grime, rg, zone);
                        rearW = zone;
                    }
                }
                if (_CurtainGrime.x > 0.5)
                    grime = CurtainGrime(TransformWorldToObject(i.positionWS), 1.0 - _KamionGrimeDetailOff);
                else if (isTyre < 0.5)
                {
                    // r8 (ADR 0061): settled dust on surfaces that face up (roof crown, deflector, tank and mudguard
                    // tops): nobody washes a cab roof. Scales with _Dirt; at the fleet 0.5 it takes ~13 % off the white
                    // and ~25 % off the coat there (review r7 N-17: roof pixels at 100 % on High overcast 4.8 -> 1.8 %;
                    // the rest is the D23 white clip at 0.7, LookGrading). WORKING_VALUE.
                    half up = smoothstep(0.35, 0.9, normalize(i.normalWS).y);
                    grime = max(grime, 0.18 * up);
                }
                half dirt = saturate(grime * _Dirt * 1.8);
                // ADR 0182 r5 (review s19 P1-1): the rear-face deposit is dried road spray - a warm grey-brown that covers
                // (at most _RearGrimeColor.a on paint), not the neutral soot of the chassis grime. Bare metal and trim (sill,
                // posts, RUPD beam: debug render r5 showed them in the zone at full dirt yet reading as clean aluminium - the
                // remaining metallic lobe mirrored the bright sky) cover up to 0.9 and lose the metallic lobe faster.
                dirt = min(dirt, lerp(1.0h, _IsPaint > 0.5 ? (half)_RearGrimeColor.a : 0.9h, rearW));
                coat *= 1.0 - saturate(dirt * 1.5);
                albedo = lerp(albedo, lerp(_DirtColor.rgb, _RearGrimeColor.rgb, rearW), dirt);
                // ADR 0181 r2: on the smooth outer lens the road film is a haze (0.4), not a matte crust - with 0.88 the
                // deposit mask's hard edges turned into gloss / matte camouflage patches on the reverse and fog lenses.
                rough = lerp(rough, max(rough, lerp((half)0.88, (half)0.4, outerLens)), dirt);
                metal *= 1.0 - saturate(dirt * (1.0 + 0.6 * rearW));
                // ADR 0340 (critic s24 build #5 p. 5: "biala plyta" in the mirror windows = the cab side wall and the trailer
                // front post seen 3-15 deg off the surface, where the clear coat's Fresnel term reaches 0.5-0.8 and the panel
                // became a chrome mirror of the horizon). A body that carries road dust (_Dirt) is not a clean mirror at
                // grazing angles: the dust grains cover the surface in proportion to the path through the layer, x = 1 / NoV - 1
                // (0 along the normal, so panels facing the camera are unchanged). Share still seen as lacquer:
                // exp(-tau x^1.5) - Beer-Lambert through a thin particle layer would be x^1; the exponent 1.5 is empirical
                // (keeps 3/4 views glossy: 6 % at 60 deg off the normal, and closes the mirror where it was wrong: 48 % at
                // 80 deg, 80 % at 84 deg, fleet _Dirt 0.5). The covered share is matte dust: no coat, no metallic lobe, wide
                // base lobe, a little of the dust colour. tau = _Dirt * _GrazingDust, WORKING_VALUE 0.12.
                if (_GrazingDust > 0.0 && isTyre < 0.5)
                {
                    half NoVg = saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                    half gx = 1.0 / max(NoVg, 0.03) - 1.0;
                    half film = (1.0 - exp(-_Dirt * _GrazingDust * gx * sqrt(gx))) * (1.0 - outerLens);
                    coat *= 1.0 - film;
                    metal *= 1.0 - 0.7 * film;
                    rough = lerp(rough, max(rough, (half)0.85), film);
                    albedo = lerp(albedo, _DirtColor.rgb, 0.25 * film);
                }

                half sgn = i.tangentWS.w;
                half3 bit = sgn * cross(i.normalWS, i.tangentWS.xyz);
                half3 nWS = NormalizeNormalPerPixel(TransformTangentToWorld(nTS, half3x3(i.tangentWS.xyz, bit, i.normalWS)));
                if ((renderingLayer & (1u << 10)) != 0u && _IsPaint > 0.5)
                {
                    float3 pOS = TransformWorldToObject(i.positionWS);
                    float3 geometricNormalOS = TransformWorldToObjectDir(i.normalWS);
                    float3 gradientOS = KamionDoorCrownGradient(pOS, geometricNormalOS, m.b, renderingLayer);
                    // The same mapped macro normal drives the pigment BRDF and clearcoat, not a reflection-only gain.
                    nWS = normalize(nWS - TransformObjectToWorldDir(gradientOS, false));
                }


                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = nWS;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogFactor;
                input.bakedGI = SampleSH(nWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = metal;
                s.smoothness = 1.0 - rough;
                s.occlusion = m.r;
                s.alpha = 1;
                s.normalTS = nTS;
            #if defined(_KAMION_TRUCK_LAMPS)
                // 32 x 1 state texture: texel x = light group id (0 = none); rgb = luminance, a = limiter reference (ADR 0197).
                float u = (i.uv2.x + 0.5) / KAMION_LAMP_TEXELS;
                float4 encoded = SAMPLE_TEXTURE2D_LOD(_TruckLightState, sampler_point_clamp, float2(u, 0.5), 0);
                float3 lampRadiance = TruckLampRadiance(encoded.rgb);
                // Manifest light group 1 = DRL keeps its ADR 0115 luminance shoulder (white, output <= 0.8); every other
                // group gets the ADR 0178 max-channel hue limit, so red / amber stay red / amber instead of clipping white.
                if (abs(i.uv2.x - 1.0) < 0.25)
                    lampRadiance = TruckDrlHighlight(lampRadiance, _DrlHighlightShoulder);
                else
                {
                    // ADR 0181: emitter structure in exposed radiance before the limit, residual contrast after it; the
                    // number plate re-emits the plate lamp diffusely (its dirty albedo x falloff from the lamp above).
                    if (lens.style > 4.5) lampRadiance *= albedo * (_PlateIllum * lens.plate);
                    float refMax = TruckLampRadiance(encoded.aaa).x * lens.hdr;   // 0 for groups without a reference
                    lampRadiance = TruckLampHueLimitRef(lampRadiance * lens.hdr, refMax, _LampHueKnee, _LampHueCeiling) * lens.disp;
                    // ADR 0297 (owner 18.11, review s24 L3: plate 205/255 against tail lamps at 55 - hierarchy inverted). The
                    // lamps are display-limited (ADR 0178 / 0197), the lit plate was not: its 3-12 cd/m^2 (R148 5.11.3 >= 2.5,
                    // LampPhotometry, unchanged) reached the white end at the night exposure while 4 000 cd/m^2 lamps sit at
                    // <= 0.8 x 1/5. Same display-side treatment: a luminance shoulder y / (1 + y / M) keeps the gradient from the
                    // plate lamp and the legibility, and puts the plate under the stop lamp. Plate pixels only.
                    if (lens.style > 4.5) lampRadiance = TruckDrlHighlight(lampRadiance, _PlateDisplayMax);
                }
                s.emission = (half3)(lampRadiance * saturate(i.uv2.y));
            #endif
                // Metallic flake: per-cell random normal tilt in the base specular only, faded out where a cell is
                // smaller than a pixel (no sparkle aliasing at distance).
                half3 nBase = nWS;
                if (_Flake > 0.0 && _IsPaint > 0.5)
                {
                    float2 cell = floor(uv * _FlakeScale);
                    float3 hsh = frac(sin(float3(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)), dot(cell, float2(419.2, 371.9)))) * 43758.5453);
                    float px = max(length(ddx(uv * _FlakeScale)), length(ddy(uv * _FlakeScale)));
                    half fade = saturate(1.5 - px) * _Flake * m.b;
                    nBase = normalize(nWS + (half3(hsh) - 0.5) * 0.6 * fade);
                    input.normalWS = nBase;
                }
                // Gloss dielectric trim (piano-black mask, grille louvres, PC-ABS lamp shrouds: non-paint, non-metal, baked
                // roughness < ~0.3, ADR 0047 r3). A 4 % mirror of the open sky is what made the black louvres mid-grey: the
                // Low analytic cube and the High capture (no instanced trees / props) put open sky where a parked truck's
                // near-horizon reflections see buildings, trees and ground. Own env term for these pixels: Schlick F,
                // AO, horizon occlusion and a near-horizon obstruction; URP keeps the direct light (sun highlight).
                half glossTrim = (1.0 - _IsPaint) * (1.0 - isTyre) * (1.0 - saturate(metal * 2.0)) * (1.0 - smoothstep(0.22, 0.32, rough)) * (1.0 - outerLens);
                // Use the vehicle's reflection cube for the optical surface. Bake AO belongs to the recess under
                // the cover; multiplying the reflection by it printed the recess and the optics onto the highlight.
                half customEnv = max(glossTrim, outerLens);
                if (customEnv > 0.001) s.occlusion = m.r * (1.0 - customEnv);
                half4 col = UniversalFragmentPBR(input, s);
                col.rgb += KamionStreetLampDiffuse(input.positionWS, input.normalWS) * s.albedo * (0.96h * (1.0h - s.metallic));
                col.r += KamionRearLampsRed(input.positionWS, input.normalWS, input.viewDirectionWS,
                    max(rough * rough, 0.002), s.albedo.r * (0.96h * (1.0h - s.metallic)),
                    lerp(0.04h, s.albedo.r, s.metallic), _KamionExposure, true);
                if (glossTrim > 0.001)
                {
                    half3 v = input.viewDirectionWS;
                    half NoV = saturate(dot(nWS, v));
                    half F = 0.04 + 0.96 * Pow4(1.0 - NoV) * (1.0 - NoV);
                    half3 R = reflect(-v, nWS);
                    half hor = saturate(1.0 + 1.2 * dot(R, i.normalWS));
                    // WORKING_VALUE: reflections below ~25 deg elevation keep 30 % (street-level clutter), open sky above.
                    half obst = lerp(0.3, 1.0, smoothstep(-0.05, 0.42, R.y));
                    // r8 (ADR 0061): a reflection that points steeply down (the face-down louvres: R.y ~ -0.7) sees the
                    // road in front of the bumper, not street-level clutter: 0.3 -> 0.5 below ~35 deg (the bumper and
                    // the truck's own shadow keep it under 1). Louvre faces at low sun: 4.3 % on Low, a black field.
                    obst = max(obst, 0.5 * smoothstep(-0.30, -0.60, R.y));
                    half3 env = GlossyEnvironmentReflection(R, i.positionWS, max(rough, 0.05), m.r) * (hor * hor * obst);
                    half3 diff = input.bakedGI * albedo * (1.0 - F) * m.r;
                    col.rgb += (env * F + diff) * glossTrim;
                }
            #if defined(_KAMION_TRUCK_LAMPS)
                if (outerLens > 0.5)
                {
                    half3 v = input.viewDirectionWS;
                    half NoV = saturate(dot(nWS, v));
                    half F = 0.04h + 0.96h * Pow4(1.0h - NoV) * (1.0h - NoV);
                    half3 R = reflect(-v, nWS);
                    half3 env = KamionVehicleEnv(R, i.positionWS, rough, 1.0h, hasFrame ? lp.y : 1.0);
                    col.rgb += env * F + input.bakedGI * albedo * m.r * (1.0h - F);
                }
            #endif
                if (coat > 0.001)
                {
                    half3 v = input.viewDirectionWS;
                    // Orange peel: three crossed ripples (~6 mm) in the vehicle frame; below a pixel they become coat roughness.
                    float3 op = lp * 1050.0;
                    float3 ph = float3(dot(op, float3(0.83, 0.31, 0.46)), dot(op, float3(-0.27, 0.77, 0.58)), dot(op, float3(0.44, -0.52, 0.73)));
                    half fade = saturate(1.2 - max(max(fwidth(ph.x), fwidth(ph.y)), fwidth(ph.z)) * 0.35);
                    half3 tilt = cos(ph.x) * half3(0.83, 0.31, 0.46) + cos(ph.y) * half3(-0.27, 0.77, 0.58) + cos(ph.z) * half3(0.44, -0.52, 0.73);
                    half3 nCoat = normalize(nWS + (tilt - dot(tilt, nWS) * nWS) * (_OrangePeel * fade));
                    // Sub-pixel ripples widen the lobe: three crossed sinusoids of slope s have an RMS slope ~1.22 s, i.e. a
                    // GGX alpha ~1.75 s, added in quadrature to the coat alpha (r6 E1: the old 4 s added to the *perceptual*
                    // roughness squared gave alpha 0.054 = a satin coat that blurred the horizon and ground into one grey).
                    half aCoat = _ClearCoatRoughness * _ClearCoatRoughness, aPeel = 1.75 * _OrangePeel;
                    half coatRough = sqrt(sqrt(aCoat * aCoat + (1.0 - fade) * aPeel * aPeel));
                    half NoV = saturate(dot(nCoat, v));
                    half Fc = (0.04 + 0.96 * Pow4(1.0 - NoV) * (1.0 - NoV)) * coat;
                    half3 R = reflect(-v, nCoat);
                    // Horizon occlusion: reflection directions under the geometric surface see the body, not the sky.
                    half hor = saturate(1.0 + 1.2 * dot(R, i.normalWS));
                    // r6 E1: ground plane below the horizon seen from this height (dark ground band under the belt line,
                    // bright horizon at eye height) on the tiers without the vehicle capture.
                    half3 env = KamionVehicleEnv(R, i.positionWS, coatRough, m.r, hasFrame ? lp.y : 1.5) * (hor * hor);
                    Light L = GetMainLight(input.shadowCoord, i.positionWS, input.shadowMask);
                    half3 direct = CoatDirect(L, nCoat, v, coatRough, 0.04) * coat;
                    col.rgb = col.rgb * (1.0 - Fc) + env * Fc + direct;
                }
                // B-066: compress the cab roof's exposed highlights before the D23 LUT. Use the shell pivot
                // (1.15 m above the road in all LODs) and geometric normal; the feather follows the cab.
                // All thresholds are WORKING_VALUE. Physical reflection capture bypasses the display correction.
                if ((renderingLayer & (1u << 12)) != 0u && _IsPaint > 0.5 && _KamionTone.w > 0.0 && _KamionSkyCapOff < 0.5)
                {
                    float roofHeight = TransformWorldToObject(i.positionWS).y;
                    float roofUp = TransformWorldToObjectDir(i.normalWS).y;
                    float roof = smoothstep(2.25, 2.50, roofHeight) * smoothstep(0.10, 0.65, roofUp) * m.b;
                    float palePaint = smoothstep(0.28, 0.50, min(_PaintColor.r, min(_PaintColor.g, _PaintColor.b)));
                    float clip = _KamionTone.w;
                    Light sun = GetMainLight();
                    float sunPeak = max(sun.color.r, max(sun.color.g, sun.color.b));
                    float strongSun = smoothstep(0.25, 0.55, sun.direction.y) * smoothstep(0.5, 1.1, sunPeak);
                    // Set back the whole sunlit range before the soft ceiling, so the LUT's flat tip
                    // cannot turn the roof into a uniform patch.
                    float3 compressed = TruckLampHueLimit(col.rgb * 0.62, 0.65 * clip, 0.95 * clip);
                    col.rgb = lerp((float3)col.rgb, compressed, roof * palePaint * strongSun);
                }
                // Cab view (review r4 L1): the A-pillars, door frames and mirror housings seen from the driver's seat get the
                // same local shadow lift as the interior (Kamion/Cab Interior); zero outside the cab view.
                half yl = dot(col.rgb, half3(0.2126, 0.7152, 0.0722));
                half ql = _CabShadowLift.y / (yl + _CabShadowLift.y + 1e-5);
                half gl = 1.0 + _CabShadowLift.x * ql * ql * ql;
                col.rgb = lerp(col.rgb * gl, (yl * gl).xxx, _CabShadowLift.z * (1.0 - 1.0 / gl));   // neutral lift (r5 L2)
                col.rgb = KamionToeParity(col.rgb);   // cab view on the tiers without the D23 LUT (identity elsewhere)
                // ADR 0197: lamp pixels are exempt from the night dim-colour desaturation in proportion to their emissive
                // share (self-luminous signal colours stay R48 red / amber); surfaces keep the ADR 0108 look.
                half dimScale = 1.0;
            #if defined(_KAMION_TRUCK_LAMPS)
                half emitMax = max(s.emission.r, max(s.emission.g, s.emission.b));
                half colMax = max(col.r, max(col.g, col.b));
                dimScale = 1.0 - saturate(emitMax / max(colMax, 1e-4));
            #endif
                col.rgb = KamionMixFogScaled(col.rgb, i.fogFactor, dimScale);
                return half4(col.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };
            V ShadowVert(A v)
            {
                V o;
                float3 pw = KamionTyreFlatten(TransformObjectToWorld(v.positionOS.xyz));
                float3 nw = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - pw);
            #else
                float3 ld = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pw, nw, ld));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                return o;
            }
            half4 ShadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V DepthVert(A v) { V o; o.positionCS = TransformWorldToHClip(KamionTyreFlatten(TransformObjectToWorld(v.positionOS.xyz))); return o; }
            half4 DepthFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
