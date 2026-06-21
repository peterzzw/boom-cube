// Upgrade NOTE: replaced '_World2Object' with 'unity_WorldToObject'

Shader "Custom/SimpleColorBlend"
{
    Properties
    {
        _Color1 ("Color 1", Color) = (1, 0, 0, 1)
        _Color2 ("Color 2", Color) = (0, 0, 1, 1)
        _Direction ("Blend Direction", Vector) = (0, 1, 0, 0)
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

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalDir : TEXCOORD0;
            };

            float4 _Color1;
            float4 _Color2;
            float4 _Direction;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normalDir = normalize(mul(v.normal, (float3x3)unity_WorldToObject)); // 转到世界空间
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float blend = saturate(dot(normalize(i.normalDir), normalize(_Direction.xyz)));
                float4 blendedColor = lerp(_Color2, _Color1, blend);
                return blendedColor;
            }
            ENDCG
        }
    }
}
