using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class ProgressionUIRegression
{
    static void Layout(string name)
    {
        Canvas.ForceUpdateCanvases();
        var labels = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        foreach (var label in labels) label.ForceMeshUpdate();
        string[] overflow = labels.Where(t => t.isTextOverflowing).Select(t => t.name + "=" + t.text.Replace('\n', ' ')).ToArray();
        Check(overflow.Length == 0, name + ": no active TMP text overflow" + (overflow.Length > 0 ? " / " + string.Join("; ", overflow) : ""));
        Check(labels.All(t => t.font != null && t.font.atlasTexture != null && !t.enableAutoSizing), name + ": crisp existing SDF fonts with explicit sizes");
        Check(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).All(c => c.pixelPerfect && c.renderMode == RenderMode.ScreenSpaceOverlay && c.GetComponent<CanvasScaler>().uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize), name + ": root Canvas scaling and pixel alignment are configured");
        Check(Camera.main.pixelWidth == (name.Contains("1920") ? 1920 : 2560), name + ": actual camera render width agrees with requested desktop resolution");
        bool inside = true; foreach (var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        { var corners = new Vector3[4]; button.GetComponent<RectTransform>().GetWorldCorners(corners); inside &= corners.All(p => p.x >= -.5f && p.y >= -.5f && p.x <= Camera.main.pixelWidth + .5f && p.y <= Camera.main.pixelHeight + .5f); }
        Check(inside, name + ": every active button remains inside the viewport");
    }
    static object ViewGroup()
    {
        var assembly = typeof(Editor).Assembly; var type = assembly.GetType("UnityEditor.GameViewSizes"); var singleton = typeof(ScriptableSingleton<>).MakeGenericType(type); var sizes = singleton.GetProperty("instance").GetValue(null);
        return type.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
    }
    static void Resolution(int width, int height)
    {
        var assembly = typeof(Editor).Assembly; var type = assembly.GetType("UnityEditor.GameView"); var view = EditorWindow.GetWindow(type); var property = type.GetProperty("selectedSizeIndex");
        if (!SessionState.GetBool("M2425.ViewSaved", false)) { SessionState.SetInt("M2425.OriginalSize", (int)property.GetValue(view)); SessionState.SetBool("M2425.ViewSaved", true); }
        var group = ViewGroup(); var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)width, height, "M2425 temporary " + width + "x" + height });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); property.SetValue(view, (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1); view.Focus();
    }
    static void RestoreResolution()
    {
        if (!SessionState.GetBool("M2425.ViewSaved", false)) return;
        var type = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); type.GetProperty("selectedSizeIndex").SetValue(EditorWindow.GetWindow(type), SessionState.GetInt("M2425.OriginalSize", 0));
        var group = ViewGroup(); var text = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
        for (int i = text.Length - 1; i >= 0; i--) if (text[i].Contains("M2425 temporary")) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
        SessionState.SetBool("M2425.ViewSaved", false);
    }
}
