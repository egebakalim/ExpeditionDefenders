using UnityEngine;

public static partial class AdvancedTowerArtBuilder
{
    static void Arcane(Transform model, Transform stone, Transform l2, Transform l3, Transform fire, out Transform floating, out Transform orbit)
    {
        Part(stone, "Octagonal Sanctum", "Column", "Stone", new Vector3(0, .32f, 0), new Vector3(.69f, 1.7f, .69f));
        Part(stone, "Lower Gold Collar", "Ring", "Gold", new Vector3(0, .56f, 0), Vector3.one * .72f);
        Part(stone, "Crown Platform", "Column", "StoneLight", new Vector3(0, 2.02f, 0), new Vector3(.83f, .19f, .83f));
        Part(stone, "Crown Inlay", "Ring", "Gold", new Vector3(0, 2.22f, 0), Vector3.one * .77f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI / 2; var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            Part(stone, "Carved Buttress", "Box", "StoneLight", p * .55f + Vector3.up * .35f, new Vector3(.2f, 1.2f, .2f), new Vector3(0, i * 90, 0));
            Part(stone, "Rune Diamond", "Crystal", "Rune", p * .71f + Vector3.up * .95f, new Vector3(.08f, .4f, .08f), new Vector3(0, i * 90, 0));
            Part(l2, "Crown Prong", "Roof", "Gold", p * .62f + Vector3.up * 2.18f, new Vector3(.17f, .55f, .17f));
            Part(l3, "Ascendant Rune", "Crystal", "Rune", p * .64f + Vector3.up * 2.7f, new Vector3(.11f, .55f, .11f));
        }
        floating = Group(model, "Levitating Amethyst", new Vector3(0, 2.57f, 0)); var crystal = Group(floating, "Crystal Geometry");
        Part(crystal, "Faceted Heart", "Crystal", "Amethyst", Vector3.zero, new Vector3(.46f, 1.45f, .46f));
        Part(crystal, "Bright Facet", "Crystal", "Rune", new Vector3(-.09f, .08f, -.1f), new Vector3(.26f, 1.08f, .26f)); Combine(crystal, "Arcane_Heart");
        orbit = Group(model, "Arcane Astrolabe", new Vector3(0, 2.93f, 0));
        Part(orbit, "Orbit Gold", "Ring", "Gold", Vector3.zero, Vector3.one * .7f, new Vector3(23, 0, 0));
        Part(l2, "Pedestal Inscription", "Ring", "Amethyst", new Vector3(0, .34f, 0), Vector3.one * .82f);
        Part(l3, "Upper Astrolabe", "Ring", "Gold", new Vector3(0, 3.45f, 0), Vector3.one * .6f, new Vector3(-22, 0, 0));
        Part(l3, "Crest Star", "Crystal", "Gold", new Vector3(0, 4.02f, 0), new Vector3(.11f, .31f, .11f));
        fire.SetParent(floating, false); fire.localPosition = new Vector3(0, .85f, 0);
    }
    static void Storm(Transform model, Transform stone, Transform l2, Transform l3, Transform fire, out Transform floating, out Transform orbit)
    {
        Part(stone, "Conductive Plinth", "Column", "StoneDark", new Vector3(0, .32f, 0), new Vector3(.7f, .45f, .7f));
        Part(stone, "Bronze Stem", "Column", "Bronze", new Vector3(0, .77f, 0), new Vector3(.33f, 1.6f, .33f));
        Part(stone, "Core Casing", "Column", "Iron", new Vector3(0, 1.2f, 0), new Vector3(.4f, .7f, .4f));
        for (int i = 0; i < 5; i++) Part(stone, "Conductive Coil", "Ring", "Bronze", new Vector3(0, 1 + i * .26f, 0), Vector3.one * (.49f - i * .025f));
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2 / 3; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Strut(stone, "Conductor Arm", p * .54f + Vector3.up * .76f, p * .68f + Vector3.up * 3.15f, .12f, "Iron");
            Part(stone, "Bronze Prong", "Roof", "Bronze", p * .68f + Vector3.up * 3.13f, new Vector3(.15f, .59f, .15f));
            Part(l2, "Electric Prong Tip", "Crystal", "Lightning", p * .68f + Vector3.up * 3.65f, new Vector3(.08f, .3f, .08f));
            Part(l3, "Overcharge Capacitor", "Crystal", "Lightning", p * .62f + Vector3.up * 2.08f, new Vector3(.16f, .6f, .16f));
        }
        floating = Group(model, "Electrical Core", new Vector3(0, 2.62f, 0));
        Part(floating, "Blue White Crystal", "Crystal", "Lightning", Vector3.zero, new Vector3(.27f, 1.23f, .27f));
        Part(floating, "Core Shard", "Crystal", "IceLight", new Vector3(.14f, .12f, 0), new Vector3(.1f, .8f, .1f));
        orbit = Group(model, "Gyroscopic Conductor", new Vector3(0, 2.78f, 0));
        Part(orbit, "Tilted Ring", "Ring", "Bronze", Vector3.zero, Vector3.one * .66f, new Vector3(55, 0, 0));
        Part(l2, "Amplifier Collar", "Ring", "Gold", new Vector3(0, 2.35f, 0), Vector3.one * .58f);
        Part(l3, "Upper Corona", "Ring", "Lightning", new Vector3(0, 3.75f, 0), Vector3.one * .57f, new Vector3(18, 0, 0));
        fire.SetParent(floating, false); fire.localPosition = new Vector3(0, .72f, 0);
    }
    static void Banner(Transform model, Transform stone, Transform l2, Transform l3, Transform fire, out Transform[] flags)
    {
        Part(stone, "Pedestal", "Column", "Stone", new Vector3(0, .32f, 0), new Vector3(.66f, .65f, .66f));
        Part(stone, "Pedestal Cornice", "Column", "StoneLight", new Vector3(0, .97f, 0), new Vector3(.76f, .16f, .76f));
        Part(stone, "Banner Pole", "Column", "Wood", new Vector3(-.62f, 1.08f, 0), new Vector3(.09f, 3.12f, .09f));
        Part(stone, "Pole Finial", "Crystal", "Gold", new Vector3(-.62f, 4.17f, 0), new Vector3(.15f, .4f, .15f));
        Strut(stone, "Crossbar", new Vector3(-.72f, 3.99f, 0), new Vector3(.87f, 3.99f, 0), .08f, "Gold");
        flags = new Transform[3];
        for (int i = 0; i < flags.Length; i++)
        {
            flags[i] = Group(i == 0 ? model : flags[i - 1], "Fabric Fold " + i, i == 0 ? new Vector3(-.5f, 3.94f, 0) : Vector3.down * .53f);
            Part(flags[i], "Crimson Cloth", "Box", "BannerRed", new Vector3(.63f, -.54f, 0), new Vector3(1.26f, .54f, .045f));
            Part(flags[i], "Gold Hem Left", "Box", "Gold", new Vector3(.025f, -.54f, -.03f), new Vector3(.05f, .54f, .025f));
            Part(flags[i], "Gold Hem Right", "Box", "Gold", new Vector3(1.235f, -.54f, -.03f), new Vector3(.05f, .54f, .025f));
        }
        // Emblem appears on both faces of the cloth, readable from the orbiting camera.
        for (int side = -1; side <= 1; side += 2) Part(flags[1], "Golden Defender Crest", "Crystal", "Gold", new Vector3(.63f, -.47f, side * .045f), new Vector3(.28f, .6f, .025f));
        Part(l2, "Honour Inlay", "Ring", "Gold", new Vector3(0, 1.15f, 0), Vector3.one * .73f);
        for (int i = -1; i <= 1; i += 2)
        {
            Part(l2, "Pedestal Crest", "Crystal", "Gold", new Vector3(i * .45f, .53f, -.57f), new Vector3(.11f, .34f, .07f));
            Part(l3, "Ceremonial Standard", "Box", "BannerRed", new Vector3(i * .65f, 1.15f, .54f), new Vector3(.3f, .9f, .05f));
            Part(l3, "Standard Finial", "Crystal", "Gold", new Vector3(i * .65f, 2.06f, .54f), new Vector3(.09f, .24f, .09f));
        }
        Part(l3, "Golden Oath Ring", "Ring", "Gold", new Vector3(0, .35f, 0), Vector3.one * .84f);
        fire.SetParent(model, false); fire.localPosition = new Vector3(0, 3, 0);
    }
}
