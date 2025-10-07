using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Firebase.Firestore;
using System.Linq;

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
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private VisualTreeAsset leaderboardEntryTemplate;
    private VisualElement leaderboardContainer;

    [Header("Settings")]
    [SerializeField] private int maxEntries = 50;

    private List<LeaderboardEntryData> entryDataList = new List<LeaderboardEntryData>();
    private FirebaseFirestore firestore;

    private void Awake()
    {
        if (uiDocument == null) return;
        var root = uiDocument.rootVisualElement;
        leaderboardContainer = root.Q<VisualElement>("LeaderboardContainer");

        firestore = FirebaseFirestore.DefaultInstance;

        LoadLeaderboardData();
    }

    public void LoadLeaderboardData()
    {
        var future = firestore.Collection("leaderboard")
                              .OrderBy("time")
                              .Limit(maxEntries)
                              .GetSnapshotAsync();

        future.ContinueWith(task =>
        {
            if (task.IsCompleted)
            {
                var snapshot = task.Result;
                entryDataList.Clear();
                foreach (var doc in snapshot.Documents)
                {
                    var data = doc.ConvertTo<LeaderboardEntryData>();
                    if (!string.IsNullOrEmpty(data.playerName) && !string.IsNullOrEmpty(data.playerCountry))
                        entryDataList.Add(data);
                }
                RefreshUI();
            }

            // Release explicit
            task.Dispose();
        });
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

        entryDataList.Add(data);
        entryDataList = entryDataList.OrderBy(e => e.time).Take(maxEntries).ToList();
        RefreshUI();

        var future = firestore.Collection("leaderboard").AddAsync(data);
        future.ContinueWith(task =>
        {
            // Release explicit
            task.Dispose();
        });
    }

    private void RefreshUI()
    {
        if (leaderboardContainer == null) return;
        leaderboardContainer.Clear();

        foreach (var entry in entryDataList.Take(maxEntries))
        {
            var entryElement = leaderboardEntryTemplate.CloneTree();
            entryElement.Q<Label>("PlayerName").text = entry.playerName;
            entryElement.Q<Label>("PlayerCountry").text = entry.playerCountry;
            entryElement.Q<Label>("PlayerTime").text = FormatTime(entry.time);
            leaderboardContainer.Add(entryElement);
        }
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        return $"{minutes:00}:{seconds:00}";
    }
}
