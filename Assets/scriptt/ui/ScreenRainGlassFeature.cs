// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 全屏雨滴玻璃 Blit（原创 BoomCube/ScreenRainGlass），与水波纹 Feature 并列。
/// </summary>
public class ScreenRainGlassFeature : ScriptableRendererFeature
{
    class RainPass : ScriptableRenderPass
    {
        static readonly int TempId = Shader.PropertyToID("_ScreenRainGlassTemp");

        Material mat;
        RenderTargetIdentifier source;

        public RainPass(Material material)
        {
            mat = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }

        public void Setup(RenderTargetIdentifier cameraColor)
        {
            source = cameraColor;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (mat == null || !ScreenRainGlassFx.IsActive)
                return;

            ScreenRainGlassFx.ApplyToMaterial(mat);

            var desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;

            var cmd = CommandBufferPool.Get("ScreenRainGlass");
            cmd.GetTemporaryRT(TempId, desc, FilterMode.Bilinear);
            Blit(cmd, source, TempId, mat, 0);
            Blit(cmd, TempId, source);
            cmd.ReleaseTemporaryRT(TempId);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }

    [SerializeField] Shader shader;

    Material mat;
    RainPass pass;

    public override void Create()
    {
        if (shader == null)
            shader = Shader.Find("BoomCube/ScreenRainGlass");

        if (shader != null)
        {
            if (mat != null)
                CoreUtils.Destroy(mat);
            mat = CoreUtils.CreateEngineMaterial(shader);
        }

        pass = new RainPass(mat);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (mat == null || !ScreenRainGlassFx.IsActive)
            return;

        if (renderingData.cameraData.cameraType != CameraType.Game)
            return;

        pass.Setup(renderer.cameraColorTarget);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        if (mat != null)
        {
            CoreUtils.Destroy(mat);
            mat = null;
        }
    }
}
