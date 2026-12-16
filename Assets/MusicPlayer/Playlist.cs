using SFB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class Playlist
{
    /// <summary>
    /// Name of the playlist.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Cover of the playlist.
    /// </summary>
    public string CoverPath { get; private set; }

    /// <summary>
    /// Method returns the Texture found at <see cref="CoverPath"/>
    /// </summary>
    public Texture2D Cover()
    {
        if (CoverPath == null)
        {
            if (Globals.debug)
                Debug.LogWarning("CoverPath Null");

            return null;
        }

        if (!File.Exists(CoverPath))
        {
            if (Globals.debug)
                Debug.LogWarning($"Image not found: {CoverPath}");

            return null;
        }

        byte[] imageBytes = File.ReadAllBytes(CoverPath);

        Texture2D texture = new Texture2D(2, 2);
        texture.LoadImage(imageBytes);

        return texture;
    }

    /// <summary>
    /// Full path to the playlist file.
    /// </summary>
    public string Path { get; private set; }

    /// <summary>
    /// Songs contained in this playlist, in playlist order.
    /// </summary>
    public List<string> SongPaths { get; } = new();
    public List<SongInfo> SongInfos;

    /// <summary>
    /// M3U directives/comments that were present in the file.
    /// These are preserved when saving.
    /// </summary>
    public readonly List<string> directives = new();

    /// <summary>
    /// Creates a playlist from an existing file.
    /// </summary>
    public Playlist(string path)
    {
        Path = path;
        Name = System.IO.Path.GetFileNameWithoutExtension(path);

        Load();

        bool hasCoverDirective = false;
        string directive = null;

        foreach (string _directive in directives)
        {
            if (_directive.StartsWith("#COVER "))
            {
                hasCoverDirective = true;
                directive = _directive;
            }
        }

        if (!hasCoverDirective)
            AddDirective("COVER ");
        else
            CoverPath = directive.Remove(0, 7);
    }

    /// <summary>
    /// Creates a new playlist.
    /// </summary>
    public Playlist(string name, string directory, bool save = true)
    {
        Name = name;
        Path = System.IO.Path.Combine(directory, name + ".m3u");

        AddDirective("COVER ", false);

        if (save)
            Save();
    }

    /// <summary>
    /// Creates a playlist and adds the supplied songs.
    /// </summary>
    public static Playlist CreatePlaylist(string name, List<SongInfo> songs, string directory)
    {
        Playlist playlist = new Playlist(name, directory, false);

        playlist.AddSongs(songs, false);
        playlist.Save();

        return playlist;
    }

    /// <summary>
    /// Loads a playlist from a path.
    /// </summary>
    public static Playlist GetFromPath(string path)
    {
        return PlaylistManager.GetPlaylist(path);
    }

    /// <summary>
    /// Loads the playlist from disk.
    /// </summary>
    public void Load()
    {
        SongPaths.Clear();
        directives.Clear();

        if (!File.Exists(Path))
            return;

        foreach (string line in File.ReadLines(Path))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("#"))
            {
                directives.Add(line);
                continue;
            }

            SongPaths.Add(line);
        }
    }

    /// <summary>
    /// Saves the playlist to disk.
    /// </summary>
    public void Save()
    {
        string directory = System.IO.Path.GetDirectoryName(Path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        using StreamWriter writer = new StreamWriter(Path, false);

        foreach (string directive in directives)
            writer.WriteLine(directive);

        foreach (string song in SongPaths)
            writer.WriteLine(song);
    }

    /// <summary>
    /// Adds a song to the playlist.
    /// </summary>
    public void AddSong(SongInfo song, bool save = true)
    {
        if (song == null)
            return;

        AddSong(song.SongPath, save);
    }

    /// <summary>
    /// Adds a song path to the playlist.
    /// </summary>
    public void AddSong(string songPath, bool save = true)
    {
        if (string.IsNullOrEmpty(songPath))
            return;

        if (SongPaths.Contains(songPath))
            //maybe add a confirmation window instead here?
            return;

        SongPaths.Add(songPath);

        if (save)
            Save();
    }

    /// <summary>
    /// Adds multiple songs to the playlist.
    /// </summary>
    public void AddSongs(IEnumerable<SongInfo> songs, bool save = true)
    {
        if (songs == null)
            return;

        foreach (SongInfo song in songs)
            AddSong(song, false);

        if (save)
            Save();
    }

    /// <summary>
    /// Adds multiple songs to the playlist.
    /// </summary>
    public void AddSongs(IEnumerable<string> songs, bool save = true)
    {
        if (songs == null)
            return;

        foreach (string song in songs)
            AddSong(song, false);

        if (save)
            Save();
    }

    /// <summary>
    /// Removes a song from the playlist.
    /// </summary>
    public void RemoveSong(SongInfo song, bool save = true)
    {
        if (song == null)
            return;

        RemoveSong(song.SongPath, save);
    }

    /// <summary>
    /// Removes a song path from the playlist.
    /// </summary>
    public void RemoveSong(string songPath, bool save = true)
    {
        if (!SongPaths.Remove(songPath))
            return;

        if (save)
            Save();
    }

    /// <summary>
    /// DO NOT CALL THIS LIGHTLY
    /// Almost entirely just here to make using a playlist as a backend save queue easier
    /// </summary>
    /// <param name="save"></param>
    public void RemoveAllSongs(bool save = true)
    {
        SongPaths.Clear();

        if (save)
            Save();
    }

    /// <summary>
    /// Removes a song at a specific index.
    /// </summary>
    public void RemoveSongAt(int index, bool save = true)
    {
        if (index < 0 || index >= SongPaths.Count)
            return;

        SongPaths.RemoveAt(index);

        if (save)
            Save();
    }

    /// <summary>
    /// Moves a song from one position to another.
    /// </summary>
    public void MoveSong(int from, int to, bool save = true)
    {
        if (from < 0 || from >= SongPaths.Count)
            return;

        if (to < 0 || to >= SongPaths.Count)
            return;

        if (from == to)
            return;

        string song = SongPaths[from];

        SongPaths.RemoveAt(from);
        SongPaths.Insert(to, song);

        if (save)
            Save();
    }

    /// <summary>
    /// Gets the SongInfo objects for all songs that are currently cached.
    /// </summary>
    public List<SongInfo> GetSongs()
    {
        List<SongInfo> songs = new();

        foreach (string path in SongPaths)
        {
            if (MusicPlayer.GetCachedSong(path, out SongInfo song))
                songs.Add(song);
        }

        return songs;
    }

    /// <summary>
    /// Gets the SongInfo objects for all songs in the playlist.
    /// </summary>
    public List<SongInfo> GetSongs(bool loadMissing)
    {
        if (SongInfos == null)
            return SongInfos;

        List<SongInfo> songs = new List<SongInfo>(SongPaths.Count);

        foreach (string path in SongPaths)
        {
            if (MusicPlayer.GetCachedSong(path, out SongInfo song))
            {
                songs.Add(song);
            }
            else if (loadMissing && File.Exists(path))
            {
                SongInfo newSong = new SongInfo(path);
                songs.Add(newSong);
            }
        }

        SongInfos = songs;
        return songs;
    }

    public bool TryGetFirstSong(out SongInfo song)
    {
        foreach (string path in SongPaths)
        {
            if (MusicPlayer.GetCachedSong(path, out song))
                return true;
        }

        song = null;
        return false;
    }

    /// <summary>
    /// Checks whether the playlist contains a song.
    /// </summary>
    public bool Contains(SongInfo song)
    {
        return song != null && SongPaths.Contains(song.SongPath);
    }

    /// <summary>
    /// Checks whether the playlist contains a song path.
    /// </summary>
    public bool Contains(string songPath)
    {
        return SongPaths.Contains(songPath);
    }

    /// <summary>
    /// Adds an M3U directive/comment.
    /// </summary>
    public void AddDirective(string directive, bool save = true)
    {
        if (string.IsNullOrEmpty(directive))
            return;

        if (!directive.StartsWith("#"))
            directive = "#" + directive;

        directives.Add(directive);

        if (save)
            Save();
    }

    /// <summary>
    /// Removes an M3U directive/comment.
    /// </summary>
    public void RemoveDirective(string directive, bool save = true)
    {
        if (!directives.Remove(directive))
            return;

        if (save)
            Save();
    }

    public void SelectCoverDialogue(Action onComplete = null)
    {
        // Open file with filter
        var extensions = new[]
        {
            new ExtensionFilter("Image Files", "png", "jpg", "jpeg" ),
            //new ExtensionFilter("Sound Files", "mp3", "wav" ),
            //new ExtensionFilter("All Files", "*" ),
        };

        Task.Run(() =>
        {
            // Open file async
            string[] path = StandaloneFileBrowser.OpenFilePanel("Open File", "", extensions, false);

            if (path.Length > 0)
                CoverPath = path[0];

            string coverDir = directives.Find(dir => dir == "#COVER ");
            coverDir += CoverPath;

            Save();

            if (onComplete != null)
                onComplete();
        });
    }

}

public static class PlaylistManager
{
    private static readonly List<Playlist> playlists = new();

    /// <summary>
    /// Gets a playlist from the cache, or loads it from disk.
    /// </summary>
    public static Playlist GetPlaylist(string path)
    {
        Playlist playlist = playlists.FirstOrDefault(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase));

        if (playlist != null)
            return playlist;

        playlist = new Playlist(path);
        playlists.Add(playlist);

        return playlist;
    }

    /// <summary>
    /// Creates a new playlist and adds it to the cache.
    /// </summary>
    public static Playlist CreatePlaylist(string name, string directory)
    {
        Playlist playlist = new Playlist(name, directory);

        playlists.Add(playlist);

        return playlist;
    }

    /// <summary>
    /// Creates a new playlist with songs and adds it to the cache.
    /// </summary>
    public static Playlist CreatePlaylist(string name, List<SongInfo> songs, string directory)
    {
        Playlist playlist = Playlist.CreatePlaylist(name, songs, directory);

        playlists.Add(playlist);

        return playlist;
    }

    /// <summary>
    /// Returns all currently loaded playlists.
    /// </summary>
    public static IReadOnlyList<Playlist> Playlists => playlists;

    /// <summary>
    /// Removes a playlist from the manager.
    /// Does not delete the file from disk.
    /// </summary>
    public static bool RemovePlaylist(Playlist playlist)
    {
        if (playlist == null)
            return false;

        return playlists.Remove(playlist);
    }

    /// <summary>
    /// Saves every loaded playlist.
    /// </summary>
    public static void SaveAll()
    {
        foreach (Playlist playlist in playlists)
            playlist.Save();
    }

    /// <summary>
    /// Reloads every loaded playlist from disk.
    /// </summary>
    public static void LoadAll()
    {
        foreach (Playlist playlist in playlists)
            playlist.Load();
    }

    /// <summary>
    /// Clears the playlist cache.
    /// Does not delete any playlist files.
    /// </summary>
    public static void Clear()
    {
        playlists.Clear();
    }
}