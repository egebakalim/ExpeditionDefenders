using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class AdvancedTowerArtBuilder
{
    static void BuildEffects()
    {
        effects.Clear();
        foreach (string name in new[] { "ArcaneFire", "ArcaneImpact", "ArcaneBossImpact", "ArcaneBeam", "StormFire", "StormImpact", "StormBeam", "BannerGain", "BannerLose" })
        {
            var root = new GameObject(name); root.layer = 2; var effect = root.AddComponent<PooledCombatEffect>();
            bool arcane = name.StartsWith("Arcane"), banner = name.StartsWith("Banner"); Color tint = arcane ? new Color(.75f, .46f, 1) : banner ? new Color(1, .77f, .31f) : new Color(.55f, .87f, 1);
            if (name.EndsWith("Beam"))
            {
                var line = Group(root.transform, "Captured Segment").gameObject.AddComponent<LineRenderer>(); line.useWorldSpace = true; line.positionCount = 0; line.enabled = false;
                line.sharedMaterial = materials["Shard"]; line.startColor = line.endColor = tint; line.widthMultiplier = arcane ? .09f : .065f;
                line.numCapVertices = 2; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                line.sortingOrder = 1;
                var outline = Group(root.transform, "Segment Outline").gameObject.AddComponent<LineRenderer>(); outline.useWorldSpace = true; outline.positionCount = 0; outline.enabled = false;
                outline.sharedMaterial = materials["Shard"]; outline.startColor = outline.endColor = arcane ? new Color(.19f, .07f, .34f, .9f) : new Color(.05f, .22f, .42f, .95f);
                outline.widthMultiplier = arcane ? .15f : .13f; outline.numCapVertices = 2; outline.shadowCastingMode = ShadowCastingMode.Off; outline.receiveShadows = false; outline.sortingOrder = 0;
                Ref(effect, "segmentOutline", outline);
                Ref(effect, "segment", line); Number(effect, "segmentLifetime", arcane ? .25f : .24f);
                var s = new SerializedObject(effect); s.FindProperty("jagged").boolValue = !arcane; s.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                bool fire = name.EndsWith("Fire"), boss = name.Contains("Boss"), lose = name.EndsWith("Lose");
                int count = banner ? 5 : fire ? 5 : boss ? 16 : 9;
                var ps = Group(root.transform, "Motes").gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = .5f; main.startLifetime = banner ? .5f : .3f; main.startSpeed = fire ? .9f : boss ? 2.1f : 1.4f; main.startSize = banner ? .06f : boss ? .14f : .08f; main.startColor = tint; main.maxParticles = count + 2; main.simulationSpace = ParticleSystemSimulationSpace.World; main.useUnscaledTime = false;
                var emission = ps.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = banner ? .5f : .08f;
                var color = ps.colorOverLifetime; color.enabled = true; var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(lose ? .45f : .9f, 0), new GradientAlphaKey(0, 1) }); color.color = gradient;
                var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = materials["Add"]; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            }
            Number(effect, "maxLifetime", 1.2f);
            if (name == "StormBeam" || name == "StormImpact")
            {
                // Reserve one complete four-link chain even if other families reached the shared cap.
                var serialized = new SerializedObject(effect); serialized.FindProperty("minimumPrewarm").intValue = 4; serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Fx + name + ".prefab"); effects[name] = prefab.GetComponent<PooledCombatEffect>(); Object.DestroyImmediate(root);
        }
    }
}
