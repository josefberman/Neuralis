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
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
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
                // Iso FOV 32° looking ~13° down: sky is a thin band around the horizon.
                if (d.y < -0.01 || d.y > 0.08) return 0;
                float2 p = float2(d.x, d.y) * 28.0;
                float s = 0;
                s += pow(saturate(1.0 - length(p - float2(-5.6, 0.85)) / 0.055), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-3.8, 1.15)) / 0.045), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-2.1, 0.55)) / 0.050), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-0.6, 1.35)) / 0.042), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 0.9, 0.70)) / 0.048), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 2.4, 1.20)) / 0.040), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 4.1, 0.50)) / 0.045), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 5.8, 1.05)) / 0.050), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-4.8, 0.30)) / 0.038), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 1.7, 0.25)) / 0.035), 6.0);
                s += pow(saturate(1.0 - length(p - float2(-1.2, 0.95)) / 0.036), 6.0);
                s += pow(saturate(1.0 - length(p - float2( 3.3, 0.80)) / 0.040), 6.0);
                return saturate(s);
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
                col += st * float3(1.18, 1.20, 1.32);
                float md = saturate(dot(d, normalize(float3(0.22, 0.04, 0.97))));
                col += pow(md, 420.0) * night * 0.7 * float3(0.92, 0.94, 1.0);
                col += pow(md, 28.0) * night * 0.05 * float3(0.55, 0.62, 0.82);

                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
}
