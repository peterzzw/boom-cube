Shader "Custom/SimpleRimGlow"
{
    Properties
    {
        _MainColor ("Main Color", Color) = (0.1, 0.2, 0.4, 1)
        _RimColor ("Rim Color", Color) = (0,1,1,1)
        _RimIntensity ("Rim Intensity", Range(0,5)) = 2
        _RimPower ("Rim Power", Range(0.5,8)) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            float4 _MainColor;
            float4 _RimColor;
            float _RimIntensity;
            float _RimPower;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - worldPos;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(i.viewDir);

                float fresnel = 1.0 - saturate(dot(N, V));
                fresnel = pow(fresnel, _RimPower);

                float3 rim = _RimColor.rgb * fresnel * _RimIntensity;
                return float4(_MainColor.rgb + rim, 1);
            }
        }
    }
}
