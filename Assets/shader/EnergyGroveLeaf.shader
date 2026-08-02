Shader "BoomCube/EnergyGroveLeaf"
{
    Properties
    {
        _Color ("Leaf Color", Color) = (0.24, 1, 0.53, 1)
        _Vein ("Vein Color", Color) = (0.85, 1, 0.9, 1)
        _Brightness ("Brightness", Range(0, 3)) = 1
        _Grow ("Grow", Range(0, 1)) = 1
        _Phase ("Phase", Float) = 0
        _Bend ("Bend", Float) = 0.4
        _Curl ("Curl", Float) = 0.35
        _Flutter ("Flutter", Float) = 0.15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;
            float4 _Vein;
            float _Brightness;
            float _Grow;
            float _Phase;
            float _Bend;
            float _Curl;
            float _Flutter;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldN : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float g = saturate(_Grow);
                float3 p = v.vertex.xyz;
                p.y *= max(g, 0.001);
                p.x *= lerp(0.15, 1.0, g);
                p.z *= lerp(0.15, 1.0, g);

                float vv = saturate(v.uv.y);
                float u = v.uv.x - 0.5;
                float bend = _Bend + sin(_Time.y * 0.9 + _Phase) * _Flutter * g;
                float ang = bend * vv * vv;
                float ca = cos(ang);
                float sa = sin(ang);
                float y0 = p.y;
                float z0 = p.z;
                p.y = y0 * ca - z0 * sa;
                p.z = y0 * sa + z0 * ca;
                p.z += u * _Curl * sin(vv * 3.14159) * g;

                float3 wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.pos = UnityWorldToClipPos(wp);
                o.uv = v.uv;
                o.worldN = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - wp;
                return o;
            }

            float leafMask(float2 uv)
            {
                float2 p = uv * 2.0 - 1.0;
                float tip = p.y;
                float taper = pow(saturate(1.0 - tip * 0.5), 0.9);
                float halfW = 0.78 * taper * (0.5 + 0.5 * sqrt(max(0.0, 1.0 - tip * tip * 0.28)));
                float edge = halfW - abs(p.x);
                float baseCut = smoothstep(-1.08, -0.72, tip);
                float tipCut = 1.0 - smoothstep(0.88, 1.08, tip);
                return smoothstep(0.0, 0.1, edge) * baseCut * tipCut;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float mask = leafMask(i.uv);
                float mid = exp(-abs(i.uv.x - 0.5) * lerp(110.0, 60.0, i.uv.y)) * smoothstep(0.0, 0.05, i.uv.y);
                float veins = mid;
                for (int k = 0; k < 8; k++)
                {
                    float fi = (float)k;
                    float y0 = 0.12 + fi * 0.09;
                    float side = (k % 2 == 0) ? -1.0 : 1.0;
                    float2 o = float2(0.5 + side * 0.01, y0);
                    float2 dir = normalize(float2(side * 0.7, 0.75));
                    float2 q = i.uv - o;
                    float along = dot(q, dir);
                    float across = abs(dot(q, float2(-dir.y, dir.x)));
                    float body = exp(-across / 0.018);
                    float span = smoothstep(0.0, 0.04, along) * smoothstep(0.42, 0.28, along);
                    veins += body * span * 0.55;
                }

                float3 n = normalize(i.worldN);
                float3 v = normalize(i.viewDir);
                float fres = pow(1.0 - saturate(dot(n, v)), 2.0);

                float g = saturate(_Grow);
                float membrane = (0.18 + 0.35 * fres) * mask;
                float veinGlow = saturate(veins) * mask;
                float3 col = _Color.rgb * membrane + _Vein.rgb * veinGlow * 0.85;
                float a = (membrane + veinGlow * 0.7) * _Brightness * g;
                return float4(col * a, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
