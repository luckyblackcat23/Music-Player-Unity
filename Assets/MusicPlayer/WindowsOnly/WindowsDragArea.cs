using UnityEngine;

public sealed class WindowsDragArea : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private int dragTop = 0;
    private int dragLeft = 80;
    private int dragRight = 120;
    private int dragBottom = 40;

    private void Start()
    {
        var hwnd = Globals.WindowHandle();

        Debug.Log($"Unity HWND: 0x{hwnd.ToInt64():X}");

        if (hwnd == System.IntPtr.Zero)
        {
            Debug.LogError("Could not obtain the Unity window handle.");
            return;
        }

        bool success = WindowsWindow.Initialize(
            hwnd, dragTop, dragLeft, dragRight, dragBottom);

        Debug.Log($"Drag area initialization: {success}");
    }
#endif
}
