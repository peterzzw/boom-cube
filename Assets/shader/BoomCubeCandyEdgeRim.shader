// 照抄项目里能显示的 Custom/UnlitTextureNoFog 结构，再加边缘包边
Shader "BoomCube/CandyEdgeRim"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("主色", Color) = (1, 0.45, 0.7, 1)
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Base Color", Color) = (1, 0.45, 0.7, 1)

        _RimStrength ("包边强度", Range(0, 1)) = 0.55
        _RimWidth ("包边宽度", Range(0.02, 0.45)) = 0.14
        _RimColor ("包边颜色", Color) = (0.4, 0.22, 0.32, 1)
        _RimOnlyDarken ("仅压暗(1压暗/0染色)", Range(0, 1)) = 1
        _CenterLift ("面心提亮", Range(0, 1)) = 0.25
        _Exposure ("曝光", Range(0.5, 3)) = 1.4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Fog { Mode Off }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseMap_ST;
                half4 _Color;
                half4 _BaseColor;
                half _RimStrength;
                half _RimWidth;
                half4 _RimColor;
                half _RimOnlyDarken;
                half _CenterLift;
                half _Exposure;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // 关键：不要 TRANSFORM_TEX，避免 _ST 异常导致采黑看不见
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tMain = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 tBase = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);

                half sumMain = tMain.r + tMain.g + tMain.b;
                half sumBase = tBase.r + tBase.g + tBase.b;
                half3 texRgb = half3(1, 1, 1);
                if (sumMain > 0.001)
                    texRgb = tMain.rgb;
                else if (sumBase > 0.001)
                    texRgb = tBase.rgb;

                half3 tint = _Color.rgb;
                if (tint.r + tint.g + tint.b < 0.001)
                    tint = _BaseColor.rgb;
                if (tint.r + tint.g + tint.b < 0.001)
                    tint = half3(1, 0.45, 0.7);

                half3 albedo = texRgb * tint;

                half edgeX = min(i.uv.x, 1.0 - i.uv.x);
                half edgeY = min(i.uv.y, 1.0 - i.uv.y);
                half edge = min(edgeX, edgeY);
                half rimW = max(_RimWidth, 0.001);
                half rimMask = 1.0 - smoothstep(0.0, rimW, edge);

                half center = smoothstep(0.0, 0.42, edge);
                albedo = lerp(albedo, lerp(albedo, half3(1, 1, 1), 0.3), center * _CenterLift);

                half3 darkened = albedo * (1.0 - rimMask * _RimStrength * 0.55);
                half3 tinted = lerp(albedo, albedo * _RimColor.rgb, rimMask * _RimStrength);
                albedo = lerp(tinted, darkened, saturate(_RimOnlyDarken));

                albedo = max(albedo, half3(0.04, 0.04, 0.04)) * _Exposure;
                return half4(albedo, 1);
            }
            ENDHLSL
        }
    }

    Fallback "Custom/UnlitTextureNoFog"
}
