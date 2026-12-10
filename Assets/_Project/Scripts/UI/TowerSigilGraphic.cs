using UnityEngine;
using UnityEngine.UI;

// Original lightweight UI symbols, authored as geometry so they stay sharp at every resolution.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TowerSigilGraphic : MaskableGraphic
{
    [SerializeField] private string towerId = "crystal";
    public void SetTower(string id) { if (towerId == id) return; towerId = id; SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); Color gold = new Color(.87f, .74f, .46f), pale = new Color(.88f, .9f, .8f), purple = new Color(.61f, .45f, .86f);
        if (towerId == "crystal" || towerId == "arcane")
        {
            Ring(vh, new Color(.45f, .34f, .61f), new Vector2(50, 50), 43, 1.2f);
            Poly(vh, purple, V(50, 88), V(76, 57), V(50, 14), V(24, 57));
            Poly(vh, new Color(.8f, .67f, 1), V(50, 88), V(50, 14), V(24, 57));
            Poly(vh, new Color(.37f, .25f, .6f), V(50, 88), V(76, 57), V(50, 49));
            Poly(vh, pale, V(50, 84), V(53, 59), V(71, 57), V(53, 54), V(50, 33), V(47, 54), V(29, 57), V(47, 59));
            if (towerId == "arcane")
            {
                Poly(vh, gold, V(24, 14), V(76, 14), V(72, 5), V(28, 5));
                Line(vh, gold, V(20, 22), V(15, 42), 3); Line(vh, gold, V(80, 22), V(85, 42), 3);
            }
        }
        else if (towerId == "archer")
        {
            Line(vh, gold, V(36, 83), V(64, 66), 6); Line(vh, gold, V(64, 66), V(64, 34), 6); Line(vh, gold, V(64, 34), V(36, 17), 6); Line(vh, pale, V(36, 83), V(36, 17), 1.6f);
            Line(vh, pale, V(13, 50), V(83, 50), 4); Poly(vh, gold, V(86, 50), V(69, 62), V(73, 50), V(69, 38));
        }
        else if (towerId == "cannon")
        {
            Poly(vh, pale, V(20, 48), V(68, 76), V(82, 56), V(35, 32)); Poly(vh, gold, V(25, 31), V(73, 31), V(80, 18), V(18, 18));
            Ring(vh, gold, V(34, 26), 12, 5); Ring(vh, gold, V(68, 26), 12, 5); Line(vh, new Color(.1f, .16f, .14f), V(74, 72), V(85, 57), 7);
        }
        else if (towerId == "frost")
        {
            Color ice = new Color(.53f, .82f, .94f);
            for (int i = 0; i < 6; i++)
            { float a = i * Mathf.PI / 3; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Line(vh, ice, V(50, 50), V(50, 50) + d * 37, 4); Vector2 p = V(50, 50) + d * 25, side = new Vector2(-d.y, d.x); Line(vh, ice, p, p - d * 9 + side * 8, 3); Line(vh, ice, p, p - d * 9 - side * 8, 3); }
            Poly(vh, pale, V(50, 61), V(61, 50), V(50, 39), V(39, 50));
        }
        else if (towerId == "war_banner")
        {
            Line(vh, gold, V(27, 13), V(27, 88), 5); Poly(vh, new Color(.65f, .25f, .32f), V(31, 82), V(80, 82), V(80, 37), V(57, 49), V(31, 37));
            Poly(vh, gold, V(55, 73), V(66, 62), V(55, 51), V(44, 62)); Line(vh, gold, V(18, 13), V(36, 13), 4);
            Poly(vh, pale, V(13, 12), V(42, 12), V(47, 5), V(8, 5));
        }
        else
        {
            Ring(vh, new Color(.39f, .51f, .64f), V(50, 50), 40, 1.5f);
            Poly(vh, new Color(.69f, .81f, 1), V(58, 91), V(25, 46), V(47, 46), V(39, 9), V(78, 59), V(55, 59));
            Poly(vh, gold, V(58, 91), V(46, 59), V(55, 59), V(78, 59));
            Line(vh, gold, V(18, 30), V(14, 65), 3); Line(vh, gold, V(82, 30), V(86, 65), 3);
            Poly(vh, gold, V(28, 14), V(71, 14), V(76, 7), V(23, 7));
        }
    }
    static Vector2 V(float x, float y) => new Vector2(x, y);
    void Ring(VertexHelper vh, Color tint, Vector2 center, float radius, float width)
    { for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20, b = (i + 1) * Mathf.PI / 20; Line(vh, tint, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, width); } }
    void Line(VertexHelper vh, Color tint, Vector2 a, Vector2 b, float width)
    { Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f; Poly(vh, tint, a + n, b + n, b - n, a - n); }
    void Poly(VertexHelper vh, Color tint, params Vector2[] points)
    {
        Rect r = rectTransform.rect; int first = vh.currentVertCount;
        foreach (var p in points) vh.AddVert(new Vector3(r.xMin + p.x * r.width / 100, r.yMin + p.y * r.height / 100), tint, Vector2.zero);
        for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(first, first + i, first + i + 1);
    }
}
