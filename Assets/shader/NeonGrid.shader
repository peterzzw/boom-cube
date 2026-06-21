Shader "Custom/BlackHoleAbsorb"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _BlackHolePos ("Black Hole Position", Vector) = (0,0,0,0)
        _Progress ("Absorb Progress", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _BlackHolePos;
            float _Progress;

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

            v2f vert(appdata v)
            {
                v2f o;

                // 顶点局部空间 -> 世界空间
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                // 计算指向黑洞的方向
                float3 dir = _BlackHolePos.xyz - worldPos;

                // 根据 _Progress 拉扯
                worldPos += dir * _Progress;

                // 世界空间 -> 裁剪空间
                o.vertex = UnityWorldToClipPos(worldPos);

                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                return col;
            }
            ENDCG
        }
    }
}
