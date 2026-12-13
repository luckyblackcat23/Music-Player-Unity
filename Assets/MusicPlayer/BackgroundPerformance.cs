using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class BackgroundPerformance : MonoBehaviour
{
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr hWnd);

    [SerializeField] int foregroundFPS = 20;
    [SerializeField] int backgroundFPS = 5;
    [SerializeField] int minimizedFPS = 2;

    IntPtr windowHandle;
    int currentFPS = -1;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        windowHandle = Globals.WindowHandle();
    }

    void Update()
    {
        bool minimized = IsIconic(windowHandle);

        int targetFPS = minimized ? minimizedFPS :
            Application.isFocused ? foregroundFPS : backgroundFPS;

        if (targetFPS == currentFPS)
            return;

        currentFPS = targetFPS;
        Application.targetFrameRate = targetFPS;
    }
}