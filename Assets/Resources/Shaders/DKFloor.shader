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
                albedo *= lerp(1, 0.45, room > 0 ? smoothstep(0.022, 0.0, abs(edge - 0.082)) : 0);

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
