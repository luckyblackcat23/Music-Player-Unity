using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;

public class ArtworkUploader
{
    private readonly string workerUrl;
    private readonly string uploadSecret;
    private readonly string cachePath;

    private Dictionary<string, string> uploadedArtwork = new Dictionary<string, string>();

    [Serializable]
    private class CacheData
    {
        public List<CacheEntry> entries = new List<CacheEntry>();
    }

    [Serializable]
    private class CacheEntry
    {
        public string hash;
        public string url;
    }

    [Serializable]
    private class UploadResponse
    {
        public bool success;
        public string key;
        public string url;
    }

    public ArtworkUploader(string workerUrl, string uploadSecret)
    {
        this.workerUrl = workerUrl;
        this.uploadSecret = uploadSecret;

        cachePath = Path.Combine(Application.persistentDataPath, "ArtworkCache.json");

        LoadCache();
    }

    private void LoadCache()
    {
        if (!File.Exists(cachePath))
            return;

        try
        {
            CacheData data = JsonUtility.FromJson<CacheData>(File.ReadAllText(cachePath));

            if (data == null || data.entries == null)
                return;

            foreach (CacheEntry entry in data.entries)
                uploadedArtwork[entry.hash] = entry.url;
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to load artwork cache: {e.Message}");
        }
    }

    private void SaveCache()
    {
        CacheData data = new CacheData();

        foreach (var entry in uploadedArtwork)
        {
            data.entries.Add(new CacheEntry
            {
                hash = entry.Key,
                url = entry.Value
            });
        }

        File.WriteAllText(cachePath, JsonUtility.ToJson(data, true));
    }

    private string CalculateHash(byte[] data)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(data);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    public async Awaitable<string> UploadArtwork(byte[] imageData, string mimeType)
    {
        if (imageData == null || imageData.Length == 0 || imageData.Length > 10 * 1024 * 1024)
            return null;

        string contentType = mimeType?.ToLowerInvariant();

        if (contentType != "image/jpeg" && contentType != "image/png" && contentType != "image/webp")
        {
            Debug.LogWarning($"Unsupported artwork format: {contentType}");
            return null;
        }

        string hash = CalculateHash(imageData);

        // Reuse previously uploaded artwork
        if (uploadedArtwork.TryGetValue(hash, out string cachedUrl))
            return cachedUrl;

        using (UnityWebRequest request = new UnityWebRequest(workerUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(imageData);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Authorization", $"Bearer {uploadSecret}");
            request.SetRequestHeader("Content-Type", contentType);

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Artwork upload failed: {request.error}\n{request.downloadHandler.text}");
                return null;
            }

            UploadResponse response = JsonUtility.FromJson<UploadResponse>(request.downloadHandler.text);

            if (response == null || !response.success || string.IsNullOrEmpty(response.url))
            {
                Debug.LogError("Artwork upload returned an invalid response.");
                return null;
            }

            uploadedArtwork[hash] = response.url;
            SaveCache();

            return response.url;
        }
    }

}