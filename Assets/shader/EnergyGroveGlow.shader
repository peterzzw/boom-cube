Shader "BoomCube/EnergyGroveGlow"
{
    Properties
    {
        _Color ("Color", Color) = (0.9, 1, 0.75, 1)
        _Opacity ("Opacity", Range(0, 2)) = 0.8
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
            float _Opacity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldN : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldN = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - wp;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldN);
                float3 v = normalize(i.viewDir);
                float ndv = saturate(dot(n, v));
                float a = _Opacity * (0.2 + 0.8 * pow(ndv, 1.35));
                float3 c = _Color.rgb * a;
                return float4(c, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
