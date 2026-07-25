Shader "BoomCube/ScreenWaterRipple"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Strength ("Strength", Range(0, 0.08)) = 0.014
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ScreenRippleBlit"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_RIPPLES 24

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Strength;
            CBUFFER_END

            float _WaterTime;
            float4 _Ripples[MAX_RIPPLES];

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

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            void accumulateRipple(float4 r, float2 uv, inout float2 offset, inout float highlight)
            {
                if (r.z < -50.0) return;
                float age = _WaterTime - r.z;
                if (age < 0.0 || age > 2.2) return;

                float2 d = uv - r.xy;
                d.x *= _ScreenParams.x / _ScreenParams.y;

                float dist = length(d);
                float speed = 0.48;
                float wave = dist - age * speed;
                float envelope = exp(-age * 1.5) * exp(-dist * 5.0) * r.w;
                float ring = sin(wave * 40.0) * exp(-abs(wave) * 12.0);
                float amp = envelope * ring;

                float2 dir = dist > 1e-5 ? d / dist : float2(0, 0);
                offset += dir * amp * _Strength * 12.0;
                highlight += saturate(amp * 3.5) * (1.0 - age / 2.2) * 0.045;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 offset = 0;
                float highlight = 0;
                [unroll]
                for (int n = 0; n < MAX_RIPPLES; n++)
                    accumulateRipple(_Ripples[n], uv, offset, highlight);

                offset.x *= _ScreenParams.y / _ScreenParams.x;
                float2 uv2 = saturate(uv + offset);

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv2);
                col.rgb += highlight;
                return col;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
