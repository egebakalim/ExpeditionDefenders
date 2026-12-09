using UnityEngine;
using UnityEngine.UI;

// Resolution-independent original UI artwork; no texture imports or vector package required.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ExpeditionEmblem : MaskableGraphic
{
    [SerializeField] private bool victory = true;
    public void SetVictory(bool value) { if (victory == value) return; victory = value; SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Color gold = new Color(.87f, .69f, .34f), light = new Color(1, .87f, .53f), shadow = new Color(.49f, .34f, .16f);
        if (victory)
        {
            Poly(vh, shadow, new Vector2(15, 78), new Vector2(5, 78), new Vector2(8, 55), new Vector2(26, 45), new Vector2(29, 54), new Vector2(17, 61));
            Poly(vh, shadow, new Vector2(85, 78), new Vector2(95, 78), new Vector2(92, 55), new Vector2(74, 45), new Vector2(71, 54), new Vector2(83, 61));
            Poly(vh, gold, new Vector2(20, 88), new Vector2(80, 88), new Vector2(72, 53), new Vector2(57, 39), new Vector2(43, 39), new Vector2(28, 53));
            Poly(vh, light, new Vector2(24, 88), new Vector2(50, 88), new Vector2(43, 46), new Vector2(33, 55));
            Poly(vh, gold, new Vector2(44, 41), new Vector2(56, 41), new Vector2(57, 23), new Vector2(43, 23));
            Poly(vh, shadow, new Vector2(32, 24), new Vector2(68, 24), new Vector2(75, 12), new Vector2(25, 12));
            Poly(vh, light, new Vector2(29, 16), new Vector2(71, 16), new Vector2(73, 11), new Vector2(27, 11));
            Poly(vh, new Color(.97f, .92f, .72f), new Vector2(50, 76), new Vector2(54, 67), new Vector2(64, 66), new Vector2(57, 60), new Vector2(59, 50), new Vector2(50, 55), new Vector2(41, 50), new Vector2(43, 60), new Vector2(36, 66), new Vector2(46, 67));
        }
        else
        {
            Color edge = new Color(.66f, .52f, .45f), red = new Color(.55f, .22f, .25f), dark = new Color(.19f, .12f, .15f);
            Poly(vh, edge, new Vector2(16, 86), new Vector2(48, 96), new Vector2(76, 87), new Vector2(78, 52), new Vector2(66, 30), new Vector2(45, 10), new Vector2(25, 28), new Vector2(13, 51));
            Poly(vh, red, new Vector2(23, 80), new Vector2(48, 88), new Vector2(69, 81), new Vector2(70, 53), new Vector2(60, 35), new Vector2(45, 21), new Vector2(31, 35), new Vector2(21, 53));
            Poly(vh, dark, new Vector2(48, 94), new Vector2(39, 68), new Vector2(54, 57), new Vector2(38, 39), new Vector2(45, 11), new Vector2(53, 40), new Vector2(65, 58), new Vector2(48, 70), new Vector2(57, 92));
            Poly(vh, edge, new Vector2(82, 44), new Vector2(94, 38), new Vector2(85, 24), new Vector2(76, 31));
            Poly(vh, shadow, new Vector2(10, 21), new Vector2(21, 17), new Vector2(17, 7), new Vector2(6, 11));
        }
    }
    private void Poly(VertexHelper vh, Color tint, params Vector2[] points)
    {
        int start = vh.currentVertCount; Rect r = rectTransform.rect;
        for (int i = 0; i < points.Length; i++)
            vh.AddVert(new Vector3(r.xMin + points[i].x / 100 * r.width, r.yMin + points[i].y / 100 * r.height), tint, Vector2.zero);
        for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(start, start + i, start + i + 1);
    }
}
