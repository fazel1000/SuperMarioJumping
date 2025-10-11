using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;
using Game.Leaderboard;

public class LeaderboardManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private VisualTreeAsset leaderboardEntryTemplate;
    private VisualElement leaderboardContainer;

    [Header("Settings")]
    [SerializeField] private int maxEntries = 10;

    [Header("Proxy Client")]
    [SerializeField] private LeaderboardProxyClient proxyClient;

    private List<LeaderboardEntryData> entryDataList = new List<LeaderboardEntryData>();

    private void Start()
    {
        if (uiDocument == null)
        {
            Debug.LogError("LeaderboardManager: UIDocument not assigned");
            return;
        }

        var root = uiDocument.rootVisualElement;

        // اگر LeaderboardContainer پیدا نشد، از ScrollView استفاده کن و سپس VisualElement مورد نظر را از داخل آن پیدا کن
        leaderboardContainer = root.Q<VisualElement>("LeaderboardContainer");
        if (leaderboardContainer == null)
        {
            var scroll = root.Q<ScrollView>();
            if (scroll != null)
            {
                leaderboardContainer = scroll.Q<VisualElement>("LeaderboardContainer");
            }
        }

        if (leaderboardContainer == null)
        {
            Debug.LogError("LeaderboardManager: LeaderboardContainer not found in UXML");
        }

        // Try to auto-assign proxyClient if not assigned in Inspector
        if (proxyClient == null)
        {
            proxyClient = GetComponent<LeaderboardProxyClient>();
            if (proxyClient == null)
                proxyClient = FindObjectOfType<LeaderboardProxyClient>();
        }

        if (proxyClient == null)
            Debug.LogWarning("LeaderboardManager: Proxy client not assigned; leaderboard will not fetch remote data");
        else
            StartCoroutine(RefreshFromProxy());
    }

    public void SubmitScore(string playerName, string playerCountry, float time)
    {
        if (proxyClient == null) return;
        if (string.IsNullOrEmpty(playerName) || string.IsNullOrEmpty(playerCountry)) return;

        StartCoroutine(proxyClient.SubmitScore(playerName, playerCountry, time, (ok, resp) =>
        {
            if (ok)
            {
                StartCoroutine(RefreshFromProxy());
            }
            else
            {
                Debug.LogWarning("SubmitScore failed: " + resp);
            }
        }));
    }

    public IEnumerator RefreshFromProxy()
    {
        if (proxyClient == null) yield break;

        bool completed = false;
        LeaderboardEntryData[] results = null;

        yield return proxyClient.GetTopScores(maxEntries, (ok, entries) =>
        {
            if (ok) results = entries;
            completed = true;
        });

        while (!completed) yield return null;

        entryDataList.Clear();
        if (results != null)
            entryDataList = results.Where(e => e != null && !string.IsNullOrEmpty(e.playerName) && !string.IsNullOrEmpty(e.playerCountry)).ToList();

        entryDataList = entryDataList.OrderBy(e => e.time).Take(maxEntries).ToList();
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (leaderboardContainer == null)
        {
            Debug.LogError("Leaderboard container not found!");
            return;
        }
        leaderboardContainer.Clear();

        if (leaderboardEntryTemplate == null)
        {
            Debug.LogWarning("LeaderboardManager: leaderboardEntryTemplate not assigned");
            return;
        }

        foreach (var entry in entryDataList)
        {
            var entryElement = leaderboardEntryTemplate.CloneTree();

            var nameLabel = entryElement.Q<Label>("PlayerName");
            var countryLabel = entryElement.Q<Label>("PlayerCountry");
            var timeLabel = entryElement.Q<Label>("PlayerTime");

            if (nameLabel != null) nameLabel.text = entry.playerName;
            if (countryLabel != null) countryLabel.text = entry.playerCountry;
            if (timeLabel != null) timeLabel.text = FormatTime(entry.time);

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