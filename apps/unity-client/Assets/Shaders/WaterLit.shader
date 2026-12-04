Shader "Neuralis/WaterLit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.38, 0.82, 0.76, 1)
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 0.35
        _Smoothness ("Smoothness", Float) = 0.92
        _Fresnel ("Fresnel", Color) = (0.72, 0.95, 0.92, 1)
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
            float _BumpScale, _Smoothness;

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
                float3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                n = normalize(t * bump.x + b * bump.y + n * bump.z);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, view));
                float fres = pow(1.0 - ndv, 3.2);
                float3 albedo = lerp(_BaseColor.rgb, _Fresnel.rgb, fres * 0.65);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float ndl = saturate(dot(n, light.direction));
                float spec = pow(saturate(dot(n, normalize(light.direction + view))), 28.0) * _Smoothness;
                spec += pow(saturate(dot(n, normalize(float3(0.25, 0.85, 0.4)))), 18.0) * 0.28;
                float3 sh = SampleSH(n);
                float3 color = albedo * (sh + light.color * ndl * light.shadowAttenuation + 0.18) + spec * lerp(light.color, float3(0.85, 0.95, 1), 0.4);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
