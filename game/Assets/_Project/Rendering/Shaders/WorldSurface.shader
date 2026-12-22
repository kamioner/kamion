// World surfaces from the region generator (terrain, carriageways, kerbs, sidewalks, bridges, markings).
// - World-space planar projection (XZ for up-facing, XY/ZY for walls): generator UVs are not needed, no seams between
//   chunks, texel density fixed in metres (_TileSize).
// - Anti-tiling: tier keyword _KAMION_WORLD_DETAIL adds a second sample at a different scale rotated by 37° and a
//   second macro-noise octave; without it (Low tier) one detail sample + one macro sample.
// - Albedo is calibrated: texture mean ≈ 0.5 (linear), result = _BaseColor × 2 × tex, so _BaseColor is the mean albedo
//   from the world manifest (asphalt 0.075, grass 0.11/0.15/0.06 …).
// - Markings: polygon offset (_OffsetFactor/_OffsetUnits) instead of relying on the +6 mm lift alone - 24-bit depth at
//   200 m resolves only ~5 cm with a 0.05 m near plane, so the lift alone z-fights.
// - Lighting: Lambert + Unity's minimalist GGX for the sun (with cascaded shadows), L2 SH ambient, environment reflection
//   with Fresnel, exponential fog. SRP-batcher compatible.
// - Far facades (_FAR_FACADE, ADR 0015 §2): LOD1 office/block walls carry a window grid in TEXCOORD_1 (one unit = one
//   window bay x one storey, pane rectangle _WindowGrid = (u0, u1, v0, v1) inside the unit). Panes are box-filtered by
//   the pixel footprint and fade to their mean coverage once a bay is smaller than ~1.5 px (no moire far away); per-pane
//   tone from a hash of the bay/storey index (blinds, curtains, dark rooms). Rows with storey index < 0 (plinth strip)
//   have no panes.
// - Street lamps at dusk (review r4 L3): _Emission (luminance cd/m^2, linear RGB; lamp glass materials, StreetLamps)
//   x global _KamionStreetLamps (0..1, from the sun elevation) x _KamionExposure; and (ADR 0062, every tier) analytic
//   light pools of the _KamionLampCount lamp heads nearest the view (_KamionLampPos xyz + fade weight, _KamionLampColor =
//   I·k/π): inverse-square Lambert with a full-cutoff luminaire (constant to 60° from the nadir, zero at 75°) and URP's
//   smooth range window (35 m) - a uniform-branch loop, no extra variants, no lights. The StreetLamps point lights
//   (High) light vehicles and props only; this shader no longer reads URP's additional lights.
Shader "Kamion/World Surface"
{
    Properties
    {
        _BaseColor ("Mean albedo (linear)", Color) = (0.5, 0.5, 0.5, 1)
        _BaseMap ("Detail albedo (mean 0.5, linear)", 2D) = "grey" {}
        _TileSize ("Detail tile size (m)", Float) = 4
        _DetailScale ("Second sample scale", Float) = 2.71
        _DetailMix ("Second sample weight", Range(0, 1)) = 0.5
        _MacroMap ("Macro noise (R: 1st octave, G: 2nd)", 2D) = "grey" {}
        _MacroSize ("Macro tile size (m)", Float) = 61
        _MacroStrength ("Macro albedo variation", Range(0, 1)) = 0.25
        _MacroTint ("Macro tint (multiplied where noise is high)", Color) = (1, 1, 1, 1)
        _DryTint ("Unmown / dry grass tint (ground masks B)", Color) = (1.22, 1.08, 0.72, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _SmoothnessVar ("Smoothness from detail (polish)", Range(0, 1)) = 0
        _Occlusion ("Ambient occlusion", Range(0, 1)) = 1
        _FadeWidth ("Marking line width for distance pre-filter (m, 0 = off)", Float) = 0
        _FadeColor ("Pre-filter background albedo (linear)", Color) = (0.075, 0.075, 0.072, 1)
        _OffsetFactor ("Depth offset factor", Float) = 0
        _OffsetUnits ("Depth offset units", Float) = 0
        [Toggle] _ReceiveShadows ("Receive shadows", Float) = 1
        _WindowGrid ("Far facade pane rect in a bay (u0, u1, v0, v1)", Vector) = (0.25, 0.75, 0.3, 0.8)
        _GlassColor ("Far facade glass albedo (linear)", Color) = (0.03, 0.035, 0.04, 1)
        _SkyOcc ("Sky occlusion: x down-facing ambient, y horizon reflection (0 = off; ADR 0060)", Vector) = (0, 0, 0, 0)
        _ArchitecturalGlass ("Architectural glass shadow receiver (ADR0098)", Float) = 0
        _Emission ("Emission luminance (cd/m2, linear; street lamp glass)", Color) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (lamp glass: Off - the generator's glass quad faces up)", Float) = 2
        [Toggle] _GroundMasks ("Terrain ground masks from COLOR_0 (R road distance/20 m, G forest floor, B unmown, A bare soil)", Float) = 0
        [HideInInspector] _KtlGrade ("Lab crossing x, height and radii", Vector) = (0,0,0,0)
        [HideInInspector] _KtlEdge ("KTL along axis and offset to scene", Vector) = (0,0,0,0)
        [HideInInspector] _KtlMasks ("Shared ground profile", 2D) = "white" {}
        [HideInInspector] _KtlCover ("KTL cover and scene weight", 2D) = "white" {}
        _FurnitureMap ("Marked fence-board scan (mean 0.5 linear)", 2D) = "grey" {}
        _FurnitureDetail ("Fence board: tile m, dirt height m, dirt strength", Vector) = (1, 0.25, 0.55, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float4 _MacroMap_ST;
            float4 _MacroTint;
            float4 _DryTint;
            float4 _FadeColor;
            float _FadeWidth;
            float _TileSize, _DetailScale, _DetailMix, _MacroSize, _MacroStrength;
            float _Smoothness, _SmoothnessVar, _Occlusion, _OffsetFactor, _OffsetUnits, _ReceiveShadows, _GroundMasks;
            float4 _WindowGrid;
            float4 _GlassColor;
            float4 _Emission;
            float4 _SkyOcc;
            float _ArchitecturalGlass;
            float4 _FurnitureDetail;
            float4 _KtlEdge, _KtlGrade;
        CBUFFER_END

        // The lab collider already uses this authored profile (KtlRoot.Grade).
        // Scene render meshes are GPU-only. Apply it in all three passes.
        // Gradient of the same height blend as KtlScenePosition, including
        // the derivative of smoothstep inside the transition.
        float3 KtlSceneNormal(float3 p, float3 n)
        {
            if (_KtlGrade.w <= 0 || n.y <= 0) return n;
            float2 q = p.xz - float2(_KtlGrade.x, -1024.0);
            float d = max(abs(q.x), abs(q.y));
            if (d >= _KtlGrade.w) return n;
            float width = _KtlGrade.w - _KtlGrade.z;
            float t = saturate((d - _KtlGrade.z) / width);
            float2 axis = abs(q.x) >= abs(q.y) ? float2(sign(q.x),0) : float2(0,sign(q.y));
            n.xz = n.xz * (t*t*(3-2*t)) - n.y * (p.y-_KtlGrade.y) * axis * (6*t*(1-t)/width);
            return normalize(n);
        }

        float3 KtlScenePosition(float3 p)
        {
            if (_KtlGrade.w > 0)
            {
                float d = max(abs(p.x - _KtlGrade.x), abs(p.z + 1024.0));
                p.y = lerp(_KtlGrade.y, p.y, smoothstep(_KtlGrade.z, _KtlGrade.w, d));
            }
            return p;
        }
        float _KamionStreetLamps, _KamionLampLights, _KamionExposure;
        float _KamionGlassShadowBias;
        #include "KamionLampPools.hlsl"
        #include "VegetationGround.hlsl"
        #include "Assets/_Project/Rendering/Shaders/KamionFarRing.hlsl"   // ADR 0354 far-field ring clip (_FAR_RING_CLIP clones made by WorldStreamer only)

        // ADR 0141 / B-090: keep the GLB flags and reserve a depth interval in front of the skybox for the skyline.
        // In that interval, depth from the far plane is guard + k/w, strictly decreasing with view depth w.
        // A single affine transform of clip z applies to all vertices past the interval's start, so intersecting
        // distant triangles still compare by per-pixel depth. XY, W and the fog distance are unchanged.
        float4 KamionFarSkyline(float4 cs, float flagU, out float proxyClip)
        {
            proxyClip = 1.0;
            if (flagU > -15.5) return cs;
            float farPlane = _ProjectionParams.z;
            bool orthographic = unity_OrthoParams.w > 0.5;
            // Same cut in ForwardLit and DepthOnly. View depth interpolates across triangles that straddle the plane.
            if (flagU <= -4000.0) proxyClip = orthographic ? -1.0 : cs.w - farPlane;
            if (orthographic || cs.w <= 0.0) return cs;

        #if UNITY_REVERSED_Z
            // WORKING_VALUE: above the ~1e-6 skybox depth observed in ADR 0141;
            // twice this is the old 4e-6 floor.
            const float guard = 2.0e-6;
            const float towardNear = 1.0;
        #else
            const float guard = 8.0e-6;
            const float towardNear = -1.0;
        #endif
            const float reciprocalTerm = towardNear * UNITY_MATRIX_P._m23;
            float startDepth = min(max(farPlane - 40.0, _ProjectionParams.y),
                                   reciprocalTerm / (reciprocalTerm / farPlane + 2.0 * guard));
            if (cs.w > startDepth)
            {
                float farNdc = -UNITY_MATRIX_P._m22 + UNITY_MATRIX_P._m23 / farPlane;
                float interval = reciprocalTerm * (1.0 - startDepth / farPlane) - guard * startDepth;
                cs.z = (farNdc + towardNear * guard) * cs.w + towardNear * interval;
            }
            return cs;
        }
        // ADR 0330 addendum: inverse of far_field.py radial foreshortening (free 140 m, span 520 m, tau 950 m, ring 4200 m).
        // Gives foreshortened far-field mounds/buildings/skyline the same true-distance extinction as terrain/sky (ADR 0332).
        // Everything inside the tile or within 140 m of its border, plus true-distance BEYOND skyline stand-ins, gets 0.
        float KamionFarExtraDist(float2 posOS_xz, float flagU)
        {
            if (flagU <= -4000.0) return 0.0;
            float2 d = posOS_xz - clamp(posOS_xz, -1024.0, 1024.0);
            float deff = length(d);
            if (deff <= 140.0) return 0.0;
            float x = clamp((deff - 140.0) / 520.0, 0.0, 0.9999);
            float dtrue = min(140.0 - 950.0 * log(1.0 - x), 4200.0);
            return max(dtrue - deff, 0.0);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Offset [_OffsetFactor], [_OffsetUnits]
            Cull [_Cull] ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _KAMION_WORLD_DETAIL
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _FAR_FACADE
            #pragma shader_feature_local _FURNITURE_PLINTH
            #pragma shader_feature_local _ROOF_FELT
            #pragma shader_feature_local _FAR_RING_CLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl"   // ADR 0080 height haze, Low tone toe, wetness
            #include "Assets/_Project/Rendering/Shaders/KamionWorldGI.hlsl"   // ADR 0064 baked sky visibility + far ground shadows
        #if defined(_FAR_FACADE)
            #include "Assets/_Project/Rendering/Shaders/KamionNightWindows.hlsl"

            float3 KamionFarWindowEmission(float2 bay, float3 wallColor, float3 normalWS, float ribbon,
                                           float pane, float subpixel)
            {
                if (_KamionWindowsLum.y <= 0.5 || pane <= 0.0) return 0.0;
                // Legacy meshes encode the pane layout, not the occupancy class. Use flats for punched
                // windows and halls for ribbons. A wall's color and normal seed stable per-bay choices.
                float share = lerp(_KamionWindows.x, _KamionWindows.z, ribbon);
                float2 wallSeed = floor(wallColor.rg * 255.0 + 0.5) + floor(normalWS.xz * 8.0 + 0.5) * 13.0;
                float hash = KamionNwHash(float3(bay + wallSeed, floor(wallColor.b * 255.0 + 0.5)), 1.0);
                float litShare = lerp(1.0 - step(share, hash), share, subpixel);
                float3 tint = lerp(float3(1.25, 0.96, 0.66), float3(1.07, 1.0, 0.92), ribbon);
                return tint * (pane * litShare * _KamionWindowsLum.x);
            }
        #endif

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_KtlMasks); SAMPLER(sampler_KtlMasks);
            TEXTURE2D(_KtlCover); SAMPLER(sampler_KtlCover);
            TEXTURE2D(_MacroMap); SAMPLER(sampler_MacroMap);
        #if defined(_FURNITURE_PLINTH)
            TEXTURE2D(_FurnitureMap); SAMPLER(sampler_FurnitureMap);
        #endif

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR;
            #if defined(_ROOF_FELT)
                float2 roofUV : TEXCOORD0;
            #endif
            #if defined(_FAR_FACADE)
                float2 uv1 : TEXCOORD1;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            #if defined(_FAR_FACADE) && defined(SHADER_API_D3D11) && defined(SHADER_API_MOBILE)
                // Android preview on D3D11: FXC X8000 with a min-precision interpolator.
                // Casting masks.a in frag alone does not prevent the invalid bytecode.
                float4 masks : TEXCOORD3;
            #else
                half4 masks : TEXCOORD3;
            #endif
            #if defined(_ROOF_FELT)
                float2 roofUV : TEXCOORD6;
            #endif
            #if defined(_FAR_FACADE)
                float3 facade : TEXCOORD4;   // UV1 and the signed far-plane cut for skyline stand-ins
            #endif
            #if defined(_FAR_RING_CLIP)
                float3 farOwner : TEXCOORD5;   // ADR 0354
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(KtlScenePosition(v.positionOS.xyz));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(KtlSceneNormal(v.positionOS.xyz, v.normalOS));
            #if defined(_FAR_FACADE)
                float farExtra = KamionFarExtraDist(v.positionOS.xz, v.uv1.x);
                half fogTau = KamionFogTauExtra(p.positionWS, p.positionCS.w, farExtra);
                o.facade = float3(v.uv1, 1.0);
                // ADR 0351 addendum: far-field conductor ribbons carry COLOR_0.a == 0 and
                // TEXCOORD_1 = (fadeStart_100m, -(100 + fadeEnd_100m)). Attenuate contrast with
                // physical pixel coverage + true distance fade into aerial perspective (matching
                // Kamion/World Wire) without extra materials, submeshes or draw calls.
                if (v.color.a < 0.05 && v.uv1.y <= -99.5)
                {
                    float trueDist = p.positionCS.w + farExtra;
                    float fadeStart = v.uv1.x * 100.0;
                    float fadeEnd = (-v.uv1.y - 100.0) * 100.0;
                    // Smooth distance fade into horizon aerial perspective (MSAA already provides geometric
                    // subpixel coverage on the thin 0.26-0.42 px ribbon; avoid double-attenuating near-seam spans).
                    float distVis = 1.0 - smoothstep(fadeStart, max(fadeEnd, fadeStart + 1.0), trueDist);
                    float floorVis = (fadeEnd > 800.0) ? 0.14 : 0.30;
                    fogTau += (half)(-log(max(lerp(floorVis, 1.0, distVis), 0.05)));
                    o.facade.x = distVis;
                }
                o.fogFactor = fogTau;
            #else
                o.fogFactor = KamionFogTau(p.positionWS, p.positionCS.w);
            #endif
                o.masks = v.color;
            #if defined(_ROOF_FELT)
                o.roofUV = v.roofUV;
            #endif
            #if defined(_FAR_RING_CLIP)
                o.farOwner = KamionFarRingOwner();
            #endif
            #if defined(_FAR_FACADE)
                if (v.uv1.x <= -15.5)   // ADR 0141 skyline flag: restore the window-grid coordinate, keep it in view
                {
                    o.facade.x = -v.uv1.x - (v.uv1.x <= -4000.0 ? 4096.0 : 16.0);
                    o.positionCS = KamionFarSkyline(o.positionCS, v.uv1.x, o.facade.z);
                }
            #endif
                return o;
            }

            // Planar projection in world metres; uses the absolute world position so chunks tile seamlessly.
            float2 ProjectUV(float3 pw, half3 n)
            {
                half3 a = abs(n);
                if (a.y >= 0.7) return pw.xz;
                return a.x > a.z ? pw.zy : pw.xy;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
            #if defined(_FAR_FACADE)
                clip(i.facade.z);
                float3 windowEmission = 0.0;
            #endif
            #if defined(_FAR_RING_CLIP)
                if (KamionFarRingHidden(i.positionWS.xz, i.farOwner)) discard;   // ADR 0354
            #if defined(_FAR_FACADE)
                if (i.masks.a < 0.05 && i.facade.y <= -99.5 && i.facade.x <= 0.005) discard;   // ADR 0351 addendum: wire faded out
            #endif
            #endif
                half3 n = normalize(i.normalWS);
                // Independently triangulated LODs have one-sided normal stencils.
                // Match lighting and the projection plane over one profile interval.
                float2 ktlLocal = 0;
                if (_GroundMasks > 0.5 && any(_KtlEdge.xy != 0))
                {
                    ktlLocal = TransformWorldToObject(i.positionWS).xz;
                    float d = 1024.0 - dot(ktlLocal, _KtlEdge.yx);
                    n = normalize(lerp(half3(0,1,0), n, smoothstep(0,4,d)));
                }
                float2 uvm = ProjectUV(i.positionWS, n);

                half det = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvm / _TileSize).r;
                half macro = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, uvm / _MacroSize).r;
            #if defined(_KAMION_WORLD_DETAIL)
                const float2x2 rot = float2x2(0.7986, -0.6018, 0.6018, 0.7986);   // 37°
                half det2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, mul(rot, uvm) / (_TileSize * _DetailScale) + 0.37).r;
                det = lerp(det, det2, _DetailMix);
                half macro2 = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, mul(rot, uvm) / (_MacroSize * 4.13)).g;
                macro = macro * 0.6 + macro2 * 0.4;
            #endif
                // Detail texture mean 0.5 → ×2; macro mean 0.5 → ±strength.
                half m = (macro - 0.5) * 2.0;
                half3 albedo = _BaseColor.rgb * (2.0 * det) * (1.0 + _MacroStrength * m);
                albedo *= lerp(half3(1, 1, 1), _MacroTint.rgb, saturate(m));
                half4 ktl = half4(0,0,0,1);
                if (_GroundMasks > 0.5)
                {
                    // Generator ground masks (docs/WORLD_GENERATION.md): G forest floor (needle/leaf litter with moss),
                    // B unmown grass (drier, yellower), A bare soil; R = distance to road or yard / 20 m → a 1 m strip of
                    // grit and sand along the paved edge. Albedos are linear means (WORKING_VALUE, judged against the
                    // Blender control renders until photo scans exist).
                    half4 k = i.masks;
                    // Same 513 samples as WorldPBR. Only masks use tile coordinates.
                    // Both renderers project detail and macro in world metres above.
                    if (any(_KtlEdge.xy != 0))
                    {
                        float2 localM = ktlLocal + 1024.0;
                        float2 axis = abs(_KtlEdge.xy);
                        float2 uv = float2((dot(localM,axis)*0.25+0.5)/513.0,0.5);
                        half4 row = SAMPLE_TEXTURE2D_LOD(_KtlMasks, sampler_KtlMasks, uv, 0);
                        if (any(_KtlEdge.xy > 0))
                        {
                            k = row;
                            float2 coverUV = localM/2048.0;
                            ktl = SAMPLE_TEXTURE2D(_KtlCover, sampler_KtlCover, coverUV);
                            ktl.a = SAMPLE_TEXTURE2D_LOD(_KtlCover, sampler_KtlCover, coverUV, 0).a;
                        }
                        else
                            k = lerp(row,k,smoothstep(0,4,dot(localM,axis.yx)));
                    }
                    half3 detail = (2.0 * det) * (1.0 + _MacroStrength * m);
                    albedo = lerp(albedo, albedo * _DryTint.rgb, k.b * 0.8);
                    // Same ground-mask response as World PBR; no extra samples or passes.
                    albedo = KamionGrassDryMatter(albedo, k, 1.0h);
                    albedo = lerp(albedo, half3(0.085, 0.072, 0.045) * detail, k.g);
                    albedo = lerp(albedo, half3(0.13, 0.11, 0.085) * detail, k.a);
                    half grit = KamionGrassGrit(k, macro);
                    albedo = lerp(albedo, half3(0.19, 0.17, 0.14) * detail, grit);
                    albedo = lerp(ktl.rgb, albedo, ktl.a);
                }
            #if defined(_FURNITURE_PLINTH)
                // ADR0120: COLOR_0 B=64/255,A=128/255 is reserved for our fence boards.
                // Default white/zero colours on gates and noise-wall plinths take the unchanged path.
                if (abs(i.masks.b - 64.0h / 255.0h) < 0.008h && abs(i.masks.a - 128.0h / 255.0h) < 0.008h)
                {
                    float2 grainUv = uvm / _FurnitureDetail.x + float2(7.31, 3.73) * i.masks.r;
                    half grain = 2.0h * SAMPLE_TEXTURE2D(_FurnitureMap, sampler_FurnitureMap, grainUv).r;
                    half heightAboveGround = i.masks.g - 0.25h;
                    half dirt = saturate(1.0h - max(heightAboveGround, 0.0h) / _FurnitureDetail.y) * _FurnitureDetail.z;
                    albedo *= grain * lerp(half3(1, 1, 1), half3(0.62, 0.57, 0.48), dirt);
                }
            #endif
            #if defined(_ROOF_FELT)
                // ADR 0238 r4: age and seed in COLOR_0.rg, B = 64/255 is the felt marker. UV0 is in roll metres.
                if (i.masks.a > 0.5h && abs(i.masks.b - 64.0h / 255.0h) < 0.002h)
                {
                    float seed = i.masks.g;
                    float across = i.roofUV.y / 0.95 + seed;
                    float row = floor(across);
                    float along = i.roofUV.x / 2.9 + seed * 7.17 + frac(row * 0.5);
                    float footprint = max(length(fwidth(i.roofUV)), 0.001);
                    float seamDist = abs(frac(across + 0.5) - 0.5) * 0.95;
                    half seam = (1.0h - smoothstep(0.012, 0.042 + footprint, seamDist)) * saturate(0.055 / footprint);
                    float rollHash = frac(sin(dot(float2(floor(along), row) + seed, float2(12.9898, 78.233))) * 43758.5453);
                    half repair = step(0.86h, rollHash) * (1.0h - smoothstep(0.24, 0.92, footprint));
                    half edge = smoothstep(0.02, 0.09, min(frac(along), 1.0 - frac(along)));
                    half tone = lerp(0.51h, 0.73h, (seed + i.masks.r) * 0.5h);
                    albedo *= tone * (1.0h - 0.22h * seam - 0.34h * repair * edge);
                }
            #endif
                albedo = saturate(albedo);
                // Markings: a 0.12 m line covers less than a pixel at distance / grazing angles; the geometry then
                // sparkles. Pre-filter: blend towards the road albedo by the line's pixel coverage (fwidth footprint).
                if (_FadeWidth > 0.0)
                {
                    float footprint = length(fwidth(i.positionWS.xz));
                    half coverage = saturate(_FadeWidth * 1.5 / max(footprint, 1e-4));
                    albedo = lerp(_FadeColor.rgb, albedo, coverage);
                }
                half smooth = saturate(_Smoothness + _SmoothnessVar * (det - 0.5));
                smooth = lerp(0.12h, smooth, ktl.a);
            #if defined(_FAR_FACADE)
                {
                    albedo *= i.masks.rgb;
                    float2 g = i.facade.xy;
                    // ADR 0121 r5: explicit far-field industrial payload only.
                    // Legacy alpha 0 / 0.75 / 1 never enters this branch. No
                    // added channel, varying, texture, keyword or render pass.
                    half panelPlain = step(0.20h, i.masks.a) * step(i.masks.a, 0.30h);
                    half panelRibbon = step(0.60h, i.masks.a) * step(i.masks.a, 0.70h);
                    if (panelPlain + panelRibbon > 0.5h)
                    {
                        float2 panelUV = lerp(g, g * float2(10.0 / 3.0, 4.0 / 3.0), panelRibbon);
                        float2 panelFW = max(fwidth(panelUV), 1e-4);
                        float2 panelF = frac(panelUV);
                        float2 distanceToJoint = min(panelF, 1.0 - panelF);
                        float2 joint = saturate((0.012 - distanceToJoint) / panelFW + 0.5);
                        // At subpixel pitch use mean joint coverage, not a
                        // moire grid or a progressively darker whole facade.
                        joint = lerp(joint, float2(0.024, 0.024), saturate((panelFW - 0.5) * 2.0));
                        half jointCoverage = joint.x + joint.y - joint.x * joint.y;
                        float panelHash = frac(sin(dot(floor(panelUV), float2(12.9898, 78.233))) * 43758.5453);
                        half panelVariation = (panelHash - 0.5) * 0.045 * saturate(1.0 - max(panelFW.x, panelFW.y));
                        albedo *= 1.0h - 0.10h * jointCoverage + panelVariation;
                    }
                    float2 bay = floor(g);
                    float2 f = g - bay;
                    float2 fw = max(fwidth(g), 1e-4);
                    half isRibbon = step(0.6, i.masks.a) * step(i.masks.a, 0.88);
                    float4 wg = lerp(_WindowGrid, float4(0.08, 0.92, 0.32, 0.76), isRibbon);
                    // Box-filtered pane rectangle (signed distance to the nearest edge in pixels, clamped).
                    half mx = saturate(min(f.x - wg.x, wg.y - f.x) / fw.x + 0.5);
                    half my = saturate(min(f.y - wg.z, wg.w - f.y) / fw.y + 0.5);
                    half row = step(0.0, bay.y) * step(0.5, i.masks.a);
                    half mean = (wg.y - wg.x) * (wg.w - wg.z);
                    half sub = saturate(max(fw.x, fw.y) * 1.5 - 0.5);   // bay < ~1.5 px: use the mean coverage
                    half pane = lerp(mx * my, mean, sub) * row;
                    float h = frac(sin(dot(bay, float2(12.9898, 78.233))) * 43758.5453);
                    // Dark glass with the room behind it; ~1 in 6 panes with light blinds / curtains (WORKING_VALUE).
                    half3 glass = _GlassColor.rgb * lerp(0.75, 1.6, h);
                    glass = lerp(glass, half3(0.32, 0.30, 0.27), step(0.84, h) * 0.6);
                    glass = lerp(glass, _GlassColor.rgb * 1.15, sub);
                    albedo = lerp(albedo, glass, pane);
                    smooth = lerp(smooth, 0.9, pane * (1.0 - sub * 0.5));
                    windowEmission = KamionFarWindowEmission(bay, i.masks.rgb, n, isRibbon, pane, sub);
                }
            #endif

                {
                    half3 tnWet = half3(0, 0, 1);
                    KamionWetSurface(n, macro, _GroundMasks > 0.5 ? 0.0 : step(0.95, n.y), _GroundMasks > 0.5 ? 0.15 : 1.0, albedo, smooth, tnWet);   // ADR 0080
                }
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half NoV = saturate(dot(n, V));
                half perceptualRoughness = 1.0 - smooth;
                half r = max(perceptualRoughness * perceptualRoughness, 0.002);
                half r2 = r * r;
                const half3 specColor = half3(0.04, 0.04, 0.04);

                // Sun
                float3 shadowReceiver = i.positionWS;
                // ADR0098: explicit imported glazing semantic, not a roughness heuristic.
                // Bounded receiver-normal offset retains cast/frame shadows and does not move geometry.
                if (_KamionGlassShadowBias > 0.0 && _ArchitecturalGlass > 0.5)
                    shadowReceiver += n * _KamionGlassShadowBias;
                float4 shadowCoord = TransformWorldToShadowCoord(shadowReceiver);
                Light L = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                half giK, giSun;
                KamionWorldGI(i.positionWS, n, giK, giSun);
                half atten = L.distanceAttenuation * lerp(1.0, KamionFarShadow(L.shadowAttenuation, giSun, i.positionWS), _ReceiveShadows);
                half NoL = saturate(dot(n, L.direction));
                float3 H = SafeNormalize(float3(L.direction) + V);
                half NoH = saturate(dot(n, H));
                half LoH = saturate(dot(L.direction, H));
                float d = NoH * NoH * (r2 - 1.0) + 1.00001;
                half spec = r2 / ((d * d) * max(0.1, LoH * LoH) * (r * 4.0 + 2.0));
                half3 color = (albedo * (1.0 - 0.04) + specColor * spec) * L.color * (atten * NoL);

                // Ambient: L2 SH (sky + ground) and environment reflection
                // sky occlusion (ADR 0060) on top of baked sky visibility giK (ADR 0064)
                half3 ambient = SampleSH(n) * albedo * (_Occlusion * giK) * (1.0 - _SkyOcc.x * saturate(-n.y));
                half3 R = reflect(-V, n);
                half fresnel = Pow4(1.0 - NoV);
                half grazing = saturate(smooth + 0.04);
                half3 env = GlossyEnvironmentReflection(R, perceptualRoughness, _Occlusion * giK) * lerp(specColor, grazing.xxx, fresnel) / (r2 + 1.0);
                env *= 1.0 - _SkyOcc.y * (1.0 - smoothstep(0.05, 0.45, R.y));
                color += ambient + env;
                color += KamionLampPoolsLit(i.positionWS, n, V, r, r2, albedo * (1.0 - 0.04), specColor);   // ADR 0062, 0191
                color.r += KamionRearLampsRed(i.positionWS, n, V, r, albedo.r * 0.96, specColor.r, _KamionExposure, false);
                color += _Emission.rgb * (_KamionStreetLamps * _KamionExposure);
            #if defined(_FAR_FACADE)
                color += (half3)windowEmission;
                // WorldEdgeBuilder: UV1.x = -8 on closure lenses only (facades >= 0, skyline <= -16 before decode).
                // Steady U-35 red, 120 cd/m² peak red channel before exposure (WORKING_VALUE).
                color.r += step(abs(i.facade.x + 8.0), 0.01) * (120.0 * _KamionExposure);
            #endif

                color = KamionMixFog(color, i.fogFactor);
                return half4(color, 1.0);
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
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V ShadowVert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 pw = TransformObjectToWorld(KtlScenePosition(v.positionOS.xyz));
                float3 nw = TransformObjectToWorldNormal(KtlSceneNormal(v.positionOS.xyz, v.normalOS));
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
            Offset [_OffsetFactor], [_OffsetUnits]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _FAR_FACADE
            #pragma shader_feature_local _FAR_RING_CLIP
            struct A
            {
                float4 positionOS : POSITION;
            #if defined(_FAR_FACADE)
                float2 uv1 : TEXCOORD1;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 positionCS : SV_POSITION;
            #if defined(_FAR_FACADE)
                float proxyClip : TEXCOORD3;
            #endif
            #if defined(_FAR_RING_CLIP)
                float2 positionWSxz : TEXCOORD0;
                float3 farOwner : TEXCOORD1;   // ADR 0354: same clip as ForwardLit
            #if defined(_FAR_FACADE)
                float2 wireFade : TEXCOORD2;   // ADR 0351 addendum: match ForwardLit wire fade discard
            #endif
            #endif
            };
            V DepthVert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v); V o; o.positionCS = TransformObjectToHClip(KtlScenePosition(v.positionOS.xyz));
            #if defined(_FAR_RING_CLIP)
                o.positionWSxz = TransformObjectToWorld(KtlScenePosition(v.positionOS.xyz)).xz;
                o.farOwner = KamionFarRingOwner();
            #if defined(_FAR_FACADE)
                o.wireFade = float2(1.0, v.uv1.y);
                if (v.uv1.y <= -99.5)
                {
                    float farExtra = KamionFarExtraDist(v.positionOS.xz, v.uv1.x);
                    float trueDist = o.positionCS.w + farExtra;
                    float fadeStart = v.uv1.x * 100.0;
                    float fadeEnd = (-v.uv1.y - 100.0) * 100.0;
                    o.wireFade.x = 1.0 - smoothstep(fadeStart, max(fadeEnd, fadeStart + 1.0), trueDist);
                }
            #endif
            #endif
            #if defined(_FAR_FACADE)
                o.positionCS = KamionFarSkyline(o.positionCS, v.uv1.x, o.proxyClip);
            #endif
                return o;
            }
            half4 DepthFrag(V i) : SV_Target
            {
            #if defined(_FAR_FACADE)
                clip(i.proxyClip);
            #endif
            #if defined(_FAR_RING_CLIP)
                if (KamionFarRingHidden(i.positionWSxz, i.farOwner)) discard;
            #if defined(_FAR_FACADE)
                if (i.wireFade.y <= -99.5 && i.wireFade.x <= 0.005) discard;
            #endif
            #endif
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
