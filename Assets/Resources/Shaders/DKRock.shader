Shader "DK/Rock"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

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

            struct Attributes { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 col : COLOR; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = i.n;
                o.col = i.col;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 p = i.ws;
                half nugget = i.col.r;      // 1 on gold lumps
                half gem = i.col.g;         // 1 on crystals, blue says which colour
                half known = DKKnown(p);

                // Three projections, because walls and tops are one mesh.
                half3 w = pow(abs(n), 4);
                w /= w.x + w.y + w.z;
                float s = 0.31;
                half4 d = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * s) * w.y
                        + SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.zy * s + 0.37) * w.x
                        + SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xy * s + 0.71) * w.z;
                half2 bt = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.xz * s).rg * 2 - 1;
                half2 bx = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.zy * s + 0.37).rg * 2 - 1;
                half2 bz = SAMPLE_TEXTURE2D(_DKDetailN, sampler_DKDetailN, p.xy * s + 0.71).rg * 2 - 1;
                half3 bump = half3(bt.x, 0, bt.y) * w.y + half3(0, bx.y, bx.x) * w.x + half3(bz.x, bz.y, 0) * w.z;
                half3 bn = normalize(n - bump * lerp(1.5, 0.3, max(nugget, gem)));

                half macro = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.06).a;
                half wall = 1 - smoothstep(0.35, 0.75, n.y);

                // Cold slate on top, warmer cut stone with strata on the faces.
                half3 top = lerp(half3(0.055, 0.050, 0.052), half3(0.235, 0.205, 0.185), d.r);
                top = lerp(top, top * half3(0.78, 1.0, 0.72), smoothstep(0.5, 0.75, macro) * 0.6);
                half strata = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2((p.x + p.z) * 0.05, p.y * 0.55)).r;
                half3 face = lerp(half3(0.085, 0.058, 0.044), half3(0.36, 0.255, 0.175), d.r * 0.55 + strata * 0.45);
                half3 albedo = lerp(top, face, wall) * (0.72 + macro * 0.55);
                half crack = smoothstep(0.02, 0.16, d.g);
                albedo *= lerp(0.30, 1, crack);

                DKSurface sf;
                sf.pos = p;
                sf.n = bn;
                sf.smooth = 0.22 + d.b * 0.2;
                sf.metal = 0;
                sf.emission = 0;
                // Contact shadow where a wall meets the floor.
                sf.ao = lerp(1, 0.35 + 0.65 * smoothstep(0, 0.45, p.y), wall) * lerp(0.75, 1, crack);
                sf.lightPos = p + float3(n.x, 0, n.z) * 0.38 * wall;

                // The tile this belongs to; faces bulge over the boundary, so step back inside.
                float2 inside = p.xz - n.xz * 0.2 * wall;
                half4 tile = LOAD_TEXTURE2D(_DKMap, DKCell(inside));

                // Granite: pale, close-grained and polished, so nobody wastes a pick on it.
                half granite = step(21.5, LOAD_TEXTURE2D(_DKRooms, DKCell(inside)).r * 255);
                half speck = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 1.7 + p.y * 1.1).r;
                albedo = lerp(albedo, lerp(half3(0.085, 0.095, 0.125), half3(0.33, 0.36, 0.42), smoothstep(0.35, 0.65, speck)) * (0.7 + d.r * 0.5), granite * 0.92);
                sf.smooth = lerp(sf.smooth, 0.62, granite);

                // Gold runs in the cracks and pools in the hollows.
                half goldNear = SAMPLE_TEXTURE2D_LOD(_DKMap, sampler_DKMap, DKMapUV(float3(inside.x, 0, inside.y)), 0).b;
                half vein = smoothstep(0.17, 0.05, d.g) + smoothstep(0.40, 0.24, d.r) * 0.8;
                half gold = saturate(max(nugget, vein * smoothstep(0.30, 0.62, goldNear))) * (1 - gem);
                half glint = pow(saturate(SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail,
                             p.xz * 1.9 + p.y * 1.3 + GetCameraPositionWS().xz * 0.02).b), 14) * 22;
                albedo = lerp(albedo, half3(0.95, 0.60, 0.16) * (0.65 + d.b * 0.6), gold);
                sf.metal = gold * 0.45;
                sf.smooth = lerp(sf.smooth, 0.62, gold);
                sf.emission += gold * half3(0.095, 0.052, 0.010) + gold * glint * half3(1.0, 0.72, 0.28) * 0.35;

                half3 hue = lerp(half3(0.10, 0.62, 0.95), half3(0.62, 0.16, 0.95), i.col.b);
                albedo = lerp(albedo, hue, gem);
                sf.smooth = lerp(sf.smooth, 0.93, gem);
                sf.metal = lerp(sf.metal, 0, gem);
                sf.ao = lerp(sf.ao, 1, gem);
                half facing = 1 - saturate(dot(n, normalize(GetCameraPositionWS() - p)));
                sf.emission += gem * hue * (0.28 + 0.9 * pow(facing, 2.5) + 0.12 * sin(_DKClock * 1.6 + i.col.b * 9));

                if (_DKSweet > 0.5)
                {
                    // Layers of sponge and cream, icing that has run over the edge, and sprinkles on it.
                    half layer = smoothstep(0.05, 0.09, abs(frac(p.y * 2.6 + 0.1) - 0.5));
                    half3 cake = lerp(half3(1.0, 0.90, 0.88), lerp(half3(0.86, 0.60, 0.34), half3(0.97, 0.79, 0.52), d.r), layer);
                    half3 ice = lerp(half3(0.96, 0.55, 0.72), half3(0.99, 0.74, 0.84), macro);
                    half3 nougat = lerp(half3(0.42, 0.24, 0.16), half3(0.62, 0.40, 0.27), speck);
                    float drip = 0.72 + 0.10 * sin((p.x + p.z) * 9) + 0.06 * sin((p.x - p.z) * 17);
                    half iced = max(1 - wall, smoothstep(drip - 0.03, drip + 0.03, p.y));
                    half4 bits = DKSprinkle(p.xz, 5);
                    ice = lerp(ice, bits.rgb, bits.a * (1 - wall) * (1 - granite));
                    // Picked by eye on a screen, so squared to be right as light.
                    albedo = lerp(lerp(cake, ice, iced), nougat, granite);
                    albedo *= albedo;
                    // Whole sweets where the gold would be, every one a flavour of its own. They lie in dark chocolate,
                    // because on pink icing full of sprinkles nobody could tell them from the rest.
                    half3 sweet = DKHue(DKHash(floor(p.xz * 3) + floor(p.y * 3) * 17));
                    sweet *= sweet;
                    half pool = smoothstep(0.32, 0.42, goldNear) * (1 - gem);
                    float2 round = frac(float2(p.x + p.z * wall, lerp(p.z, p.y, wall)) * 3) - 0.5;
                    half here = max(nugget, pool * smoothstep(0.37, 0.32, length(round))) * (1 - gem);
                    // Darker towards the rim and a spot of light, or they look like paper.
                    sweet = lerp(sweet, sweet * (1.15 - 4.5 * dot(round, round)) + smoothstep(0.11, 0.05, length(round - float2(-0.10, 0.12))) * 0.7, 1 - nugget);
                    albedo = lerp(lerp(albedo, half3(0.085, 0.030, 0.014), pool), sweet, here);
                    albedo = lerp(albedo, hue * 0.5 + 0.5, gem);
                    sf.emission = gem * hue * 0.25 + here * sweet * (0.35 + 0.35 * pow(0.5 + 0.5 * sin(_DKClock * 2 + dot(floor(p.xz * 3), float2(2.4, 4.1))), 6));
                    sf.metal = 0;
                    sf.smooth = lerp(0.35, 0.85, max(max(here, gem), iced * 0.6));
                    sf.ao = lerp(sf.ao, 1, 0.55);
                    sf.n = normalize(lerp(bn, n, 0.65));
                }

                // Molten seams beyond the playable rock.
                float2 centre = _DKMapSize.xy * 0.5 - _DKMapSize.z;
                float2 beyond = max(abs(p.xz - centre) - centre, 0);
                half outer = smoothstep(0.4, 1.6, max(beyond.x, beyond.y));
                half heat = 0.6 + 0.4 * sin(_DKClock * 0.7 + macro * 14);
                half lava = smoothstep(0.085, 0.0, d.g) * smoothstep(0.42, 0.62, macro + 0.08);
                sf.emission += outer * lava * heat * half3(3.2, 0.62, 0.07) * (1 - _DKSweet);
                albedo *= lerp(1, 0.6, outer);
                known = max(known, outer * 0.8);

                // Marked for digging: a hot chisel line, and cracks that open as the imp works.
                half mark = step(0.1, tile.g) * (1 - outer);
                half progress = saturate((tile.g - 0.5) * 2);
                float2 f = abs(frac(inside) - 0.5);
                half frame = smoothstep(0.035, 0.0, abs(max(f.x, f.y) - 0.425)) * (1 - wall * 0.7);
                half pulse = 0.65 + 0.35 * sin(_DKClock * 3.5 + p.x + p.z);
                half open = smoothstep(0.04 + progress * 0.22, 0.0, d.g);
                sf.emission += mark * (frame * pulse * 1.7 + open * (0.25 + progress * 2.4)) * half3(1.5, 0.52, 0.10);
                albedo = lerp(albedo, albedo * half3(1.7, 1.15, 0.75), mark * 0.6);

                sf.albedo = albedo;
                half3 c = DKShade(sf);
                c = DKFog(c, p, max(known, mark * 0.75));
                return half4(c + DKHoverGlow(p) * smoothstep(0.3, 0.7, n.y), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "DKShadow.hlsl"
            ENDHLSL
        }
    }
}
