Shader "BoomCube/BackdropFreeze"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FreezeAmount ("Freeze", Range(0, 1)) = 0
        _IceColor ("Ice Color", Color) = (0.72, 0.90, 1.0, 1)
        _ParallaxScale ("Parallax", Range(0, 0.2)) = 0.08
        _IceContrast ("Ice Contrast", Range(1, 6)) = 2.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry-50"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BackdropFreeze"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Fog { Mode Off }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _FreezeAmount;
                float4 _IceColor;
                float _ParallaxScale;
                float _IceContrast;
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
                float3 positionWS : TEXCOORD1;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float frostNoise(float2 uv)
            {
                float n = 0.0;
                float2 p = uv * 10.0;
                n += hash21(floor(p)) * 0.5;
                p *= 2.05;
                n += hash21(floor(p)) * 0.3;
                p *= 2.1;
                n += hash21(floor(p)) * 0.2;
                return n;
            }

            float3 BlendOverlay(float3 base, float3 blend)
            {
                float3 r;
                r.r = base.r < 0.5 ? (2.0 * base.r * blend.r) : (1.0 - 2.0 * (1.0 - base.r) * (1.0 - blend.r));
                r.g = base.g < 0.5 ? (2.0 * base.g * blend.g) : (1.0 - 2.0 * (1.0 - base.g) * (1.0 - blend.g));
                r.b = base.b < 0.5 ? (2.0 * base.b * blend.b) : (1.0 - 2.0 * (1.0 - base.b) * (1.0 - blend.b));
                return r;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float freeze = saturate(_FreezeAmount);
                float2 uv = i.uv;

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                float height = saturate(dot(col.rgb, float3(0.299, 0.587, 0.114)));
                height = saturate(height * 0.65 + frostNoise(uv * 3.0) * 0.45);

                // 对齐 three.js parallaxUV：用视角偏移采样深层冰
                // 背景板朝向相机，用世界视线在板平面上的分量作偏移（不依赖切线）
                float3 viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float2 paraOff = viewWS.xy * (height * _ParallaxScale * freeze);
                float2 uvDeep = uv - paraOff;

                half4 deep = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvDeep);
                float3 deepIce = lerp(deep.rgb, _IceColor.rgb, 0.55);
                deepIce = lerp(deepIce, dot(deepIce, float3(0.299, 0.587, 0.114)).xxx, 0.35);

                float3 topIce = lerp(col.rgb, _IceColor.rgb, 0.4);
                topIce = lerp(topIce, dot(topIce, float3(0.299, 0.587, 0.114)).xxx, 0.55);
                topIce += (frostNoise(uv * 6.0) - 0.5) * 0.12;

                float3 ice = BlendOverlay(topIce, deepIce);
                ice = saturate(ice * _IceContrast);
                ice = lerp(ice, _IceColor.rgb, 0.18);

                float3 rgb = lerp(col.rgb, ice, freeze);
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
