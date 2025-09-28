using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using System.IO;
using System.Linq;

[System.Serializable]
public class LeaderboardData
{
    public List<LeaderboardEntryData> entries = new List<LeaderboardEntryData>();
}

[System.Serializable]
public class LeaderboardEntryData
{
    public string playerName;
    public string playerCountry;
    public float time;
}

public class LeaderboardManager : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Assign the UIDocument of the Canvas where leaderboard should appear.")]
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private VisualTreeAsset leaderboardEntryTemplate;
    private VisualElement leaderboardContainer;

    [Header("Settings")]
    [SerializeField] private int maxEntries = 50;

    private List<LeaderboardEntryData> entryDataList = new List<LeaderboardEntryData>();
    private string savePath;

    private void Awake()
    {
        if (uiDocument == null)
        {
            Debug.LogError("UIDocument not assigned in LeaderboardManager!");
            return;
        }

        var root = uiDocument.rootVisualElement;
        leaderboardContainer = root.Q<VisualElement>("LeaderboardContainer");

        if (leaderboardContainer == null)
            Debug.LogWarning("LeaderboardContainer not found! نام آن باید دقیقاً 'LeaderboardContainer' باشد و در UXML تعریف شود.");
        else
            leaderboardContainer.visible = true;

        savePath = Path.Combine(Application.persistentDataPath, "leaderboard.json");

        LoadLeaderboardData();
        RefreshUI();
    }

    public bool AddScore(string playerName, string playerCountry, float time)
    {
        if (leaderboardContainer == null)
        {
            Debug.LogWarning("LeaderboardContainer is null, cannot add score!");
            return false;
        }

        entryDataList.Add(new LeaderboardEntryData
        {
            playerName = playerName,
            playerCountry = playerCountry,
            time = time
        });

        // مرتب‌سازی بر اساس زمان
        entryDataList = entryDataList.OrderBy(e => e.time).ToList();

        // محدود کردن تعداد رکوردها به maxEntries
        if (entryDataList.Count > maxEntries)
        {
            entryDataList = entryDataList.Take(maxEntries).ToList();
        }

        SaveLeaderboardData();
        RefreshUI();

        bool isTop = entryDataList.Any(e => e.playerName == playerName && e.playerCountry == playerCountry && Mathf.Approximately(e.time, time));
        return isTop;
    }

    private void RefreshUI()
    {
        if (leaderboardContainer != null)
            leaderboardContainer.Clear();

        // فقط حداکثر maxEntries رکورد را نمایش بده
        foreach (var entry in entryDataList.Take(maxEntries))
        {
            VisualElement entryElement = leaderboardEntryTemplate.CloneTree();

            var nameLabel = entryElement.Q<Label>("PlayerName");
            var countryLabel = entryElement.Q<Label>("PlayerCountry");
            var timeLabel = entryElement.Q<Label>("PlayerTime");

            if (nameLabel != null) { nameLabel.text = entry.playerName; nameLabel.style.color = Color.white; }
            if (countryLabel != null) { countryLabel.text = entry.playerCountry; countryLabel.style.color = Color.white; }
            if (timeLabel != null) { timeLabel.text = FormatTime(entry.time); timeLabel.style.color = Color.white; }

            leaderboardContainer.Add(entryElement);
        }
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    private void SaveLeaderboardData()
    {
        LeaderboardData data = new LeaderboardData { entries = entryDataList };
        File.WriteAllText(savePath, JsonUtility.ToJson(data));
    }

    private void LoadLeaderboardData()
    {
        if (!File.Exists(savePath)) return;
        string content = File.ReadAllText(savePath);
        LeaderboardData data = JsonUtility.FromJson<LeaderboardData>(content);
        entryDataList.Clear();
        if (data != null && data.entries != null)
            entryDataList.AddRange(data.entries.OrderBy(e => e.time).Take(maxEntries));
    }
}
