using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class ThirdHitSplitFeature : FullScreenPassRendererFeature
{
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (Shader.GetGlobalFloat("_MikuSplitAmount") > 0f &&
            renderingData.cameraData.camera == Camera.main)
            base.AddRenderPasses(renderer, ref renderingData);
    }
}
