using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;
using System.Text;
using UnityEngine.Networking;

[System.Serializable]
public class LeaderboardEntryData
{
    public string playerName;
    public string playerCountry;
    public float time;
}

[System.Serializable]
public class FirebaseLeaderboardWrapper
{
    public List<LeaderboardEntryData> entries = new List<LeaderboardEntryData>();
}

public class LeaderboardManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private VisualTreeAsset leaderboardEntryTemplate;
    private VisualElement leaderboardContainer;

    [Header("Settings")]
    [SerializeField] private int maxEntries = 10;

    private string firebaseDatabaseUrl = "https://fazelshrek-default-rtdb.firebaseio.com";

    private List<LeaderboardEntryData> entryDataList = new List<LeaderboardEntryData>();

    private void Start()
    {
        if (uiDocument == null) return;
        var root = uiDocument.rootVisualElement;
        leaderboardContainer = root.Q<VisualElement>("LeaderboardContainer");
        StartCoroutine(LoadLeaderboardData());
    }

    public void AddScore(string playerName, string playerCountry, float time)
    {
        if (string.IsNullOrEmpty(playerName) || string.IsNullOrEmpty(playerCountry)) return;
        var data = new LeaderboardEntryData
        {
            playerName = playerName,
            playerCountry = playerCountry,
            time = time
        };
        StartCoroutine(PostScoreToFirebase(data));
    }

    private IEnumerator PostScoreToFirebase(LeaderboardEntryData data)
    {
        string jsonData = JsonUtility.ToJson(data);
        string url = $"{firebaseDatabaseUrl}/leaderboard.json";
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            StartCoroutine(LoadLeaderboardData());
        }
        else
        {
            Debug.LogWarning("PostScoreToFirebase failed: " + request.error);
        }
    }

    public IEnumerator LoadLeaderboardData()
    {
        string url = $"{firebaseDatabaseUrl}/leaderboard.json";
        UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        string json = request.downloadHandler.text;
        Debug.Log("Firebase Raw JSON: " + json);

        entryDataList.Clear();

        if (request.result != UnityWebRequest.Result.Success || string.IsNullOrEmpty(json) || json == "null")
        {
            Debug.LogWarning("Leaderboard empty or not available.");
            RefreshUI();
            yield break;
        }

        // تبدیل json به دیکشنری ساده بدون MiniJSON
        var dict = SimpleJsonDictionary(json);
        foreach (var entry in dict)
        {
            var entryJson = entry.Value;
            LeaderboardEntryData entryData = JsonUtility.FromJson<LeaderboardEntryData>(entryJson);
            if (!string.IsNullOrEmpty(entryData.playerName) && !string.IsNullOrEmpty(entryData.playerCountry))
                entryDataList.Add(entryData);
        }

        entryDataList = entryDataList.OrderBy(e => e.time).Take(maxEntries).ToList();
        Debug.Log($"Total loaded entries: {entryDataList.Count}");
        RefreshUI();
    }

    // تبدیل JSON به دیکشنری key/value ساده (هر رکورد leaderboard یک شیء است)
    private Dictionary<string, string> SimpleJsonDictionary(string json)
    {
        var dict = new Dictionary<string, string>();
        // فقط حالت {"id":{"playerName":"...","playerCountry":"...","time":...}, ...}
        int depth = 0;
        int keyStart = -1, keyEnd = -1, objStart = -1, objEnd = -1;
        string key = "";
        for (int i = 0; i < json.Length; i++)
        {
            if (json[i] == '{') { depth++; if (depth == 2) objStart = i; }
            if (json[i] == '}') { if (depth == 2) { objEnd = i; if (key != "" && objStart != -1) dict[key] = json.Substring(objStart, objEnd - objStart + 1); key = ""; objStart = -1; objEnd = -1; } depth--; }
            if (depth == 1 && json[i] == '"') { keyStart = i + 1; keyEnd = json.IndexOf('"', keyStart); key = json.Substring(keyStart, keyEnd - keyStart); i = keyEnd; }
        }
        return dict;
    }

    private void RefreshUI()
    {
        if (leaderboardContainer == null)
        {
            Debug.LogError("Leaderboard container not found!");
            return;
        }
        leaderboardContainer.Clear();

        foreach (var entry in entryDataList)
        {
            var entryElement = leaderboardEntryTemplate.CloneTree();
            entryElement.Q<Label>("PlayerName").text = entry.playerName;
            entryElement.Q<Label>("PlayerCountry").text = entry.playerCountry;
            entryElement.Q<Label>("PlayerTime").text = FormatTime(entry.time);
            leaderboardContainer.Add(entryElement);
        }
        Debug.Log("Leaderboard UI refreshed!");
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        return $"{minutes:00}:{seconds:00}";
    }
}