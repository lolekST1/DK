#ifndef DK_SHADOW_INCLUDED
#define DK_SHADOW_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 _LightDirection;

struct Attributes { float4 pos : POSITION; float3 n : NORMAL; };

float4 Vert(Attributes i) : SV_POSITION
{
    float3 ws = TransformObjectToWorld(i.pos.xyz);
    float3 n = TransformObjectToWorldNormal(i.n);
    float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
#if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
#else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return cs;
}

half4 Frag() : SV_Target { return 0; }

#endif
