// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 在相机最终画面上 Blit 水波纹，不插入场景 Mesh、不截帧、不改 timeScale。
/// </summary>
public class ScreenWaterRippleFeature : ScriptableRendererFeature
{
    class RipplePass : ScriptableRenderPass
    {
        static readonly int TempId = Shader.PropertyToID("_ScreenWaterRippleTemp");

        Material mat;
        RenderTargetIdentifier source;

        public RipplePass(Material material)
        {
            mat = material;
            // 在透明物体之后、直接对当前颜色缓冲做折射（不动逻辑时间）
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }

        public void Setup(RenderTargetIdentifier cameraColor)
        {
            source = cameraColor;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (mat == null || !ScreenWaterRippleFx.IsEffectActive)
                return;

            ScreenWaterRippleFx.ApplyToMaterial(mat);

            var desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;

            var cmd = CommandBufferPool.Get("ScreenWaterRipple");
            cmd.GetTemporaryRT(TempId, desc, FilterMode.Bilinear);
            // 对当前帧颜色做折射 Blit（实况，非截图）
            Blit(cmd, source, TempId, mat, 0);
            Blit(cmd, TempId, source);
            cmd.ReleaseTemporaryRT(TempId);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }

    [SerializeField] Shader shader;

    Material mat;
    RipplePass pass;

    public override void Create()
    {
        if (shader == null)
            shader = Shader.Find("BoomCube/ScreenWaterRipple");

        if (shader != null)
        {
            if (mat != null)
                CoreUtils.Destroy(mat);
            mat = CoreUtils.CreateEngineMaterial(shader);
            mat.SetFloat("_Strength", 0.014f);
        }

        pass = new RipplePass(mat);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (mat == null || !ScreenWaterRippleFx.IsEffectActive)
            return;

        if (renderingData.cameraData.cameraType != CameraType.Game)
            return;

        pass.Setup(renderer.cameraColorTarget);
        renderer.EnqueuePass(pass);
    }
}
