Shader "BoomCube/PixelBlock"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _PixelSteps ("Color Steps", Range(2, 16)) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _PixelSteps;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // 法线吸附到主轴 → 六面体硬边面明暗（像素方块感）
                float3 n = normalize(i.normalWS);
                float3 an = abs(n);
                float3 faceN = an.x >= an.y && an.x >= an.z
                    ? float3(sign(n.x), 0, 0)
                    : (an.y >= an.z ? float3(0, sign(n.y), 0) : float3(0, 0, sign(n.z)));

                float ndl = saturate(dot(faceN, normalize(float3(0.4, 1.0, 0.35))));
                // 三档明暗：暗面 / 侧面 / 亮面
                float shade = ndl > 0.66 ? 1.0 : (ndl > 0.33 ? 0.72 : 0.48);

                float steps = max(2.0, _PixelSteps);
                float3 c = _BaseColor.rgb * shade;
                c = floor(c * steps + 1e-4) / steps;

                float luma = dot(c, float3(0.299, 0.587, 0.114));
                c = saturate(lerp(luma.xxx, c, 1.35));

                return half4(c, 1);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
