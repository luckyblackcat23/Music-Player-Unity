using System;
using System.IO;
using System.Linq;
using UnityEngine;

//future improvement: Seperate loading romanized stuff and album covers
[Serializable]
public class SongInfo
{
    public static bool DebugMessages = false;

    public bool MetaDataLoaded;
    public bool SearchMetaDataLoaded;
    public bool ComplexMetaDataLoaded;

    public bool LUFSCalculated;
    public float LUFS;

    public string SongPath;

    private Texture2D _albumCover;
    public Texture2D AlbumCover
    {
        get
        {
            if (_albumCover != null)
                return _albumCover;
            else
                return null; // return default album cover
        }
        set
        {
            _albumCover = value;
        }
    }

    public string CoverMimeType;

    public string Title;
    public string RomanisedTitle;

    public string Artists;
    public string RomanisedArtist;

    public string Album;
    public string RomanisedAlbum;

    public uint Year;

    public string Genre;

    public double Duration;

    public string CreationTime;

    //song path is the only thing that actually matters
    public SongInfo(string songPath, Texture2D albumCover = null, string title = "Unknown", string romanisedTitle = "Unknown", string artist = "Unknown", string romanisedArtist = "Unknown", string album = "Unknown", string romanisedAlbum = "Unknown", uint year = 0, string genre = "Unknown genre", double duration = 0)
    {
        SongPath = songPath;

        AlbumCover = albumCover;

        Title = title;
        RomanisedTitle = romanisedTitle;

        //fix this to account for multiple artists later
        Artists = artist;
        RomanisedArtist = artist;

        Album = album;
        RomanisedAlbum = album;

        Year = year;

        Genre = genre;

        Duration = duration;

        OnMetaDataLoaded += onMetaDataLoaded;
    }

    public event Action OnMetaDataLoaded;

    public void onMetaDataLoaded()
    {
        if (DebugMessages)
            Debug.Log("meta data loaded for " + Title);
    }

    /// <summary>
    /// gets the lightweight fileinfo, such as title, artist, album, etc. quicker to retrieve and can be loaded without causing any performance issues
    /// </summary>
    /// <param name="overwrite">overwrite existing values, if there are any</param>
    public void GetSimpleMetaData(bool overwrite = false)
    {
        if (!SearchMetaDataLoaded || overwrite)
        {
            try
            {
                using var tfile = TagLib.File.Create(SongPath);

                Title = tfile.Tag.Title;
                Artists = string.Join(", ", tfile.Tag.Performers);
                Album = tfile.Tag.Album;
                Year = tfile.Tag.Year;
                Genre = tfile.Tag.JoinedGenres;
                Duration = tfile.Properties.Duration.TotalSeconds;

                SearchMetaDataLoaded = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error processing {SongPath}: {ex.Message}");
            }
        }
        else
            Debug.LogWarning("Search Metadata has already been loaded");
    }

    /// <summary>
    /// gets meta data that requires more complex queries. pretty much anything i cant just get with taglib
    /// </summary>
    /// <param name="overwrite"></param>
    public void GetComplexMetaData(bool overwrite = false)
    {
        if (!ComplexMetaDataLoaded || overwrite)
        {
            try
            {
                CreationTime = File.GetCreationTime(SongPath).ToString();

                ComplexMetaDataLoaded = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error processing {SongPath}: {ex.Message}");
            }
        }
        else
            Debug.LogWarning("Complex Metadata has already been loaded");
    }

    /// <summary>
    /// load all metadata of the audio file
    /// </summary>
    /// <param name="overwrite">overwrite existing values, if there are any</param>
    public void GetSongInfo(bool overwrite = false)
    {
        if (!MetaDataLoaded || overwrite)
        {
            //using var converter = new KawazuConverter();

            try
            {
                using var tfile = TagLib.File.Create(SongPath);

                if (!SearchMetaDataLoaded || overwrite)
                {
                    Title = tfile.Tag.Title;
                    Artists = string.Join(", ", tfile.Tag.Performers);
                    Album = tfile.Tag.Album;
                    Year = tfile.Tag.Year;
                    Genre = tfile.Tag.JoinedGenres;
                    Duration = tfile.Properties.Duration.TotalSeconds;
                }

                if(!ComplexMetaDataLoaded || overwrite)
                {
                    CreationTime = File.GetCreationTime(SongPath).ToString();
                }

                /* maybe re add later. too much of a headache to fix now

                // Romanisation only if needed
                if (!string.IsNullOrWhiteSpace(Title))
                    RomanisedTitle = await converter.Convert(Title, To.Romaji);
                if (!string.IsNullOrWhiteSpace(Artist))
                    RomanisedArtist = await converter.Convert(Artist, To.Romaji);
                if (!string.IsNullOrWhiteSpace(Album))
                    RomanisedAlbum = await converter.Convert(Album, To.Romaji);

                */

                if (tfile.Tag.Pictures.Length > 0)
                {
                    try
                    {
                        //sort through and remove any non picture meta data
                        var pictures = tfile.Tag.Pictures.Where(pic => pic.Type != TagLib.PictureType.NotAPicture && pic.MimeType.StartsWith("image/"));

                        TagLib.IPicture picture = pictures.FirstOrDefault(p => p.Type == TagLib.PictureType.FrontCover) ?? pictures.FirstOrDefault();

                        CoverMimeType = picture.MimeType;

                        // Create an empty texture (size doesn't matter; LoadImage replaces it)
                        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);

                        // Load image data
                        tex.LoadImage(picture.Data.Data, true); // Automatically resizes the texture

                        if(AlbumCover != null)
                            UnityEngine.Object.Destroy(AlbumCover);

                        AlbumCover = tex;
                    }
                    //not sure if this will ever be needed. just re-using old code. 
                    catch (Exception ex)
                    {
                        Debug.LogError("Error while loading album image for " + Title + ": " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error processing {SongPath}: {ex.Message}");
            }

            OnMetaDataLoaded?.Invoke();
            MetaDataLoaded = true;

            SearchMetaDataLoaded = true;
        }
    }

    private int AlbumCoverReferences;

    public void AcquireAlbumCover()
    {
        AlbumCoverReferences++;
    }

    public void DisposeAlbumCover()
    {
        AlbumCoverReferences--;

        if (AlbumCoverReferences > 0)
            return;

        if (AlbumCover != null)
        {
            UnityEngine.Object.Destroy(AlbumCover);
            AlbumCover = null;

            MetaDataLoaded = false;
        }
    }

    public byte[] GetAlbumArtworkBytes()
    {
        using (var tfile = TagLib.File.Create(SongPath))
        {
            if (tfile.Tag.Pictures.Length > 0)
            {
                //sort through and remove any non picture meta data
                var pictures = tfile.Tag.Pictures.Where(pic => pic.Type != TagLib.PictureType.NotAPicture && pic.MimeType.StartsWith("image/"));

                TagLib.IPicture picture = pictures.FirstOrDefault(p => p.Type == TagLib.PictureType.FrontCover) ?? pictures.FirstOrDefault();

                return picture.Data.Data;
            }
        }

        return null;
    }
}