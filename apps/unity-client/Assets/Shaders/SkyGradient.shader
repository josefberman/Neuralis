Shader "Neuralis/SkyGradient"
{
    Properties
    {
        _Top ("Top", Color) = (0.35, 0.62, 0.92, 1)
        _Horizon ("Horizon", Color) = (0.62, 0.82, 0.96, 1)
        _Ground ("Ground", Color) = (0.55, 0.70, 0.45, 1)
        _Cloud ("Cloud", Color) = (0.98, 0.99, 1, 1)
        _Exposure ("Exposure", Float) = 1.0
        _Night ("Night", Float) = 0.0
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

            float4 _Top, _Horizon, _Ground, _Cloud;
            float _Exposure, _Night;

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

            float hash21(float2 p)
            {
                float n = sin(dot(p, float2(127.1, 311.7))) * 43758.5453;
                return frac(n);
            }

            float blob(float2 p, float2 c, float r)
            {
                float d = length((p - c) / float2(r * 1.55, r));
                return saturate(1.0 - d);
            }

            float clouds(float3 d)
            {
                float h = d.y;
                if (h < 0.04 || h > 0.72) return 0;
                float2 uv = d.xz / max(h, 0.12);
                float c = 0;
                c += pow(blob(uv, float2(-1.8,  0.6), 1.15), 2.4);
                c += pow(blob(uv, float2(-0.2,  1.4), 0.95), 2.2);
                c += pow(blob(uv, float2( 1.7,  0.4), 1.25), 2.5);
                c += pow(blob(uv, float2( 3.1,  1.1), 0.85), 2.3);
                c += pow(blob(uv, float2(-3.2,  1.0), 0.90), 2.4);
                c += pow(blob(uv, float2( 0.9,  2.2), 0.70), 2.6);
                c += pow(blob(uv, float2(-1.1,  2.4), 0.62), 2.5);
                float fade = smoothstep(0.06, 0.18, h) * (1.0 - smoothstep(0.38, 0.68, h));
                return saturate(c * 1.15) * fade;
            }

            float stars(float3 d)
            {
                if (d.y < 0.08) return 0;
                float2 p = d.xz / max(d.y, 0.18);
                float s = 0;
                s += pow(saturate(1.0 - length(p - float2(-1.35, 0.55)) / 0.045), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-0.40, 1.10)) / 0.032), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 0.85, 0.72)) / 0.038), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 1.55, 1.25)) / 0.028), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-2.10, 1.05)) / 0.030), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 0.15, 1.60)) / 0.022), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 2.20, 0.48)) / 0.026), 6.0);
                float2 g = floor(p * 14.0);
                float n = hash21(g + 9.1);
                s += step(0.93, n) * pow(n, 8.0) * 0.55;
                return saturate(s) * saturate(d.y * 1.5);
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

                float night = saturate(_Night);
                float dayAmt = 1.0 - night;
                float cl = clouds(d) * dayAmt;
                float3 cloudCol = _Cloud.rgb * (0.90 + saturate(d.y) * 0.12);
                col = lerp(col, cloudCol, cl * 0.55);

                float st = stars(d) * night;
                col += st * float3(1.15, 1.18, 1.25);
                float md = saturate(dot(d, normalize(float3(-0.28, 0.78, -0.42))));
                col += pow(md, 220.0) * night * 1.6 * float3(0.92, 0.95, 1.0);
                col += pow(md, 18.0) * night * 0.12 * float3(0.55, 0.65, 0.95);

                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
}
