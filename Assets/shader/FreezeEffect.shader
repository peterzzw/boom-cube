Shader "Custom/FreezeEffect"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Center ("Center", Vector) = (0.5,0.5,0,0)
        _Radius ("Radius", Float) = 0
        _Color ("Freeze Color", Color) = (0,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ZTest Always Cull Off ZWrite Off

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Center;
            float _Radius;
            float4 _Color;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float dist = distance(uv, _Center.xy);
                fixed4 col = tex2D(_MainTex, uv);
                
                // 根据距离 lerp 颜色
                col.rgb = lerp(col.rgb, _Color.rgb, smoothstep(0, _Radius, _Radius - dist));
                return col;
            }
            ENDCG
        }
    }
}
