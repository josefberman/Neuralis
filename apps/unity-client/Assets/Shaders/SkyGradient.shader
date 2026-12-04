Shader "Neuralis/SkyGradient"
{
    Properties
    {
        _Top ("Top", Color) = (0.35, 0.62, 0.92, 1)
        _Horizon ("Horizon", Color) = (0.62, 0.82, 0.96, 1)
        _Ground ("Ground", Color) = (0.55, 0.70, 0.45, 1)
        _Exposure ("Exposure", Float) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Top, _Horizon, _Ground;
            float _Exposure;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 t0 = mul((float3x3)unity_ObjectToWorld, vertex.xyz);
                o.pos = UnityWorldToClipPos(t0);
                o.dir = t0;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col;
                if (h > 0.0)
                    col = lerp(_Horizon.rgb, _Top.rgb, saturate(pow(h, 0.45)));
                else
                    col = lerp(_Horizon.rgb, _Ground.rgb, saturate(-h * 1.8));
                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
}
