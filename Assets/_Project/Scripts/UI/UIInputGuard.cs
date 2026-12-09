using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class UIInputGuard
{
    private static EventSystem owner;
    private static PointerEventData pointer;
    private static readonly List<RaycastResult> results = new List<RaycastResult>();

    public static bool IsPointerOverUI()
    {
        var current = EventSystem.current;
        if (current == null || Mouse.current == null) return false;
        if (owner != current || pointer == null)
        {
            owner = current;
            pointer = new PointerEventData(current);
        }
        pointer.Reset();
        pointer.position = Mouse.current.position.ReadValue();
        current.RaycastAll(pointer, results);
        bool blocked = false;
        foreach (var result in results)
            if (result.module is GraphicRaycaster) { blocked = true; break; }
        results.Clear();
        return blocked;
    }
}
