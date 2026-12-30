using UnityEngine.UIElements;
using UnityEngine;

public class OptionsMenu : MonoBehaviour
{
    [SerializeField] PanelRenderer document;
    [SerializeField] PanelSettings panelSettings;

    public static bool visible;
    static VisualElement Root;

    Button exitButton;

    //Option Elements
    //accent theme
    Slider themeRed;
    Slider themeGreen;
    Slider themeBlue;

    Button resetAccent;

    //screen scale mode
    EnumField screenScaleMode;

    public static SaveEnum<PanelScaleMode> screenScaleModeSave = new SaveEnum<PanelScaleMode>("ScreenScaleMode");
    
    //constant pixel size
    //scale

    //scale with screen size
    //vector2field screen x and y 

    //audio normalisation
    Toggle audioNormalisation;

    //song info display mode
    EnumField songInfoDisplayMode;

    Toggle discordRichPresence;
    Button connectDiscord;

    public static SaveEnum<SongInfoDisplayMode> SIDisplayMode = new SaveEnum<SongInfoDisplayMode>("SongInfoDisplayMode", defaultValue: SongInfoDisplayMode.ArtDisplay);

    int uiVersion = 0;

    void Awake()
    {
        document.RegisterUIReloadCallback(OnUIReload);
    }

    void OnDestroy()
    {
        document.UnregisterUIReloadCallback(OnUIReload);
    }

    private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        // The version number only changes when the UI actually reloads, 
        // so this checks prevents duplicated elements.
        if (uiVersion == version)
            return;

        uiVersion = version;

        Root = root;

        //topBar = Root.Q<VisualElement>("TopBar");
        exitButton = Root.Q<Button>("ExitButton");

        themeRed = Root.Q<Slider>("ThemeRed");
        themeGreen = Root.Q<Slider>("ThemeGreen");
        themeBlue = Root.Q<Slider>("ThemeBlue");

        resetAccent = Root.Q<Button>("ResetAccent");

        screenScaleMode = Root.Q<EnumField>("ScreenScaleMode");

        audioNormalisation = Root.Q<Toggle>("AudioNormalisation");

        songInfoDisplayMode = Root.Q<EnumField>("SongInfoDisplayMode");

        discordRichPresence = Root.Q<Toggle>("DiscordRichPresence");
        connectDiscord = Root.Q<Button>("ConnectDiscord");

        exitButton.clicked += ExitOptionsMenu;

        themeRed.value = UIController.accent.Get().r;
        themeGreen.value = UIController.accent.Get().g;
        themeBlue.value = UIController.accent.Get().b;

        themeRed.RegisterValueChangedCallback((evt) => UIController.accent.SetRed(evt.newValue));
        themeGreen.RegisterValueChangedCallback((evt) => UIController.accent.SetGreen(evt.newValue));
        themeBlue.RegisterValueChangedCallback((evt) => UIController.accent.SetBlue(evt.newValue));

        themeRed.RegisterValueChangedCallback((evt) => UIController.ApplyAccent());
        themeGreen.RegisterValueChangedCallback((evt) => UIController.ApplyAccent());
        themeBlue.RegisterValueChangedCallback((evt) => UIController.ApplyAccent());

        resetAccent.clicked += () => UIController.accent.Set(SystemTheme.GetAccentColour());

        screenScaleMode.value = screenScaleModeSave.Get();

        screenScaleMode.RegisterValueChangedCallback((evt) =>
        {
            screenScaleModeSave.Set((PanelScaleMode)evt.newValue);
            panelSettings.scaleMode = (PanelScaleMode)evt.newValue;
        });

        audioNormalisation.value = MusicPlayer.AudioNormalisationEnabled;

        audioNormalisation.RegisterValueChangedCallback((evt) => MusicPlayer.AudioNormalisationEnabled.Set(evt.newValue));

        songInfoDisplayMode.value = SIDisplayMode.Get();

        songInfoDisplayMode.RegisterValueChangedCallback((evt) =>
        {
            SIDisplayMode.Set((SongInfoDisplayMode)evt.newValue);
            UIController.Instance.RebuildSongList();
            UIController.Instance.RebuildSongQueue();
        });

        discordRichPresence.value = DiscordManager.EnableRichPresence;

        discordRichPresence.RegisterValueChangedCallback((evt) => DiscordManager.EnableRichPresence.Set(evt.newValue));

        connectDiscord.clicked += () => DiscordManager.StartOAuthFlow();

        //hide on start
        Root.style.display = DisplayStyle.None;
    }

    public static void ExitOptionsMenu()
    {
        SaveManager.MainSave().Save();
        Root.style.display = DisplayStyle.None;
        visible = false;
    }

    public static void ShowOptionsMenu()
    {
        Root.style.display = DisplayStyle.Flex;
        visible = true;
    }
}

public enum SongInfoDisplayMode
{
    [Tooltip("much MUCH faster for loading entries")]
    FlatDisplay,
    [Tooltip("Slower, due to loading album art being expensive")]
    ArtDisplay
}