Shader "Neuralis/BuildingTwoTone"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        _WallColor ("Wall", Color) = (0.88, 0.70, 0.52, 1)
        _RoofColor ("Roof", Color) = (0.86, 0.48, 0.56, 1)
        _RoofLine ("Roof Line", Float) = 2.2
        _UseTexture ("Use Texture", Float) = 1
        _Night ("Night", Float) = 0
        _WindowGlow ("Window Glow", Color) = (1, 0.72, 0.32, 1)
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float4 _BaseMap_ST;
            float4 _WallColor;
            float4 _RoofColor;
            float _RoofLine;
            float _UseTexture;
            float _Night;
            float4 _WindowGlow;

            struct Attr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Vary
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Vary vert(Attr i)
            {
                Vary o;
                VertexPositionInputs vi = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 frag(Vary i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float mx = max(tex.r, max(tex.g, tex.b));
                float mn = min(tex.r, min(tex.g, tex.b));
                float chroma = mx - mn;
                float roofTex = 0.0;
                if (_UseTexture > 0.5)
                {
                    roofTex = (chroma > 0.22 && mx > 0.42 && (tex.r > tex.g * 1.28 || tex.g > tex.r * 1.12)) ? 1.0 : 0.0;
                }
                float roofH = saturate((i.positionWS.y - _RoofLine) / 0.22);
                float isDark = mx < 0.28 ? 1.0 : 0.0;
                float heightRoof = _UseTexture < 0.5 ? roofH : 0.0;
                float roof = (1.0 - isDark) * max(roofTex, heightRoof);
                float3 albedo = lerp(_WallColor.rgb, _RoofColor.rgb, saturate(roof));
                if (isDark > 0.5)
                    albedo = lerp(tex, float3(0.28, 0.40, 0.52), 0.55);
                if (_Night > 0.5 && isDark > 0.5 && i.positionWS.y < _RoofLine - 0.45 && abs(n.y) < 0.22 && chroma < 0.12)
                    return half4(_WindowGlow.rgb * 1.6, 1);
                float ndl = saturate(dot(n, light.direction));
                float3 sh = SampleSH(n);
                float3 color = albedo * (sh + light.color * ndl * light.shadowAttenuation);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            struct Attr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 vert(Attr i) : SV_POSITION
            {
                float3 posWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
                posWS = ApplyShadowBias(posWS, nWS, _LightDirection);
                return TransformWorldToHClip(posWS);
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
