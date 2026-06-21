
Shader "Custom/WaterReflection"
{
    Properties
    {
        _MainTex ("Base Texture (Ripple Mask)", 2D) = "white" {} // 基础纹理（可控制波纹区域）
        _ReflectionTex ("Reflection Texture", 2D) = "white" {}    // 反射贴图（Render Texture）
        _DistortAmount ("Distortion Amount", Range(0, 0.2)) = 0.1 // 扭曲强度
        _RippleSpeed ("Ripple Speed", Range(0, 5)) = 2.0          // 波纹速度
        _Color ("Water Color", Color) = (0.2, 0.5, 0.8, 0.5)     // 水体颜色（含透明度）
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha // 启用透明度混合

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 screenPos : TEXCOORD1; // 用于计算屏幕空间UV
            };

            sampler2D _MainTex;
            sampler2D _ReflectionTex;
            float _DistortAmount;
            float _RippleSpeed;
            float4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.vertex); // 计算屏幕空间坐标
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // --- 扭曲效果 ---
                // 用时间和正弦函数生成动态噪声
                float2 rippleOffset = float2(
                    sin(_Time.y * _RippleSpeed + i.uv.x * 10) * _DistortAmount,
                    cos(_Time.y * _RippleSpeed + i.uv.y * 10) * _DistortAmount
                );

                // 叠加基础纹理的灰度值控制扭曲区域
                float rippleMask = tex2D(_MainTex, i.uv).r; // 假设_MainTex的R通道为波纹遮罩
                rippleOffset *= rippleMask;

                // --- 反射贴图采样 ---
                // 计算屏幕空间UV（需透视除法）
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                // 应用扭曲偏移
                screenUV += rippleOffset;
                // 采样反射贴图
                fixed4 reflection = tex2D(_ReflectionTex, screenUV);

                // --- 混合颜色 ---
                // 将反射颜色与水体颜色混合
                fixed4 finalColor = reflection * _Color;
                finalColor.a = _Color.a; // 控制整体透明度

                return finalColor;
            }
            ENDCG
        }
    }
}