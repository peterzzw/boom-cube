Shader "Custom/ImprovedBurningLavaStyle"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _NoiseTex1("Noise Texture 1", 2D) = "white" {}   // 主噪声图
        _NoiseTex2("Noise Texture 2", 2D) = "white" {}   // 次级噪声用于细节
        _BurnColorInner ("Inner Fire Color", Color) = (1, 0.2, 0, 1)
        _BurnColorOuter ("Outer Fire Color", Color) = (1, 1, 0, 1)
        _Threshold ("Burn Threshold", Range(0,1)) = 0.0
        _EdgeWidth ("Edge Width", Range(0,0.2)) = 0.05
        _FlowSpeed1("Flow Speed Large", Range(0,5)) = 1.0
        _FlowSpeed2("Flow Speed Small", Range(0,10)) = 2.0
        _GlowIntensity("Glow Intensity", Range(0,5)) = 2.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows alpha:fade

        sampler2D _MainTex;
        sampler2D _NoiseTex1;
        sampler2D _NoiseTex2;
        float4 _BurnColorInner;
        float4 _BurnColorOuter;
        float _Threshold;
        float _EdgeWidth;
        float _FlowSpeed1;
        float _FlowSpeed2;
        float _GlowIntensity;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_Noise1;
            float2 uv_Noise2;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 baseCol = tex2D(_MainTex, IN.uv_MainTex);

            // 大尺度噪声
            float2 flowUV1 = IN.uv_Noise1 + float2(_Time.y * _FlowSpeed1, -_Time.y * _FlowSpeed1 * 0.5);
            float noise1 = tex2D(_NoiseTex1, flowUV1).r;

            // 细节噪声
            float2 flowUV2 = IN.uv_Noise2 + float2(-_Time.y * _FlowSpeed2, _Time.y * _FlowSpeed2 * 0.7);
            float noise2 = tex2D(_NoiseTex2, flowUV2).r;

            // 综合 noise
            float combinedNoise = noise1 * 0.6 + noise2 * 0.4;

            // 溶解度相对阈值
            float dissolve = combinedNoise - _Threshold;

            // 边缘
            float edge = smoothstep(0, _EdgeWidth, dissolve);

            if (dissolve < 0)
            {
                o.Alpha = 0;
                return;
            }

            // 火焰颜色渐变
            float tColor = 1.0 - edge;
            float3 fireCol = lerp(_BurnColorInner.rgb, _BurnColorOuter.rgb, tColor);

            // 混合 base 色调 + fire 色调
            o.Albedo = lerp(baseCol.rgb, fireCol, edge * 0.8);

            // 发光
            o.Emission = fireCol * edge * _GlowIntensity;

            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
