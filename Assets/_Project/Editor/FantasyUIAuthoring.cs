using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Shared Editor-only authoring helpers. Runtime controllers never construct their UI hierarchy.
static class FantasyUIAuthoring
{
    public static TMP_FontAsset Typeface;
    public static readonly Color Ink = new Color(.035f, .065f, .057f, .98f), Panel = new Color(.065f, .12f, .105f, .98f), Gold = new Color(.87f, .75f, .49f), Muted = new Color(.65f, .74f, .68f), Purple = new Color(.63f, .51f, .8f);
    public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5; var r = (RectTransform)go.transform; r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x, y); return r;
    }
    public static void Left(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); }
    public static void Right(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1); }
    public static void Center(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); }
    public static void Stretch(RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
    { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top); }
    public static Image Image(RectTransform rect, Color color, bool block = false)
    { var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = block; return image; }
    public static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, string text, float size, Color color, bool bold = false, bool wrap = false)
    {
        var r = Rect(name, parent, x, y, w, h); var t = r.gameObject.AddComponent<TextMeshProUGUI>(); t.font = Typeface; t.fontSize = size; t.text = text; t.color = color;
        t.alignment = TextAlignmentOptions.Center; t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; t.raycastTarget = false; t.enableAutoSizing = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; return t;
    }
    public static TMP_Text LeftText(string name, Transform parent, float x, float y, float w, float h, string text, float size, Color color, bool bold = false, bool wrap = false)
    { var t = Text(name, parent, x, y, w, h, text, size, color, bold, wrap); Left(t.rectTransform); t.alignment = TextAlignmentOptions.TopLeft; return t; }
    public static RectTransform Card(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = Rect(name, parent, x, y, w, h); Image(r, Ink, true);
        Image(Rect("Top Rule", r, 0, 0, w, 1), new Color(.57f, .51f, .32f)); Image(Rect("Bottom Rule", r, 0, -h + 1, w, 1), new Color(.3f, .36f, .27f));
        Image(Rect("Inlay", r, 0, -6, w - 12, 1), new Color(.45f, .42f, .28f, .45f)); return r;
    }
    public static Button Button(string name, Transform parent, float x, float y, float w, float h, string text, float size = 16, bool primary = false)
    {
        var r = Rect(name, parent, x, y, w, h); var image = Image(r, Color.white, true); var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image;
        var c = b.colors; c.normalColor = c.selectedColor = primary ? new Color(.27f, .36f, .24f) : new Color(.075f, .13f, .12f); c.highlightedColor = primary ? new Color(.36f, .47f, .3f) : new Color(.17f, .25f, .2f); c.pressedColor = new Color(.06f, .1f, .08f); c.disabledColor = new Color(.09f, .11f, .11f, .8f); c.fadeDuration = .12f; b.colors = c;
        Image(Rect("Top Border", r, 0, 0, w, 1), new Color(.69f, .61f, .4f, .7f));
        Text("Label", r, 0, -2, w - 12, h - 4, text, size, primary ? Gold : new Color(.9f, .91f, .84f), true); return b;
    }
    public static TowerSigilGraphic Sigil(string name, Transform parent, float x, float y, float size, string id)
    { var r = Rect(name, parent, x, y, size, size); var icon = r.gameObject.AddComponent<TowerSigilGraphic>(); icon.raycastTarget = false; RefString(icon, "towerId", id); return icon; }
    public static void Ref(Object o, string field, Object value)
    { var s = new SerializedObject(o); var p = s.FindProperty(field); if (p == null) throw new System.Exception(o.name + ": unknown field " + field); p.objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
    public static void Refs(Object o, string field, Object[] values)
    { var s = new SerializedObject(o); var p = s.FindProperty(field); p.arraySize = values.Length; for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; s.ApplyModifiedPropertiesWithoutUndo(); }
    public static void RefString(Object o, string field, string value)
    { var s = new SerializedObject(o); s.FindProperty(field).stringValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
    public static T Field<T>(Object o, string field) where T : Object => (T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    public static void Loop(params Selectable[] choices)
    {
        for (int i = 0; i < choices.Length; i++)
        { var n = choices[i].navigation; n.mode = Navigation.Mode.Explicit; n.selectOnUp = choices[(i + choices.Length - 1) % choices.Length]; n.selectOnDown = choices[(i + 1) % choices.Length]; n.selectOnLeft = n.selectOnUp; n.selectOnRight = n.selectOnDown; choices[i].navigation = n; }
    }
    public static void Remove(Transform parent, string name)
    { var child = parent.Find(name); if (child != null) Object.DestroyImmediate(child.gameObject); }
}
