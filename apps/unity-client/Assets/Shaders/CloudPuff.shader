Shader "Neuralis/CloudPuff"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.97, 0.99, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        ZWrite On
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _BaseColor;

            struct Attr { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Vary { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Vary vert(Attr i)
            {
                Vary o;
                VertexPositionInputs vi = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Vary i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(abs(dot(n, view)));
                float rim = pow(1.0 - ndv, 2.4);
                Light light = GetMainLight();
                float wrap = saturate(dot(n, light.direction) * 0.28 + 0.78);
                float3 col = _BaseColor.rgb * (0.9 + wrap * 0.12);
                col = lerp(col, float3(1, 1, 1), rim * 0.45);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
