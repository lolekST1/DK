// Everything that glows or drifts. _Mode picks the picture so one shader covers them all:
// 0 soft dot, 1 torch flame, 2 vortex, 3 flat colour (bars), 4 light shaft / ring.
Shader "DK/Fx"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Mode ("Mode", Float) = 0
        _Add ("Additive", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "DKCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Mode;
                half _Add;
                float _ZTest;
            CBUFFER_END

            // uv2: flame size, and a seed. Flames arrive as four copies of one point.
            struct Attributes { float4 pos : POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 cs : SV_POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                if (_Mode > 0.5 && _Mode < 1.5)
                {
                    float3 right = normalize(float3(UNITY_MATRIX_V._m00, 0, UNITY_MATRIX_V._m02));
                    float3 up = normalize(float3(0, 1, 0) + UNITY_MATRIX_V[1].xyz * 0.5);
                    ws += (right * (i.uv.x - 0.5) + up * (i.uv.y - 0.15)) * i.uv2.x;
                }
                o.cs = TransformWorldToHClip(ws);
                o.col = i.col * _Color;
                o.uv = i.uv;
                o.seed = i.uv2.y;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half a = 1;
                half3 c = i.col.rgb;
                float2 q = i.uv * 2 - 1;

                if (_Mode < 0.5)
                {
                    a = saturate(1 - dot(q, q));
                    a *= a;
                }
                else if (_Mode < 1.5)
                {
                    float t = _DKClock * 1.15 + i.seed * 7;
                    half n1 = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2(i.uv.x * 0.35 + i.seed, i.uv.y * 0.3 - t * 0.62)).a;
                    half n2 = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, float2(i.uv.x * 0.8 - i.seed, i.uv.y * 0.55 - t)).r;
                    float y = i.uv.y;
                    float x = q.x + (n1 - 0.5) * 1.5 * y;
                    half width = 0.52 * sqrt(saturate(y * 5)) * (1 - y * 0.93);
                    half body = smoothstep(width, width * 0.15, abs(x)) * smoothstep(1.0, 0.5, y + (n2 - 0.45) * 0.7);
                    half core = smoothstep(0.35, 0.95, body);
                    c = lerp(half3(1.6, 0.24, 0.02), half3(2.6, 1.35, 0.32), core) * i.col.rgb;
                    half halo = saturate(1 - length(q * float2(1, 1.1) + float2(0, 0.45)));
                    c = c * body * 1.6 + half3(0.42, 0.14, 0.03) * halo * halo * i.col.rgb;
                    return half4(c * i.col.a, 0);
                }
                else if (_Mode < 2.5)
                {
                    float r = length(q);
                    float ang = atan2(q.y, q.x) / 6.2831853;
                    float t = _DKClock * 0.13;
                    half s1 = SAMPLE_TEXTURE2D_LOD(_DKDetail, sampler_DKDetail, float2(ang * 2 + r * 0.9 - t * 1.6, r * 0.5 + t), 0).a;
                    half s2 = SAMPLE_TEXTURE2D_LOD(_DKDetail, sampler_DKDetail, float2(ang * 3 + r * 1.6 - t * 3, r * 0.9 + t * 2), 0).r;
                    half arms = pow(saturate(s1 * 0.75 + s2 * 0.6), 3);
                    half disc = smoothstep(1.0, 0.86, r);
                    half rimGlow = smoothstep(0.22, 0.0, abs(r - 0.88));
                    c *= arms * 2.4 + rimGlow * 1.3 + smoothstep(0.45, 0.0, r) * 1.8;
                    return half4(c * disc * i.col.a, disc * 0.9 * i.col.a);
                }
                else if (_Mode > 3.5)
                {
                    float r = length(q);
                    a = smoothstep(0.16, 0.0, abs(r - 0.82));
                }

                a *= i.col.a;
                return half4(c * a, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
