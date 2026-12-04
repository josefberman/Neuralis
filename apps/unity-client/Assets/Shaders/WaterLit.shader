Shader "Neuralis/WaterLit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.48, 0.90, 0.84, 1)
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 0.72
        _Smoothness ("Smoothness", Float) = 0.96
        _Fresnel ("Fresnel", Color) = (0.82, 0.97, 0.94, 1)
        _RipplePhase ("Ripple Phase", Float) = 2.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            float4 _BumpMap_ST;
            float4 _BaseColor, _Fresnel;
            float _BumpScale, _Smoothness, _RipplePhase;

            struct Attr { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Vary
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Vary vert(Attr i)
            {
                Vary o;
                VertexPositionInputs vi = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w);
                o.uv = TRANSFORM_TEX(i.uv, _BumpMap);
                return o;
            }

            half4 frag(Vary i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 t = normalize(i.tangentWS.xyz);
                float3 b = cross(n, t) * i.tangentWS.w;
                float phase = _Time.y + _RipplePhase;
                float2 uv1 = i.uv * 2.4 + float2(phase * 0.035, phase * 0.022);
                float2 uv2 = i.uv * 3.7 + float2(-phase * 0.028, phase * 0.041);
                float3 bump1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1), _BumpScale);
                float3 bump2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2), _BumpScale * 0.65);
                float3 bump = normalize(bump1 + bump2);
                n = normalize(t * bump.x + b * bump.y + n * bump.z);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, view));
                float fres = pow(1.0 - ndv, 2.6);
                float3 refl = reflect(-view, n);
                float skyMix = saturate(refl.y * 0.55 + 0.45);
                float3 env = lerp(float3(0.42, 0.74, 0.72), float3(0.62, 0.84, 0.96), skyMix);
                float3 albedo = lerp(_BaseColor.rgb, _Fresnel.rgb, fres * 0.72);
                albedo = lerp(albedo, env, fres * 0.5);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float ndl = saturate(dot(n, light.direction));
                float spec = pow(saturate(dot(n, normalize(light.direction + view))), 42.0) * _Smoothness;
                spec += pow(saturate(dot(n, normalize(float3(0.22, 0.9, 0.35)))), 22.0) * 0.38;
                float3 sh = SampleSH(n);
                float3 color = albedo * (sh + light.color * ndl * light.shadowAttenuation + 0.22) + spec * lerp(light.color, float3(0.9, 0.97, 1), 0.45);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
