using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Game.Leaderboard;

public class LeaderboardProxyClient : MonoBehaviour
{
    [Header("Proxy Settings")]
    public string proxyBaseUrl = "https://fazelshrek.fazelalizadeh800.workers.dev";
    public string apiKey = ""; // ← این خط را اضافه کن

    public IEnumerator SubmitScore(string playerName, string playerCountry, float time, Action<bool, string> callback)
    {
        string url = proxyBaseUrl.TrimEnd('/') + "/submit";
        var data = new ScoreData { playerName = playerName, playerCountry = playerCountry, time = time };
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(apiKey))
                request.SetRequestHeader("x-api-key", apiKey); // ← این خط برای ارسال API Key

            yield return request.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
            if (request.result == UnityWebRequest.Result.Success)
#else
            if (!request.isNetworkError && !request.isHttpError)
#endif
            {
                callback(true, request.downloadHandler.text);
            }
            else
            {
                callback(false, request.error);
            }
        }
    }

    public IEnumerator GetTopScores(int maxEntries, Action<bool, LeaderboardEntryData[]> callback)
    {
        string url = proxyBaseUrl.TrimEnd('/') + "/top?limit=" + maxEntries;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            if (!string.IsNullOrEmpty(apiKey))
                request.SetRequestHeader("x-api-key", apiKey); // ← این خط برای ارسال API Key

            yield return request.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
            if (request.result == UnityWebRequest.Result.Success)
#else
            if (!request.isNetworkError && !request.isHttpError)
#endif
            {
                string json = request.downloadHandler.text;
                try
                {
                    LeaderboardEntryData[] entries = JsonHelper.FromJson<LeaderboardEntryData>(json);
                    callback(true, entries);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("LeaderboardProxyClient: Failed to parse leaderboard JSON: " + ex.Message);
                    callback(false, null);
                }
            }
            else
            {
                callback(false, null);
            }
        }
    }

    [Serializable]
    public class ScoreData
    {
        public string playerName;
        public string playerCountry;
        public float time;
    }

    public static class JsonHelper
    {
        public static T[] FromJson<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new T[0];

            string trimmed = json.Trim();

            // JSON array: [ {...}, {...} ]
            if (trimmed.StartsWith("["))
            {
                string wrapped = "{\"items\":" + trimmed + "}";
                try
                {
                    Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(wrapped);
                    return wrapper != null && wrapper.items != null ? wrapper.items : new T[0];
                }
                catch
                {
                    return new T[0];
                }
            }

            // Object with items wrapper: { "items": [...] }
            if (trimmed.StartsWith("{"))
            {
                try
                {
                    Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(trimmed);
                    if (wrapper != null && wrapper.items != null)
                        return wrapper.items;
                }
                catch
                {
                    // try single object parse below
                }

                try
                {
                    T single = JsonUtility.FromJson<T>(trimmed);
                    if (single != null)
                        return new T[] { single };
                }
                catch
                {
                    // fall through
                }
            }

            // Fallback: try parse as single object
            try
            {
                T single = JsonUtility.FromJson<T>(trimmed);
                if (single != null)
                    return new T[] { single };
            }
            catch
            {
                // ignore
            }

            return new T[0];
        }

        [Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }
}