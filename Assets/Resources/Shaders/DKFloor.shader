Shader "DK/Floor"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "DKCommon.hlsl"

            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };

            Varyings Vert(float4 pos : POSITION)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            int Room(int2 c) { return (int)(LOAD_TEXTURE2D(_DKRooms, c).r * 255 + 0.5); }

            /// Distance to the nearest joint of a slab pattern, plus a value per slab.
            float2 Slabs(float2 p, float2 size, float shift)
            {
                p /= size;
                float row = floor(p.y);
                p.x += row * shift;
                float2 f = abs(frac(p) - 0.5);
                float2 toEdge = (0.5 - f) * size;
                return float2(min(toEdge.x, toEdge.y), Hash(float2(floor(p.x), row)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.ws;
                int2 cell = DKCell(p.xz);
                int room = Room(cell);
                float2 f = frac(p.xz) - 0.5;

                half4 d = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.43);
                half2 slope = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.xz * 0.43).rg * 2 - 1;
                half macro = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.07).a;

                half3 albedo;
                half smooth = 0.25, metal = 0, bump = 0.8;
                half3 emission = 0;
                float2 slab;

                // How close to where this room stops, for the trim laid along its edge.
                float edge = 1;
                if (Room(cell + int2(1, 0)) != room) edge = min(edge, 0.5 - f.x);
                if (Room(cell - int2(1, 0)) != room) edge = min(edge, 0.5 + f.x);
                if (Room(cell + int2(0, 1)) != room) edge = min(edge, 0.5 - f.y);
                if (Room(cell - int2(0, 1)) != room) edge = min(edge, 0.5 + f.y);
                half trim = room > 0 ? smoothstep(0.075, 0.055, edge) : 0;
                half3 trimColor = half3(0.20, 0.17, 0.15);
                half trimMetal = 0;

                if (room == 1)          // heart: black glass with blood under it
                {
                    slab = Slabs(p.xz, 0.5, 0);
                    albedo = half3(0.045, 0.032, 0.040) * (0.6 + slab.y * 0.8);
                    smooth = 0.78;
                    bump = 0.18;
                    float2 c = _DKMapSize.xy * 0.5 - _DKMapSize.z;
                    c = floor(c) + 0.5;
                    half r = length(p.xz - c);
                    half beat = pow(saturate(sin(_DKClock * 2.6 - r * 2.2) * 0.5 + 0.5), 5);
                    half vein = smoothstep(0.10, 0.0, d.g);
                    emission = half3(1.7, 0.07, 0.03) * vein * (0.16 + beat * 0.9) * smoothstep(1.9, 0.7, r);
                    trimColor = half3(0.55, 0.34, 0.12); trimMetal = 1;
                }
                else if (room == 2)     // treasury: checked marble, brass edge
                {
                    slab = Slabs(p.xz, 0.5, 0);
                    half check = fmod(floor(p.x * 2) + floor(p.z * 2) + 128, 2);
                    albedo = lerp(half3(0.105, 0.075, 0.060), half3(0.34, 0.265, 0.175), check) * (0.75 + d.r * 0.5);
                    smooth = 0.6;
                    bump = 0.22;
                    trimColor = half3(0.85, 0.54, 0.16); trimMetal = 1;
                }
                else if (room == 3)     // lair: packed earth and straw
                {
                    slab = float2(1, 0);
                    half straw = smoothstep(0.55, 0.72, SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2(p.x * 2.6 + p.z, p.z * 0.35)).b);
                    albedo = lerp(half3(0.125, 0.078, 0.046), half3(0.42, 0.29, 0.11), straw * 0.75) * (0.55 + d.r * 0.8);
                    smooth = 0.1;
                    trimColor = half3(0.18, 0.11, 0.06);
                }
                else if (room == 4)     // training: planks, scuffed
                {
                    slab = Slabs(p.xz, float2(1.7, 0.25), 0.37);
                    half grain = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2(p.x * 0.35, p.z * 3.1)).b;
                    albedo = half3(0.33, 0.175, 0.078) * (0.45 + slab.y * 0.5 + grain * 0.55);
                    smooth = 0.32;
                    bump = 0.3;
                    trimColor = half3(0.23, 0.23, 0.26); trimMetal = 1;
                }
                else if (room == 5)     // portal: violet runes on basalt
                {
                    slab = Slabs(p.xz, 0.5, 0.5);
                    albedo = half3(0.085, 0.070, 0.115) * (0.6 + slab.y * 0.7);
                    smooth = 0.55;
                    bump = 0.4;
                    half rune = smoothstep(0.055, 0.0, d.g) * smoothstep(0.45, 0.6, macro + 0.15);
                    emission = half3(0.55, 0.16, 1.5) * rune * (0.6 + 0.4 * sin(_DKClock * 2 + p.x * 3));
                    trimColor = half3(0.22, 0.14, 0.34);
                }
                else if (room == 6)     // hero gate: pale stone that does not belong down here
                {
                    slab = Slabs(p.xz, 0.5, 0.5);
                    albedo = half3(0.42, 0.43, 0.46) * (0.65 + slab.y * 0.35) * (0.7 + d.r * 0.4);
                    smooth = 0.5;
                    bump = 0.25;
                    trimColor = half3(0.75, 0.62, 0.32); trimMetal = 1;
                }
                else if (room == 7)     // hatchery: black mud with something growing in it
                {
                    slab = float2(1, 0);
                    half moss = smoothstep(0.48, 0.66, SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.9).a);
                    albedo = lerp(half3(0.062, 0.040, 0.026), half3(0.075, 0.135, 0.050), moss) * (0.6 + d.r * 0.9);
                    smooth = lerp(0.72, 0.15, moss);
                    bump = 0.9;
                    emission = half3(0.10, 0.42, 0.16) * moss * smoothstep(0.62, 0.75, d.b) * 0.35;
                    trimColor = half3(0.16, 0.14, 0.11);
                }
                else if (room == 8)     // library: a worn carpet on dark boards
                {
                    slab = Slabs(p.zx, float2(1.7, 0.25), 0.37);
                    half2 g = abs(frac(p.xz * 2) - 0.5);
                    half knot = smoothstep(0.03, 0.0, abs(g.x + g.y - 0.32));
                    half pile = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 2.7).b;
                    half rug = smoothstep(0.13, 0.15, edge);
                    half3 wood = half3(0.17, 0.085, 0.045) * (0.55 + slab.y * 0.6);
                    half3 wool = lerp(half3(0.055, 0.075, 0.19), half3(0.42, 0.29, 0.10), knot) * (0.6 + pile * 0.7);
                    albedo = lerp(wood, wool, rug);
                    slab.x = lerp(slab.x, 1, rug);
                    smooth = lerp(0.45, 0.06, rug);
                    bump = 0.3;
                    trimColor = half3(0.62, 0.42, 0.15); trimMetal = 1;
                }
                else if (room == 9)     // workshop: iron plates, oil, and hot filings
                {
                    slab = Slabs(p.xz, 0.5, 0);
                    half2 g = abs(frac(p.xz * 2) - 0.5);
                    half rivet = smoothstep(0.055, 0.035, length(g - 0.40));
                    half rust = smoothstep(0.45, 0.7, macro + (d.r - 0.5) * 0.7);
                    albedo = lerp(half3(0.145, 0.150, 0.165), half3(0.24, 0.105, 0.045), rust) * (0.6 + slab.y * 0.3 + d.r * 0.4) + rivet * 0.12;
                    metal = 0.7 * (1 - rust);
                    smooth = lerp(0.62, 0.25, rust);
                    bump = 0.35;
                    trimColor = half3(0.42, 0.30, 0.10) * step(0.5, frac((p.x + p.z) * 4)) + 0.02;
                }
                else if (room == 10)    // guard post: red stone, laid like shields
                {
                    float2 q = float2(p.x * 2, p.z * 2 + abs(frac(p.x * 2) - 0.5) * 0.7);
                    slab = float2(min(0.5 - abs(frac(q.y) - 0.5), 0.5 - abs(frac(q.x) - 0.5)) * 0.5, Hash(floor(q)));
                    albedo = lerp(half3(0.20, 0.050, 0.040), half3(0.115, 0.100, 0.100), step(0.5, slab.y)) * (0.6 + d.r * 0.8);
                    smooth = 0.4;
                    bump = 0.45;
                    trimColor = half3(0.23, 0.23, 0.26); trimMetal = 1;
                }
                else if (room == 11)    // bridge: planks, with the water showing between them
                {
                    slab = Slabs(p.xz, float2(0.25, 40), 0);
                    half grain = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2(p.x * 3.1, p.z * 0.35)).b;
                    albedo = half3(0.34, 0.20, 0.095) * (0.5 + slab.y * 0.45 + grain * 0.5);
                    smooth = 0.3;
                    bump = 0.3;
                    trimColor = half3(0.16, 0.09, 0.05);
                }
                else if (room == 12)    // prison: wet flags, with a grate let into every one
                {
                    slab = Slabs(p.xz, 0.5, 0.5);
                    half2 g = abs(frac(p.xz) - 0.5);
                    half hole = step(max(g.x, g.y), 0.17) * step(0.35, abs(frac(p.x * 12) - 0.5) * 2);
                    albedo = lerp(half3(0.115, 0.120, 0.150) * (0.55 + slab.y * 0.5 + d.r * 0.5), half3(0.008, 0.008, 0.012), hole);
                    smooth = lerp(0.68, 0.1, hole);
                    bump = 0.4;
                    trimColor = half3(0.20, 0.17, 0.16); trimMetal = 1;
                }
                else if (room == 20)    // water: black and restless, muddy where it is shallow
                {
                    slab = float2(1, 0);
                    half2 a = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.xz * 0.23 + float2(0.021, 0.013) * _DKClock).rg * 2 - 1;
                    half2 b = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.zx * 0.31 - float2(0.017, 0.024) * _DKClock).rg * 2 - 1;
                    slope = (a + b) * 0.5;
                    half shore = smoothstep(0.34, 0.02, edge + (d.r - 0.5) * 0.24);
                    half ripple = smoothstep(0.035, 0.0, abs(edge - 0.13 - 0.05 * sin(_DKClock * 0.9 + (p.x + p.z) * 1.7) - (d.r - 0.5) * 0.12));
                    albedo = lerp(half3(0.012, 0.040, 0.055), half3(0.075, 0.060, 0.042), shore) + ripple * half3(0.05, 0.07, 0.075);
                    emission = half3(0.004, 0.020, 0.028) * (1 - shore);
                    smooth = 0.94;
                    bump = 0.55;
                    trim = 0;
                }
                else if (room == 21)    // lava: a crust that keeps splitting
                {
                    slab = float2(1, 0);
                    half2 flow = float2(0.011, 0.007) * _DKClock;
                    half crust = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.21 + flow).r;
                    half split = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.34 - flow * 1.4).g;
                    half heat = saturate(smoothstep(0.54, 0.26, crust) + smoothstep(0.16, 0.0, split));
                    heat *= smoothstep(0.02, 0.16, edge + (d.r - 0.5) * 0.12);
                    heat *= 0.82 + 0.18 * sin(_DKClock * 0.8 + macro * 17);
                    albedo = half3(0.055, 0.032, 0.026) * (0.5 + d.r);
                    emission = lerp(half3(0.10, 0.008, 0.0), half3(2.3, 0.46, 0.05), heat * heat);
                    smooth = 0.3;
                    trim = 0;
                }
                else                    // bare floor: worn flagstones over dirt
                {
                    float2 wob = (d.ar - 0.5) * 0.07;
                    slab = Slabs(p.xz + wob, float2(0.5, 0.5), 0.5);
                    half3 stone = lerp(half3(0.105, 0.088, 0.080), half3(0.27, 0.225, 0.190), d.r * 0.7 + slab.y * 0.35);
                    half3 dirt = half3(0.090, 0.062, 0.043) * (0.6 + d.r);
                    albedo = lerp(stone, dirt, smoothstep(0.50, 0.68, macro + (slab.y - 0.5) * 0.35));
                    // Damp patches catch the torches.
                    half wet = smoothstep(0.60, 0.40, macro) * smoothstep(0.55, 0.35, d.r);
                    albedo *= 1 - wet * 0.45;
                    smooth = 0.22 + wet * 0.55;
                    bump = 0.8 - wet * 0.5;
                }

                half joint = smoothstep(0.004, 0.022, slab.x);
                albedo *= lerp(0.32, 1, joint);
                smooth *= lerp(0.4, 1, joint);

                albedo = lerp(albedo, trimColor * (0.75 + d.r * 0.5), trim);
                metal = lerp(metal, trimMetal * 0.8, trim);
                smooth = lerp(smooth, 0.55, trim);
                albedo *= lerp(1, 0.45, room > 0 && room < 20 ? smoothstep(0.022, 0.0, abs(edge - 0.082)) : 0);

                if (_DKSweet > 0.5)
                {
                    // The pattern of every room stays, and only what it is made of changes.
                    static const half3 candy[13] =
                    {
                        half3(0.93, 0.76, 0.52), half3(0.99, 0.80, 0.86), half3(1.00, 0.88, 0.55), half3(0.80, 0.78, 0.97), half3(0.62, 0.88, 0.80),
                        half3(0.80, 0.66, 0.95), half3(0.99, 0.95, 0.90), half3(0.95, 0.80, 0.62), half3(0.70, 0.84, 0.98), half3(0.98, 0.72, 0.62),
                        half3(0.99, 0.70, 0.74), half3(0.90, 0.68, 0.40), half3(0.74, 0.93, 0.68),
                    };
                    half light = dot(albedo, half3(0.3, 0.5, 0.2));
                    albedo = candy[min(room, 12)] * (0.80 + 0.20 * slab.y) * (0.90 + 0.16 * saturate(light * 3)) * lerp(0.80, 1, joint);
                    albedo = lerp(albedo, half3(1, 0.97, 0.96), trim);
                    half4 bits = DKSprinkle(p.xz, 4);
                    albedo = lerp(albedo, bits.rgb, bits.a * (room == 1 || room == 7) * (1 - trim));
                    emission *= room == 5 ? 0.5 : 0;
                    if (room == 20) { albedo = lerp(half3(0.99, 0.84, 0.28), half3(1, 0.96, 0.72), saturate(light * 9)); emission = half3(0.10, 0.075, 0.01); }
                    if (room == 21) { albedo = lerp(half3(0.24, 0.11, 0.06), half3(0.50, 0.27, 0.15), smoothstep(0.3, 0.7, d.r)); smooth = 0.9; bump = 0.5; }
                    // Picked by eye on a screen, so squared to be right as light. Chocolate is dark enough.
                    if (room != 21) albedo *= albedo;
                    metal = 0;
                    bump *= 0.4;
                }

                DKSurface s;
                s.pos = p;
                s.lightPos = p;
                s.n = normalize(half3(-slope.x * bump, 1, -slope.y * bump));
                s.albedo = albedo;
                s.smooth = smooth;
                s.metal = metal;
                s.emission = emission * joint;
                s.ao = SAMPLE_TEXTURE2D_LOD(_DKLight, sampler_DKLight, DKMapUV(p), 0).a;

                half3 c = DKShade(s) + DKHoverGlow(p);
                return half4(DKFog(c, p, DKKnown(p)), 1);
            }
            ENDHLSL
        }
    }
}
