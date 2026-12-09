using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The map owns its temporary global presentation settings. Failed generation never applies them.
public sealed class EnvironmentLightingScope : MonoBehaviour
{
    private readonly List<Renderer> tinted = new List<Renderer>();
    private readonly List<MaterialPropertyBlock> oldBlocks = new List<MaterialPropertyBlock>();
    private bool applied;
    private AmbientMode oldMode;
    private Color sky, equator, ground, sunColor, background;
    private Light sun;
    private Camera cameraTarget;
    private CameraClearFlags clearFlags;
    public void Apply(EnvironmentTheme theme)
    {
        if (applied || theme == null) return;
        oldMode = RenderSettings.ambientMode; sky = RenderSettings.ambientSkyColor;
        equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
        sun = RenderSettings.sun;
        if (sun == null)
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) { sun = light; break; }
        if (sun != null) { sunColor = sun.color; sun.color = theme.Sunlight; }
        cameraTarget = Camera.main;
        if (cameraTarget != null) { background = cameraTarget.backgroundColor; clearFlags = cameraTarget.clearFlags; cameraTarget.clearFlags = CameraClearFlags.SolidColor; cameraTarget.backgroundColor = theme.Background; }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = theme.AmbientSky;
        RenderSettings.ambientEquatorColor = theme.AmbientEquator;
        RenderSettings.ambientGroundColor = theme.AmbientGround;
        applied = true;
    }
    public void TintMasonry(Transform root, Color tint)
    {
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            var material = renderer.sharedMaterial;
            if (material == null || !material.name.Contains("Stone")) continue;
            var previous = new MaterialPropertyBlock(); renderer.GetPropertyBlock(previous);
            tinted.Add(renderer); oldBlocks.Add(previous);
            var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", material.GetColor("_BaseColor") * tint); renderer.SetPropertyBlock(block);
        }
    }
    private void OnDestroy()
    {
        for (int i = 0; i < tinted.Count; i++) if (tinted[i] != null) tinted[i].SetPropertyBlock(oldBlocks[i]);
        if (!applied) return;
        RenderSettings.ambientMode = oldMode; RenderSettings.ambientSkyColor = sky;
        RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
        if (sun != null) sun.color = sunColor;
        if (cameraTarget != null) { cameraTarget.backgroundColor = background; cameraTarget.clearFlags = clearFlags; }
    }
}
