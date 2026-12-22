using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;

public static class Globals
{
    //public const Int32 BUFFER_SIZE = 512; // Unmodifiable
    //public static String FILE_NAME = "Output.txt"; // Modifiable
    //public static readonly String CODE_PREFIX = "US-"; // Unmodifiable

    public static readonly bool debug = false;

    public const string SaveFolderName = "MusicPlayer";
    public static readonly string SaveFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SaveFolderName);

    public static string SongsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
    public static string PlaylistsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Playlists");

    public const string GameName = "MusicPlayer";

    public static void OpenSavePath()
    {
        Process.Start(SaveFolderPath);
    }

    //lot of this stuff only works on windows. fix that later.

    public static IntPtr WindowHandle()
    {
#if UNITY_EDITOR
        UnityEngine.Debug.LogWarning("Active window is the editor window");
#endif

        return Process.GetCurrentProcess().MainWindowHandle;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    const int SW_MINIMIZE = 6;
    const int SW_MAXIMIZE = 3;
    const int SW_RESTORE = 9;

    public static void Minimize()
    {
        ShowWindow(WindowHandle(), SW_MINIMIZE);
    }

    public static void Maximize()
    {
        ShowWindow(WindowHandle(), SW_MAXIMIZE);
    }

    public static void Restore()
    {
        ShowWindow(WindowHandle(), SW_RESTORE);
    }

    [DllImport("user32.dll")]
    static extern bool IsZoomed(IntPtr hWnd);

    public static void ToggleMaximize()
    {
        if (IsZoomed(WindowHandle()))
            Restore();
        else
            Maximize();
    }

    public static bool IsMaximized()
    {
        return IsZoomed(WindowHandle());
    }
#endif
}
