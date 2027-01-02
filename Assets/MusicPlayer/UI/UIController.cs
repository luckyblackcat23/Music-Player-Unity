using MyBox;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class UIController : Singleton<UIController>
{
    class ListItemData
    {
        public FileNode playlist;
        public string SongPath;
        public bool AlbumCoverAcquired;
    }

    public static bool UIReady;

    public bool playbackSliderDragged;

    Playlist selectedPlaylist;
    
    [Header("UI")]
    [SerializeField] PanelRenderer document;

    public static SongInfoDisplayMode songInfoDisplayMode = SongInfoDisplayMode.ArtDisplay;

    [SerializeField] VisualTreeAsset songItemTemplate;
    [SerializeField] VisualTreeAsset songItemTemplateFlat;

    [SerializeField] VisualTreeAsset PlaylistItemTemplate;
    [SerializeField] VisualTreeAsset PlaylistSelectorTemplate;

    public static VisualElement root;

    ContextMenu contextMenu;
    PlaylistSelector playlistSelector;

    [Header("Data")]
    string[] songs;
    List<string> queue = new();
    FileNode playlistDirectory;
    FileNode currentPlaylistDirectory;

    List<string> searchTempSongs = new();
    List<string> searchTempSongsQueue = new();
    List<FileNode> searchTempSongsPlaylists = new();

    VisualElement popOutView;

    VisualElement playlistInfo;
    Label playlistTitle;
    Image playlistIcon;
    AccentButton playlistInfoExitButton;

    ListView songQueue;

    ListView playlistList;
    AccentButton playlistListBackButton;

    ListView songList;

    AccentButton shuffleAllButton;

    AccentButton clearQueueButton;

    TextField searchBar;
    TextField searchBarQueue;
    TextField searchBarPlaylists;

    // Playback bar

    VisualElement playbackAlbumArt;
    Label songTitle;
    Label songArtist;

    AccentButton exitButton;
    AccentButton restoreButton;
    AccentButton minimizeButton;

    AccentButton popOutButton;
    AccentButton settingsButton;

    AccentButton shuffleButton;
    AccentButton previousButton;
    AccentButton playButton;
    AccentButton nextButton;
    AccentButton loopButton;

    Slider volumeSlider;

    Slider playbackSlider;
    Label playbackTime;

    [Header("Visuals")]
    public Texture2D DefaultImage;

    public Sprite PopOutViewOutIcon;
    public Sprite PopOutViewInIcon;

    public Sprite ShuffleIcon;
    public Sprite DontShuffleIcon;

    public Sprite DontLoopIcon;
    public Sprite LoopIcon;
    public Sprite LoopSingleIcon;

    public Sprite FolderIcon;

    public Sprite MaximizeIcon;
    public Sprite RestoreIcon;

    void Awake()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(Initialize);
    }

    void OnDisable()
    {
        if (songQueue != null)
            songQueue.itemsSource = null;

        if (playlistList != null)
            playlistList.itemsSource = null;

        if (songList != null)
            songList.itemsSource = null;

        playbackSlider.UnregisterCallback<MouseCaptureEvent>(OnPlaybackDrag);
        playbackSlider.UnregisterCallback<MouseCaptureOutEvent>(OnPlaybackRelease);

        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(Initialize);
    }

    private int lastDisplayedSecond = -1;

    private void Update()
    {
        if (songInfoDisplayMode != OptionsMenu.SIDisplayMode.Get())
        {
            songInfoDisplayMode = OptionsMenu.SIDisplayMode.Get();
            RebuildSongList();
            RebuildSongQueue();
        }

        if (!MusicPlayer.paused && !playbackSliderDragged)
            playbackSlider.value = MusicPlayer.playbackTime.Get();

        int currentSecond = Mathf.FloorToInt(MusicPlayer.playbackTime.Get());

        if (currentSecond != lastDisplayedSecond && playbackTime != null)
        {
            lastDisplayedSecond = currentSecond;

            TimeSpan time = TimeSpan.FromSeconds(currentSecond);

            playbackTime.text = time.ToString(@"mm\:ss");
        }
    }

    int uiVersion = 0;
    void Initialize(PanelRenderer panelRenderer, VisualElement root_, int version)
    {
        // The version number only changes when the UI actually reloads, 
        // so this checks prevents duplicated elements.
        if (uiVersion == version)
            return;

        uiVersion = version;

        root = root_;

        ApplyAccent();

        contextMenu = new ContextMenu(root);

        playlistSelector = new PlaylistSelector(root, PlaylistSelectorTemplate, PlaylistItemTemplate, FolderIcon);

        popOutView = root.Q<VisualElement>("PopOutView");

        playlistInfo = root.Q<VisualElement>("PlaylistInfo");
        playlistIcon = root.Q<Image>("PlaylistIcon");
        playlistTitle = root.Q<Label>("PlaylistTitle");
        playlistInfoExitButton = root.Q<AccentButton>("PlaylistInfoExitButton");

        songQueue = root.Q<ListView>("SongQueue");

        playlistList = root.Q<ListView>("PlaylistList");
        playlistListBackButton = root.Q<AccentButton>("PlaylistListBack");

        songList = root.Q<ListView>("SongList");

        shuffleAllButton = root.Q<AccentButton>("ShuffleAll");

        clearQueueButton = root.Q<AccentButton>("ClearQueue");

        searchBarQueue = root.Q<TextField>("SearchBarQueue");
        searchBarPlaylists = root.Q<TextField>("SearchBarPlaylists");
        searchBar = root.Q<TextField>("SearchBar");

        playbackAlbumArt = root.Q<VisualElement>("AlbumArt");
        songTitle = root.Q<Label>("SongTitle");
        songArtist = root.Q<Label>("SongArtist");

        exitButton = root.Q<AccentButton>("ExitButton");
        restoreButton = root.Q<AccentButton>("RestoreButton");
        minimizeButton = root.Q<AccentButton>("MinimizeButton");

        popOutButton = root.Q<AccentButton>("PopOutButton");
        settingsButton = root.Q<AccentButton>("SettingsButton");

        shuffleButton = root.Q<AccentButton>("Shuffle");
        previousButton = root.Q<AccentButton>("Previous");
        playButton = root.Q<AccentButton>("Play");
        nextButton = root.Q<AccentButton>("Next");
        loopButton = root.Q<AccentButton>("Loop");

        volumeSlider = root.Q<Slider>("VolumeSlider");

        playbackTime = root.Q<Label>("PlaybackTime");
        playbackSlider = root.Q<Slider>("PlaybackSlider");

        //initialize song change event
        MusicPlayer.OnSongChange.AddListener(() =>
        {
            SongInfo currentSong = MusicPlayer.CurrentSong();

            Debug.Log(currentSong.Title);

            if (currentSong == null)
                return;

            playbackSlider.highValue = (float)currentSong.Duration;

            if (currentSong.MetaDataLoaded)
            {
                playbackAlbumArt.style.backgroundImage = new StyleBackground(currentSong.AlbumCover);

                songTitle.text = currentSong.Title;
                songArtist.text = currentSong.Artists;
            }
            else
            {
                currentSong.GetSongInfo(true);

                currentSong.OnMetaDataLoaded += () =>
                {
                    // Make sure this is still the active song
                    if (MusicPlayer.CurrentSong() != currentSong)
                        return;

                    playbackAlbumArt.style.backgroundImage = new StyleBackground(currentSong.AlbumCover);

                    songTitle.text = currentSong.Title;
                    songArtist.text = currentSong.Artists;
                };
            }

            RefreshSongQueue();
        });

        playlistInfoExitButton.clicked += HidePlaylistInfo;

        #region queue
        if (songQueue == null)
        {
            Debug.LogError("ListView 'SongQueue' not found.");
            return;
        }

        songQueue.fixedItemHeight = 100;

        queue = MusicPlayer.musicQueue;

        songQueue.itemsSource = queue;

        songQueue.makeItem = () =>
        {
            VisualElement item = null;

            if (songInfoDisplayMode == SongInfoDisplayMode.ArtDisplay)
                 item = songItemTemplate.Instantiate();

            if (songInfoDisplayMode == SongInfoDisplayMode.FlatDisplay)
                item = songItemTemplateFlat.Instantiate();

            item.RegisterCallback<PointerDownEvent>(OnQueueItemRightClick);

            return item;
        };

        songQueue.bindItem = BindQueueItem;
        songQueue.unbindItem = UnbindListItem;

        songQueue.selectionType = SelectionType.Single;

        songQueue.itemIndexChanged += (oldIndex, newIndex) =>
        {
            if (MusicPlayer.currentSongIndex == oldIndex)
            {
                MusicPlayer.currentSongIndex = newIndex;
            }
            else if (oldIndex < MusicPlayer.currentSongIndex && newIndex >= MusicPlayer.currentSongIndex)
            {
                // An item before the current song moved after it.
                // Current song shifts left.
                MusicPlayer.currentSongIndex--;
            }
            else if (oldIndex > MusicPlayer.currentSongIndex && newIndex <= MusicPlayer.currentSongIndex)
            {
                // An item after the current song moved before it.
                // Current song shifts right.
                MusicPlayer.currentSongIndex++;
            }

            RefreshSongQueue();
        };

        songQueue.Rebuild();
        #endregion

        #region playlistList
        if (playlistList == null)
        {
            Debug.LogError("ListView 'PlaylistList' not found.");
            return;
        }

        playlistList.fixedItemHeight = 100;

        playlistDirectory = MusicPlayer.PlaylistDirectoryNode;
        currentPlaylistDirectory = playlistDirectory;

        playlistList.itemsSource = playlistDirectory.Children;

        playlistList.makeItem = () =>
        {
            VisualElement item = PlaylistItemTemplate.Instantiate();

            item.RegisterCallback<PointerDownEvent>(OnPlaylistItemRightClick);

            return item;
        };

        playlistList.bindItem = BindPlaylistListItem;
        playlistList.unbindItem = UnbindPlaylistListItem;

        playlistList.selectionType = SelectionType.Single;

        playlistList.Rebuild();
        #endregion

        #region songList
        if (songList == null)
        {
            Debug.LogError("ListView 'SongList' not found.");
            return;
        }

        songList.fixedItemHeight = 100;

        songs = MusicPlayer.cachedSongs.Keys.ToArray();

        songList.itemsSource = songs;

        songList.makeItem = () =>
        {
            VisualElement item = null;

            if (songInfoDisplayMode == SongInfoDisplayMode.ArtDisplay)
                item = songItemTemplate.Instantiate();

            if (songInfoDisplayMode == SongInfoDisplayMode.FlatDisplay)
                item = songItemTemplateFlat.Instantiate();

            item.RegisterCallback<PointerDownEvent>(OnSongItemRightClick);

            return item;
        };

        songList.bindItem = BindSongListItem;
        songList.unbindItem = UnbindListItem;

        songList.selectionType = SelectionType.Single;

        songList.Rebuild();
        #endregion

        playlistListBackButton.clicked += () => ChangeDisplayedPlaylistDirectory(currentPlaylistDirectory.Parent);

        searchBar.RegisterCallback<ChangeEvent<string>>((x) =>
        {
            searchTempSongs.Clear();

            searchTempSongs = QuerySearch(songs, x.newValue, new QueryChecks(true, true, false));

            if (x.newValue == string.Empty)
            {
                if (playlistInfoDisplayed)
                    songList.itemsSource = selectedPlaylist.SongPaths;
                else
                    songList.itemsSource = songs;
            }
            else
                songList.itemsSource = searchTempSongs.ToArray();

            RefreshSongList();
        });

        shuffleAllButton.clicked += ShuffleAll;

        clearQueueButton.clicked += ClearQueue;

        searchBarQueue.RegisterCallback<ChangeEvent<string>>((x) =>
        {
            searchTempSongsQueue.Clear();

            searchTempSongsQueue = QuerySearch(queue.ToArray(), x.newValue, new QueryChecks(true, true, false));

            if (string.IsNullOrEmpty(x.newValue))
                songQueue.itemsSource = queue;
            else
                songQueue.itemsSource = searchTempSongsQueue;

            songQueue.Rebuild();
        });

        //maybe implement a way to differentiate between checking every folder and checking just the active one
        searchBarPlaylists.RegisterCallback<ChangeEvent<string>>((x) =>
        {
            searchTempSongsPlaylists.Clear();

            foreach (FileNode playlist in playlistDirectory.GetAllChildren())
            {
                if (!playlist.IsDirectory)
                    if (playlist.Name.Contains(x.newValue, StringComparison.OrdinalIgnoreCase))
                        searchTempSongsPlaylists.Add(playlist);
            }

            if (string.IsNullOrEmpty(x.newValue))
                playlistList.itemsSource = playlistDirectory.Children;
            else
                playlistList.itemsSource = searchTempSongsPlaylists;

            RefreshPlaylistList();
        });

        playbackAlbumArt.RegisterCallback<MouseUpEvent>(evt => AlbumArtFocusUI.ShowFocusMenu());

        exitButton.clicked += Application.Quit;
        restoreButton.clicked += ToggleMaximize;
        minimizeButton.clicked += Globals.Minimize;

        popOutButton.clicked += TogglePopOutView;
        settingsButton.clicked += OptionsMenu.ShowOptionsMenu;

        shuffleButton.clicked += () =>
        {
            MusicPlayer.ShuffleQueue();
            RefreshSongQueue();
        };
        previousButton.clicked += PlayPrevious;
        playButton.clicked += MusicPlayer.TogglePause;
        nextButton.clicked += PlayNext;
        loopButton.clicked += () =>
        {
            MusicPlayer.IncrementLoop();
            switch (MusicPlayer.Loop)
            {
                case MusicPlayer.LoopOptions.dontLoop:
                    loopButton.IconImage = new StyleBackground(DontLoopIcon);
                    break;
                case MusicPlayer.LoopOptions.loop:
                    loopButton.IconImage = new StyleBackground(LoopIcon);
                    break;
                case MusicPlayer.LoopOptions.loopSingle:
                    loopButton.IconImage = new StyleBackground(LoopSingleIcon);
                    break;
            }
        };

        volumeSlider.value = MusicPlayer.UserVolume;
        volumeSlider.RegisterValueChangedCallback(evt => MusicPlayer.UserVolume = evt.newValue);

        MusicPlayer.OnSongShuffle.AddListener(RefreshSongQueue);

        playbackSlider.RegisterCallback<MouseCaptureEvent>(OnPlaybackDrag);
        playbackSlider.RegisterCallback<MouseCaptureOutEvent>(OnPlaybackRelease);

        UIReady = true;
    }

    void BindQueueItem(VisualElement element, int index)
    {
        string songPath = ((List<string>)songQueue.itemsSource)[index];

        if (MusicPlayer.GetCachedSong(songPath, out SongInfo song))
        {
            if (!song.MetaDataLoaded)
            {
                Action evt = null;

                evt = () =>
                {
                    song.OnMetaDataLoaded -= evt;
                    songQueue.RefreshItem(index);
                };

                song.OnMetaDataLoaded += evt;
                song.GetSongInfo();
            }

            element.Q<Label>("title").text = song.Title;
            element.Q<Label>("artist").text = song.Artists;
            element.Q<Label>("duration").text = song.MetaDataLoaded ? song.Duration.ToString() : "--:--";

            ListItemData data = element.userData as ListItemData;

            if (data == null)
            {
                data = new ListItemData();
                element.userData = data;
            }

            data.SongPath = songPath;

            if (songInfoDisplayMode == SongInfoDisplayMode.ArtDisplay)
            {
                song.AcquireAlbumCover();
                data.AlbumCoverAcquired = true;

                VisualElement albumArt = element.Q<VisualElement>("albumArt");
                albumArt.style.backgroundImage = song.AlbumCover;
            }

            Button thumbnailPlayButton = element.Q<Button>("thumbnailPlayButton");

            thumbnailPlayButton.clicked -= thumbnailPlayButton.userData as Action;

            Action action = () => PlaySongFromQueue(index);

            thumbnailPlayButton.userData = action;
            thumbnailPlayButton.clicked += action;

            if (index == MusicPlayer.currentSongIndex)
                element.AddToClassList("CurrentSong");
            else
                element.RemoveFromClassList("CurrentSong");
        }
        else
        {
            Debug.Log("error while loading song " + index);
        }
    }

    void BindPlaylistListItem(VisualElement element, int index)
    {
        FileNode node = ((List<FileNode>)playlistList.itemsSource)[index];

        PlaylistUserData data = new PlaylistUserData();

        Clickable singleClick;
        Clickable doubleClick;

        if (node.IsDirectory)
        {
            element.AddToClassList("Directory");

            element.Q<Label>("title").text = node.Name;

            VisualElement albumArt = element.Q<VisualElement>("albumArt");

            albumArt.style.backgroundImage = new StyleBackground(FolderIcon);

            data.type = node;
            element.userData = data;

            Button thumbnailPlayButton = element.Q<Button>("thumbnailPlayButton");

            thumbnailPlayButton.clicked -= thumbnailPlayButton.userData as Action;

            Action actionSingle = () => {};
            Action actionDouble = () => ChangeDisplayedPlaylistDirectory(node);

            thumbnailPlayButton.userData = actionDouble;
            thumbnailPlayButton.clicked += actionDouble;

            singleClick = new Clickable(actionSingle);
            doubleClick = new Clickable(actionDouble);
        }
        else
        {
            element.RemoveFromClassList("Directory");

            Playlist playlist = PlaylistManager.GetPlaylist(node.Path);

            element.Q<Label>("title").text = playlist.Name;

            VisualElement albumArt = element.Q<VisualElement>("albumArt");

            Texture2D image = playlist.Cover();

            if (image == null)
                image = DefaultImage;

            albumArt.style.backgroundImage = image;
            
            data.type = playlist;

            element.userData = data;

            Button thumbnailPlayButton = element.Q<Button>("thumbnailPlayButton");

            thumbnailPlayButton.clicked -= thumbnailPlayButton.userData as Action;

            Action actionSingle = () => 
            {
                selectedPlaylist = playlist;

                playlistTitle.text = playlist.Name;
                playlistIcon.style.backgroundImage = albumArt.style.backgroundImage;

                songList.itemsSource = playlist.SongPaths;

                DisplayPlaylistInfo();

                RebuildSongList();
            };
            Action actionDouble = () => PlayPlaylist(playlist);

            thumbnailPlayButton.userData = actionDouble;
            thumbnailPlayButton.clicked += actionDouble;

            //fix double clicking later
            doubleClick = new Clickable(actionDouble);
            singleClick = new Clickable(actionSingle);
        }

        singleClick.activators.Clear();
        singleClick.activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, clickCount = 1});
        data.singleClick = singleClick;

        //detect double click
        doubleClick.activators.Clear();
        doubleClick.activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, clickCount = 2});
        data.doubleClick = doubleClick;

        element.AddManipulator(singleClick);
        element.AddManipulator(doubleClick);
    }

    void UnbindPlaylistListItem(VisualElement element, int index)
    {
        element.RemoveManipulator((element.userData as PlaylistUserData).singleClick);
        element.RemoveManipulator((element.userData as PlaylistUserData).doubleClick);
    }

    class PlaylistUserData
    {
        public object type;

        public Clickable singleClick;
        public Clickable doubleClick;
    }

    void BindSongListItem(VisualElement element, int index)
    {
        string songPath = (string)(songList.itemsSource)[index];

        if (!MusicPlayer.GetCachedSong(songPath, out SongInfo song))
            return;

        ListItemData data = element.userData as ListItemData;

        if (data == null)
        {
            data = new ListItemData();
            element.userData = data;
        }

        data.SongPath = songPath;

        if (!song.MetaDataLoaded)
        {
            song.GetSongInfo();
        }

        element.Q<Label>("title").text = song.Title;
        element.Q<Label>("artist").text = song.Artists;
        element.Q<Label>("duration").text = song.SearchMetaDataLoaded ? song.Duration.ToString() : "--:--";

        if (songInfoDisplayMode == SongInfoDisplayMode.ArtDisplay)
        {
            song.AcquireAlbumCover();
            data.AlbumCoverAcquired = true;

            VisualElement albumArt = element.Q<VisualElement>("albumArt");
            albumArt.style.backgroundImage = song.AlbumCover;
        }

        Button thumbnailPlayButton = element.Q<Button>("thumbnailPlayButton");

        thumbnailPlayButton.clicked -= thumbnailPlayButton.userData as Action;

        Action action = () => PlaySong(song);

        thumbnailPlayButton.userData = action;
        thumbnailPlayButton.clicked += action;
    }

    void UnbindListItem(VisualElement element, int index)
    {
        if (element.userData is not ListItemData data)
            return;

        VisualElement albumArt = element.Q<VisualElement>("albumArt");

        if (albumArt != null)
            albumArt.style.backgroundImage = StyleKeyword.None;

        if (data.AlbumCoverAcquired &&
            MusicPlayer.GetCachedSong(data.SongPath, out SongInfo song))
        {
            song.DisposeAlbumCover();
        }

        data.AlbumCoverAcquired = false;
        data.SongPath = null;
    }

    void OnSongItemRightClick(PointerDownEvent evt)
    {
        if (evt.button != 1)
            return;

        ListItemData data = (ListItemData)((VisualElement)evt.currentTarget).userData;

        if (!MusicPlayer.GetCachedSong(data.SongPath, out SongInfo song))
            return;

        contextMenu.AddItem("Play", () => PlaySong(song));

        contextMenu.AddItem("Queue Next", () =>
        {
            MusicPlayer.AddNext(song);
            RefreshSongQueue();
        });

        contextMenu.AddItem("Add To Playlist", async () =>
        {
            Playlist playlist = await playlistSelector.ShowAndWaitForSelect();

            if (playlist == null) return;

            if (playlist.Contains(song.SongPath))
            {
                //add confirmation window
            }

            playlist.AddSong(song);

        });

        if (playlistInfoDisplayed)
        {
            contextMenu.AddItem("Remove", () =>
            {
                selectedPlaylist.RemoveSong(song);
            });
        }

        contextMenu.Show(evt.position);

        evt.StopPropagation();
    }

    void OnQueueItemRightClick(PointerDownEvent evt)
    {
        if (evt.button != 1)
            return;

        ListItemData data = ((VisualElement)evt.currentTarget).userData as ListItemData;

        if (data == null || string.IsNullOrEmpty(data.SongPath))
            return;

        string song = data.SongPath;

        contextMenu.AddItem("Play", () => PlaySong(song));

        contextMenu.AddItem("Queue Next", () =>
        {
            MusicPlayer.AddNext(song);
            RefreshSongQueue();
        });

        contextMenu.AddItem("Add To Playlist", async () =>
        {
            Playlist playlist = await playlistSelector.ShowAndWaitForSelect();

            if (playlist == null) return;

            //find a way to change this to index?
            playlist.AddSong(song);
        });

        contextMenu.AddItem("Remove", () =>
        {
            MusicPlayer.musicQueue.Remove(song);
            RefreshSongQueue();
        });

        contextMenu.Show(evt.position);

        evt.StopPropagation();
    }

    void OnPlaylistItemRightClick(PointerDownEvent evt)
    {
        if (evt.button != 1)
            return;

        PlaylistUserData userData = ((VisualElement)evt.currentTarget).userData as PlaylistUserData;

        switch (userData.type)
        {
            case Playlist playlist:

                contextMenu.AddItem("Play", () => PlayPlaylist(playlist));

                contextMenu.AddItem("Shuffle And Play", () =>
                {
                    PlayPlaylist(playlist);
                    MusicPlayer.ShuffleQueue();
                });


                contextMenu.AddItem("Queue Next", () =>
                {
                    MusicPlayer.AddPlaylistNext(playlist);
                    RefreshSongQueue();
                });

                contextMenu.AddItem("Add To Playlist", async () =>
                {
                    Playlist playlist = await playlistSelector.ShowAndWaitForSelect();

                    if(playlist == null) return;

                    playlist.AddSongs(playlist.GetSongs());
                });

                contextMenu.AddItem("Add Cover", () => playlist.SelectCoverDialogue(RefreshPlaylistList));

                break;

            case FileNode fileNode:
                contextMenu.AddItem("Open", () => ChangeDisplayedPlaylistDirectory(fileNode));

                // add delete option later? make sure to add a confirmation message first
                break;
        }

        contextMenu.Show(evt.position);

        evt.StopPropagation();
    }

    void OnPlaybackDrag(MouseCaptureEvent e)
    {
        playbackSliderDragged = true;
    }

    void OnPlaybackRelease(MouseCaptureOutEvent e)
    {
        MusicPlayer.SetSongTime(playbackSlider.value);
        MusicPlayer.OnSongTimeSet.Invoke();
        playbackSliderDragged = false;
    }

    void PlaySong(SongInfo song)
    {
        Debug.Log($"Playing: {song.Title}");

        MusicPlayer.PlayNow(song);

        RefreshSongQueue();
    }

    void PlaySong(string songPath)
    {
        MusicPlayer.PlayNow(songPath);

        RefreshSongQueue();
    }

    void PlaySongFromQueue(int index)
    {
        MusicPlayer.PlayIndex(index);

        RefreshSongQueue();
    }

    void PlayPlaylist(Playlist playlist)
    {
        MusicPlayer.PlayPlaylist(playlist);

        RefreshPlaylistList();
    }

    void PlayNext()
    {
        MusicPlayer.PlayNext();
    }

    void PlayPrevious()
    {
        MusicPlayer.PlayPrevious();
    }

    void ShuffleAll()
    {
        MusicPlayer.PlayAll(true);
        queue = MusicPlayer.musicQueue;
        songQueue.itemsSource = queue;
        songQueue.Rebuild();
    }

    void ClearQueue()
    {
        //maybe add confirmation window here once we implement that
        MusicPlayer.ClearQueue();

        RefreshSongQueue();
    }

    void ChangeDisplayedPlaylistDirectory(FileNode directory)
    {
        if (directory == null)
            return;

        currentPlaylistDirectory = directory;
        playlistList.itemsSource = currentPlaylistDirectory.Children;
        playlistList.Rebuild();
    }

    void ResetDisplayedPlaylistDirectory()
    {
        currentPlaylistDirectory = playlistDirectory;
        playlistList.itemsSource = currentPlaylistDirectory.Children;
        playlistList.Rebuild();
    }

    bool popOutDisplayed = true;

    void TogglePopOutView()
    {
        if (popOutDisplayed)
        {
            popOutButton.IconImage = new StyleBackground(PopOutViewInIcon);
            popOutView.style.display = DisplayStyle.None;
            popOutDisplayed = false;
        }
        else
        {
            popOutButton.IconImage = new StyleBackground(PopOutViewOutIcon);
            popOutView.style.display = DisplayStyle.Flex;
            popOutDisplayed = true;
        }
    }

    bool playlistInfoDisplayed;

    void TogglePlaylistInfo()
    {
        if (playlistInfoDisplayed)
        {
            HidePlaylistInfo();
            playlistInfoDisplayed = false;
        }
        else
        {
            DisplayPlaylistInfo();
            playlistInfoDisplayed = true;
        }
    }

    void DisplayPlaylistInfo()
    {
        playlistInfo.style.display = DisplayStyle.Flex;
        playlistInfoDisplayed = true;
    }

    void HidePlaylistInfo()
    {
        playlistInfo.style.display = DisplayStyle.None;
        playlistInfoDisplayed = false;
        songList.itemsSource = songs;
        RefreshSongList();
    }

    void ToggleMaximize()
    {
        Globals.ToggleMaximize();
        if (Globals.IsMaximized())
            restoreButton.IconImage = new StyleBackground(MaximizeIcon);
        else
            restoreButton.IconImage = new StyleBackground(RestoreIcon);
    }

    [ButtonMethod]
    public void RefreshSongQueue()
    {
        songQueue.RefreshItems();
    }

    [ButtonMethod]
    public void RebuildSongQueue()
    {
        if (songQueue != null)
            songQueue.Rebuild();
    }

    [ButtonMethod]
    public void RefreshSongList()
    {
        songList.RefreshItems();
    }

    [ButtonMethod]
    public void RebuildSongList()
    {
        if (songList != null)
            songList.Rebuild();
    }

    [ButtonMethod]
    public void RefreshPlaylistList()
    {
        playlistList.RefreshItems();
    }

    public static SaveColor accent = new SaveColor("accentColour", defaultValue: SystemTheme.GetAccentColour());
    public static Color accentDark;
    public static Color accentLight;

    public static Action OnAccentChange;

    public static void ApplyAccent()
    {
        accentDark = Color.Lerp(accent, Color.black, 0.3f);
        accentLight = Color.Lerp(accent, Color.white, 0.3f);

        foreach (VisualElement element in root.Query(className: "accentImageTint").ToList())
        {
            if (!element.ClassListContains("ButtonHover"))
                element.style.unityBackgroundImageTintColor = accentLight;
        }

        foreach (VisualElement element in root.Query(className: "accentBackgroundColor").ToList())
        {
            element.style.backgroundColor = accent.Get();
        }

        foreach (VisualElement element in root.Query(className: "accentColor").ToList())
        {
            element.style.color = accent.Get();
        }

        foreach (VisualElement element in root.Query(className: "unity-base-slider__dragger").ToList())
        {
            element.style.backgroundColor = accentLight;
        }

        foreach (VisualElement element in root.Query(className: "unity-base-slider__tracker").ToList())
        {
            element.style.backgroundColor = accentDark;
        }

        foreach (AccentButton button in root.Query<AccentButton>().ToList())
        {
            button.color = accentLight;
        }

        OnAccentChange?.Invoke();
    }

    public List<string> QuerySearch(string[] source, string query, QueryChecks checks)
    {
        List<string> result = new();

        foreach (string songPath in source)
        {
            if (!MusicPlayer.GetCachedSong(songPath, out SongInfo song))
                continue;

            if (checks.Title)
                if (song.Title != null)
                    if (song.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(song.SongPath);
                        continue;
                    }

            if (checks.Artist)
                if (song.Artists != null)
                    if (song.Artists.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(song.SongPath);
                        continue;
                    }

            if (checks.Album)
                if (song.Album != null)
                    if (song.Album.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(song.SongPath);
                        continue;
                    }
        }

        return result;
    }

    /*
    public IEnumerable QuerySearch(IEnumerable<T> source, Func<T, string> func, string query)
    {
        List<T> result = new List<T>();

        string test = func.

        return source.Where(item => func(item));
    }
    */
}

public struct QueryChecks
{
    public bool Title;
    public bool Artist;
    public bool Album;

    public QueryChecks(bool title = true, bool artist = true, bool album = true)
    {
        Title = title;
        Artist = artist;
        Album = album;
    }
}