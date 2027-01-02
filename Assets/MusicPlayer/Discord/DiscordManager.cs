using UnityEngine;
using Discord.Sdk;
using System;
using System.Threading.Tasks;
using Tools;

public class DiscordManager : MonoBehaviour
{
    private static ulong clientId = 1580666034292265022; // find a safer way to safe this

    private static Client client;
    private static Activity activity;
    private static string codeVerifier;

    private static SaveString discordToken = new SaveString("Discord Token");
    public static SaveBool EnableRichPresence = new SaveBool("Discord Rich Presence", defaultValue: false);

    private static string artworkUrl;

    public static bool Connected;

    private static ArtworkUploader artworkUploader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Initialize()
    {
        if (Application.isEditor)
            return;

        client = new Client();

        // Modifying LoggingSeverity will show you more or less logging information
        client.AddLogCallback(OnLog, LoggingSeverity.Error);
        client.SetStatusChangedCallback(OnStatusChanged);

        Debug.Log("Ready to login");

        if (!string.IsNullOrEmpty(discordToken))
        {
            client.UpdateToken(AuthorizationTokenType.Bearer, discordToken, (args) => 
            { 
                client.Connect(); 
            });
        }

        artworkUploader = new ArtworkUploader("https://music-player-artwork.gamingcheetah95.workers.dev", "3899418");

        MusicPlayer.OnSongChange.AddListener(() => { _ = HandleRichPresence(); });
        MusicPlayer.OnPause.AddListener(SetPauseDetails);
        MusicPlayer.OnPlay.AddListener(SetSimpleDetails);
        MusicPlayer.OnSongTimeSet.AddListener(SetSimpleDetails);
    }

    private void OnDisable()
    {
        client?.ClearRichPresence();
        client?.Dispose();
    }

    public static void SetDefaultDetails()
    {
        activity.SetType(ActivityTypes.Listening);

        activity.SetDetails("testing music player");
        activity.SetState("nothing playing just yet");

        client.UpdateRichPresence(activity, (ClientResult result) =>
        {
            if (result.Successful())
            {
                Debug.Log("Rich presence updated!");
            }
            else
            {
                Debug.LogError("Failed to update rich presence");
            }
        });
    }

    public static void SetPauseDetails()
    {
        if (EnableRichPresence.Get() == false)
            return;

        ActivityAssets assets = new();

        assets.SetLargeImage(artworkUrl);
        assets.SetLargeText(MusicPlayer.CurrentSong().Album);

        assets.SetSmallImage("pause");
        assets.SetSmallText("Paused");

        activity.SetAssets(assets);

        ActivityTimestamps timestamps = new ActivityTimestamps();

        activity.SetTimestamps(timestamps);

        client.UpdateRichPresence(activity, (ClientResult result) =>
        {
            if (!result.Successful())
                Debug.LogError("Failed to update rich presence \n" + result.Error());
        });
    }

    public static void SetSimpleDetails()
    {
        if (EnableRichPresence.Get() == false)
            return;

        SongInfo song = MusicPlayer.CurrentSong();

        if (activity == null)
            return;

        if (song == null)
        {
            SetPauseDetails();
        }
        else
        {
            ActivityTimestamps timestamps = new ActivityTimestamps();
            timestamps.SetStart(ulong.Parse(DateTime.UtcNow.ToUnixTimeMilliSeconds()) - (ulong)MusicPlayer.playbackTime * 1000);
            timestamps.SetEnd(ulong.Parse(DateTime.UtcNow.ToUnixTimeMilliSeconds()) + (ulong)(song.Duration - MusicPlayer.playbackTime) * 1000);

            ActivityAssets assets = new();

            assets.SetLargeImage(artworkUrl);
            assets.SetLargeText(MusicPlayer.CurrentSong().Album);

            if (MusicPlayer.paused)
            {
                assets.SetSmallImage("pause");
                assets.SetSmallText("Paused");
            }

            activity.SetType(ActivityTypes.Listening);
            activity.SetName(song.Title);
            activity.SetDetails(song.Title);
            activity.SetState(song.Artists);
            activity.SetAssets(assets);
            activity.SetTimestamps(timestamps);

            client.UpdateRichPresence(activity, (ClientResult result) =>
            {
                if (result.Successful())
                    Debug.Log("Rich presence updated!");
                else
                    Debug.LogError("Failed to update rich presence");
            });
        }
    }

    private static int presenceRequestId;

    public static async Awaitable HandleRichPresence()
    {
        int requestId = ++presenceRequestId;

        if (EnableRichPresence.Get() == false)
        {
            client.ClearRichPresence();
            return;
        }

        SongInfo song = MusicPlayer.CurrentSong();

        if (song == null)
            return;

        artworkUrl = await artworkUploader.UploadArtwork(
            song.GetAlbumArtworkBytes(),
            song.CoverMimeType
        );

        // Discard outdated requests
        if (requestId != presenceRequestId)
            return;

        if (MusicPlayer.CurrentSong() != song)
            return;

        activity = new Activity();

        activity.SetType(ActivityTypes.Listening);
        activity.SetName(song.Title);
        activity.SetDetails(song.Title);
        activity.SetState(song.Artists);

        Debug.Log(ulong.Parse(DateTime.UtcNow.ToUnixTime()));

        ActivityTimestamps timestamps = new ActivityTimestamps();
        timestamps.SetStart(ulong.Parse(DateTime.UtcNow.ToUnixTimeMilliSeconds()) - (ulong)MusicPlayer.playbackTime * 1000);
        timestamps.SetEnd(ulong.Parse(DateTime.UtcNow.ToUnixTimeMilliSeconds()) + (ulong)(song.Duration - MusicPlayer.playbackTime) * 1000);
        activity.SetTimestamps(timestamps);

        ActivityAssets assets = new();

        assets = new ActivityAssets();

        if (!string.IsNullOrEmpty(artworkUrl))
        {
            assets.SetLargeImage(artworkUrl);
            assets.SetLargeText(song.Album);

            activity.SetAssets(assets);
        }

        if (MusicPlayer.paused)
        {
            assets.SetSmallImage("pause");
            assets.SetSmallText("Paused");
        }

        client.UpdateRichPresence(activity, (ClientResult result) =>
            {
                if (result.Successful())
                    Debug.Log($"Discord: Presence updated for {song.Title} | {artworkUrl}");
                else
                    Debug.LogError($"Discord: Presence update failed: {result.Error()}");

                Connected = true;
            });
    }

    private static void OnLog(string message, LoggingSeverity severity)
    {
        Debug.Log($"Log: {severity} - {message}");
    }

    private static void OnStatusChanged(Client.Status status, Client.Error error, int errorCode)
    {
        Debug.Log($"Status changed: {status}");
        Debug.Log(status.ToString());
        if (error != Client.Error.None)
        {
            Debug.LogError($"Error: {error}, code: {errorCode}");
        }

        if (status == Client.Status.Ready)
        {
            ClientReady();
        }
    }

    static bool initialPresenceSet;

    private static void ClientReady()
    {
        activity = new Activity();

        if(EnableRichPresence.Get() == true)
        {
            if (initialPresenceSet == false)
            {
                SetDefaultDetails();
                initialPresenceSet = true;
            }
            else
            {
                //i THINK this fixes the issue where discord removes the activity occasionally
                _ = HandleRichPresence();
            }
        }
    }

    public static void StartOAuthFlow()
    {
        var authorizationVerifier = client.CreateAuthorizationCodeVerifier();
        codeVerifier = authorizationVerifier.Verifier();

        var args = new AuthorizationArgs();
        args.SetClientId(clientId);
        args.SetScopes(Client.GetDefaultPresenceScopes());
        args.SetCodeChallenge(authorizationVerifier.Challenge());
        client.Authorize(args, OnAuthorizeResult);
    }

    private static void OnAuthorizeResult(ClientResult result, string code, string redirectUri)
    {
        Debug.Log($"Authorization result: [{result.Error()}] [{code}] [{redirectUri}]");
        if (!result.Successful())
        {
            return;
        }
        GetTokenFromCode(code, redirectUri);
    }

    private static void GetTokenFromCode(string code, string redirectUri)
    {
        client.GetToken(clientId,
                        code,
                        codeVerifier,
                        redirectUri,
                        (result, token, refreshToken, tokenType, expiresIn, scope) => {
                            if (token != "")
                            {
                                discordToken.Set(token);
                                OnReceivedToken(token);
                            }
                            else
                            {
                                OnRetrieveTokenFailed();
                            }
                        });
    }

    private static void OnReceivedToken(string token)
    {
        Debug.Log("Token received: " + token);
        client.UpdateToken(AuthorizationTokenType.Bearer, token, (ClientResult result) => { client.Connect(); });
    }

    private static void OnRetrieveTokenFailed() { Debug.Log("Failed to retrieve token"); }
}