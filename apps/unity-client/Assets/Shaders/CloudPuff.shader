Shader "Neuralis/CloudPuff"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.96, 0.98, 1, 0.85)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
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
                float ndv = abs(dot(n, view));
                float alpha = saturate(0.75 + ndv * 0.25);
                if (alpha < 0.08) discard;
                Light light = GetMainLight();
                float wrap = saturate(dot(n, light.direction) * 0.5 + 0.55);
                float3 col = _BaseColor.rgb * (0.88 + wrap * 0.18);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
