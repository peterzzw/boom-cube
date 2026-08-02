Shader "BoomCube/EnergyGroveStem"
{
    Properties
    {
        _Color ("Color", Color) = (0.78, 1, 0.48, 1)
        _Brightness ("Brightness", Range(0, 3)) = 1
        _Grow ("Grow", Range(0, 1)) = 1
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
            float _Brightness;
            float _Grow;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                // Tube UV.y along length — shrink from tip for grow
                float g = saturate(_Grow);
                p *= float3(lerp(0.2, 1.0, g), max(g, 0.001), lerp(0.2, 1.0, g));
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float edge = 1.0 - abs(i.uv.x - 0.5) * 2.0;
                float a = saturate(_Grow) * _Brightness * (0.35 + 0.65 * pow(saturate(edge), 1.2));
                float3 c = _Color.rgb * a;
                return float4(c, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
