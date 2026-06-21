Shader "Custom/BlackHolePull"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color Tint", Color) = (1,1,1,1)
        _BlackHolePos ("Black Hole Position", Vector) = (0,0,0,0)
        _Strength ("Pull Strength", Range(0,10)) = 5
        _Progress ("Progress", Range(0,1)) = 0
        _Radius ("Influence Radius", Range(0,10)) = 3
        _Falloff ("Falloff", Range(0.1,4)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;

            float3 _BlackHolePos;
            float _Strength;
            float _Progress;
            float _Radius;
            float _Falloff;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                float3 dir = _BlackHolePos - worldPos;
                float dist = length(dir);

                // influence: 距离越近，移动越明显
                float influence = saturate((_Radius - dist) / _Radius);
                influence = pow(influence, _Falloff);

                float move = _Strength * influence * _Progress;

                // 防止越过黑洞
                move = min(move, dist);

                worldPos += normalize(dir) * move;

                o.vertex = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * _Color;
            }
            ENDCG
        }
    }
}
