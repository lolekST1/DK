Shader "DK/Entity"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Color) = (0, 0, 0, 0)
        _Fade ("Fade", Range(0, 1)) = 0
        _Glow ("Glow", Float) = 1
        _Lit ("Own light", Range(0, 1)) = 0
    }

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
            #pragma multi_compile_local_fragment _ DK_STUDIO
            #include "DKCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _Flash;
                half _Fade;
                half _Glow;
                half _Lit;
            CBUFFER_END

            // Colour carries occlusion in alpha; uv is gloss, glow; metal is gloss past one.
            struct Attributes { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                half3 n : TEXCOORD1;
                half4 col : COLOR;
                half2 uv : TEXCOORD2;
                float3 os : TEXCOORD3;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.col = i.col;
                o.uv = i.uv;
                o.os = i.pos.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half grain = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, i.os.xy * 1.7 + i.os.z).b;
                half burn = SAMPLE_TEXTURE2D(_DKDetail, sampler_DKDetail, i.os.xy * 0.9 + i.os.z * 0.7).r - _Fade * 1.1;
                clip(_Fade > 0 ? burn : 1);

                half gloss = min(i.uv.x, 1);
                DKSurface s;
                s.pos = i.ws;
                s.lightPos = i.ws;
                s.n = normalize(i.n);
                s.albedo = i.col.rgb * lerp(1, _Tint.rgb, _Tint.a) * (0.92 + grain * 0.16);
                s.metal = saturate(i.uv.x - 1);
                s.smooth = gloss;
                s.ao = i.col.a;
                s.emission = i.col.rgb * i.uv.y * _Glow;

                half3 v = normalize(GetCameraPositionWS() - i.ws);
                half rim = pow(1 - saturate(dot(s.n, v)), 3) * saturate(s.n.y * 0.6 + 0.6);
                half3 c = DKShade(s);
                c += s.albedo * _Lit * (0.35 + 0.65 * saturate(dot(s.n, normalize(half3(-0.3, 0.9, -0.3))))) * s.ao;
            #if !defined(DK_STUDIO)
                c += rim * (DKBaked(DKMapUV(i.ws)) * 0.45 + half3(0.05, 0.065, 0.12));
            #endif
                c = lerp(c, _Flash.rgb, _Flash.a);
                c += _Fade > 0 ? smoothstep(0.10, 0.0, burn) * half3(3.0, 0.9, 0.2) : 0;
                return half4(c, 1);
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
