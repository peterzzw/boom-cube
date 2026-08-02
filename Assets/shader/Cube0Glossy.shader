// 占位：自定义 glossy 多次导致方块消失，第 3 关改走 URP Lit（Cube0GlossyStyle）。
Shader "BoomCube/Cube0Glossy"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.92, 0.92, 0.94, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _BaseColor;
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V vert(A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(_BaseColor.rgb, 1); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
