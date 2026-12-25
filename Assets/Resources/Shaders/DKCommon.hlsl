#ifndef DK_COMMON_INCLUDED
#define DK_COMMON_INCLUDED

// Shared by every surface in the dungeon: the map textures DungeonLight.cs keeps up to date,
// the light baked from torches, a handful of moving lights, and the fog of war.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_DKMap);      SAMPLER(sampler_DKMap);      // r solid, g mark, b gold, a explored
TEXTURE2D(_DKRooms);                                 // r room id
TEXTURE2D(_DKLight);    SAMPLER(sampler_DKLight);    // rgb sqrt(light / 4), a openness
TEXTURE2D(_DKDetail);   SAMPLER(sampler_DKDetail);   // r height, g crack distance, b grain, a macro
TEXTURE2D(_DKDetailN);  SAMPLER(sampler_DKDetailN);  // rg slope

float4 _DKMapSize;          // x width, y depth, z border, all in tiles
float4 _DKPointPos[8];      // xyz, w range
float4 _DKPointCol[8];
float4 _DKHover;            // xy cell centre, z half extent, w 1 square / 2 circle / 0 none
float4 _DKHoverColor;
float _DKClock;             // unscaled seconds, so menus stay alive with the world stopped

float2 DKMapUV(float3 p) { return (p.xz + _DKMapSize.z) / _DKMapSize.xy; }

int2 DKCell(float2 xz) { return int2(clamp(floor(xz + _DKMapSize.z), 0, _DKMapSize.xy - 1)); }

half3 DKBaked(float2 uv)
{
    half3 l = SAMPLE_TEXTURE2D_LOD(_DKLight, sampler_DKLight, uv, 0).rgb;
    return l * l * 4;
}

struct DKSurface
{
    float3 pos;
    float3 lightPos;    // where the baked light is read, pushed off walls
    half3 n;
    half3 albedo;
    half smooth;
    half metal;
    half3 emission;
    half ao;
};

half DKSpec(half3 n, half3 v, half3 l, half smooth)
{
    half3 h = normalize(v + l);
    half power = exp2(2 + smooth * 8);
    return pow(saturate(dot(n, h)), power) * (power * 0.04 + 0.2) * smooth;
}

half3 DKShade(DKSurface s)
{
    half3 v = normalize(GetCameraPositionWS() - s.pos);
    half3 diffuse = s.albedo * (1 - s.metal);
    half3 specular = lerp(half3(0.06, 0.06, 0.06), s.albedo, s.metal);
    half3 result = 0;

    // Icons are drawn before there is a shadow map, and WebGL refuses a draw whose shader so much
    // as mentions one that is not bound. Hence a variant and not a branch.
#if defined(DK_STUDIO)
    {
        half3 k = normalize(half3(-0.5, 0.75, 0.6)), r = normalize(half3(0.8, 0.2, 0.3));
        result = (diffuse + specular * 0.5) * (saturate(dot(s.n, k) * 0.7 + 0.3) * half3(1.5, 1.35, 1.15) + 0.25);
        result += specular * DKSpec(s.n, v, k, s.smooth) * 3;
        result += (diffuse + specular) * pow(saturate(dot(s.n, r)), 2) * half3(0.9, 0.5, 0.3);
        return result + s.emission;
    }
#else
    // Night sky seen through the missing ceiling: cold, dim, and only from above.
    half3 ambient = lerp(half3(0.020, 0.017, 0.022), half3(0.075, 0.088, 0.145), s.n.y * 0.5 + 0.5);
    result += (diffuse + specular * 0.4) * ambient * s.ao;

    Light moon = GetMainLight(TransformWorldToShadowCoord(s.pos));
    half3 moonlight = moon.color * moon.shadowAttenuation;
    result += diffuse * moonlight * saturate(dot(s.n, moon.direction));
    result += specular * moonlight * DKSpec(s.n, v, moon.direction, s.smooth);

    // Torches. The bake has no direction in it, but light always gets brighter towards its
    // source, so the slope of the bake is one, and it is enough to light a bump properly.
    float2 uv = DKMapUV(s.lightPos);
    float2 e = 0.55 / _DKMapSize.xy;
    half3 baked = DKBaked(uv);
    half lum = dot(baked, half3(0.5, 0.4, 0.1));
    half gx = dot(DKBaked(uv + float2(e.x, 0)) - DKBaked(uv - float2(e.x, 0)), half3(0.5, 0.4, 0.1));
    half gz = dot(DKBaked(uv + float2(0, e.y)) - DKBaked(uv - float2(0, e.y)), half3(0.5, 0.4, 0.1));
    half3 l = normalize(half3(gx * 1.3, lum * 0.8 + 0.02, gz * 1.3));
    half flicker = 0.93 + 0.07 * sin(_DKClock * 9 + s.pos.x * 1.7) * sin(_DKClock * 5.3 + s.pos.z * 2.1);
    baked *= flicker * s.ao;
    result += diffuse * baked * saturate(dot(s.n, l) * 0.72 + 0.28);
    result += specular * baked * (DKSpec(s.n, v, l, s.smooth) * 1.5 + s.metal * 0.35);

    for (int i = 0; i < 8; i++)
    {
        float3 to = _DKPointPos[i].xyz - s.pos;
        float range = _DKPointPos[i].w;
        float d2 = dot(to, to);
        if (d2 >= range * range) continue;

        half3 dir = to * rsqrt(max(d2, 1e-4));
        half fall = 1 - d2 / (range * range);
        half3 c = _DKPointCol[i].rgb * fall * fall / (1 + d2 * 0.6);
        result += (diffuse * saturate(dot(s.n, dir) * 0.75 + 0.25) + specular * DKSpec(s.n, v, dir, s.smooth) * 1.5) * c;
    }

    return result + s.emission;
#endif
}

/// How well this spot is known, 0 to 1, with a ragged edge that drifts.
half DKKnown(float3 p)
{
    half n = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.09 + _DKClock * 0.006).a;
    half e = SAMPLE_TEXTURE2D_LOD(_DKMap, sampler_DKMap, DKMapUV(p + float3(n - 0.5, 0, 0.5 - n) * 0.7), 0).a;
    return smoothstep(0.25, 0.85, e);
}

half3 DKFog(half3 color, float3 p, half known)
{
    half2 drift = half2(_DKClock * 0.011, _DKClock * 0.007);
    half mist = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.045 + drift).a
              * SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, p.xz * 0.11 - drift).a;
    half lum = dot(color, half3(0.3, 0.5, 0.2));
    half3 dark = lum * half3(0.16, 0.19, 0.30) + half3(0.010, 0.012, 0.026) * (0.25 + mist * 3.2);

    // The world ends in the dark rather than at an edge.
    float2 centre = _DKMapSize.xy * 0.5 - _DKMapSize.z;
    float2 out2 = max(abs(p.xz - centre) - centre, 0);
    half edge = saturate(1 - length(out2) / (_DKMapSize.z - 0.6));
    return lerp(dark, color, known) * edge * edge;
}

/// The tile under the pointer, or the circle a spell will cover.
half3 DKHoverGlow(float3 p)
{
    if (_DKHover.w < 0.5) return 0;
    float2 d = abs(p.xz - _DKHover.xy);
    float dist = _DKHover.w > 1.5 ? length(d) : max(d.x, d.y);
    half ring = smoothstep(0.09, 0.0, abs(dist - _DKHover.z + 0.06));
    half fill = step(dist, _DKHover.z) * 0.10;
    half pulse = 0.8 + 0.2 * sin(_DKClock * 6);
    return _DKHoverColor.rgb * (ring * 1.6 * pulse + fill);
}

#endif
