using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Game.Leaderboard;

public class LeaderboardManager : MonoBehaviour
{
    [Header("Canvas UI")]
    [Tooltip("Content داخل Scroll View")]
    [SerializeField] private RectTransform leaderboardContent;

    [Tooltip("همان LeaderboardRow غیرفعال که داخل Content قرار دارد")]
    [SerializeField] private GameObject leaderboardRowTemplate;

    [Header("All Records")]
    [Min(1)]
    [Tooltip("تعداد رکوردی که از سرور درخواست می‌شود")]
    [SerializeField] private int serverRequestLimit = 10000;

    [Header("Proxy Client")]
    [SerializeField] private LeaderboardProxyClient proxyClient;

    private readonly List<LeaderboardEntryData> entryDataList =
        new List<LeaderboardEntryData>();

    private readonly List<GameObject> generatedRows =
        new List<GameObject>();

    private void Start()
    {
        if (leaderboardRowTemplate != null)
        {
            leaderboardRowTemplate.SetActive(false);

            if (leaderboardContent == null)
            {
                leaderboardContent =
                    leaderboardRowTemplate.transform.parent
                    as RectTransform;
            }
        }

        if (leaderboardContent == null)
        {
            Debug.LogError(
                "LeaderboardManager: Leaderboard Content is not assigned."
            );
        }

        if (leaderboardRowTemplate == null)
        {
            Debug.LogError(
                "LeaderboardManager: Leaderboard Row Template is not assigned."
            );
        }

        if (proxyClient == null)
        {
            proxyClient =
                GetComponent<LeaderboardProxyClient>();

            if (proxyClient == null)
            {
                proxyClient =
                    FindObjectOfType<LeaderboardProxyClient>();
            }
        }

        if (proxyClient == null)
        {
            Debug.LogWarning(
                "LeaderboardManager: Proxy client is not assigned; " +
                "leaderboard will not fetch remote data."
            );

            return;
        }

        StartCoroutine(RefreshFromProxy());
    }

    public void SubmitScore(
        string playerName,
        string playerCountry,
        float time)
    {
        if (proxyClient == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(playerName) ||
            string.IsNullOrWhiteSpace(playerCountry))
        {
            return;
        }

        StartCoroutine(
            proxyClient.SubmitScore(
                playerName.Trim(),
                playerCountry.Trim(),
                time,
                (ok, response) =>
                {
                    if (ok)
                    {
                        StartCoroutine(
                            RefreshFromProxy()
                        );
                    }
                    else
                    {
                        Debug.LogWarning(
                            "SubmitScore failed: " +
                            response
                        );
                    }
                }
            )
        );
    }

    public IEnumerator RefreshFromProxy()
    {
        if (proxyClient == null)
        {
            yield break;
        }

        bool completed = false;
        LeaderboardEntryData[] results = null;

        yield return proxyClient.GetTopScores(
            Mathf.Max(1, serverRequestLimit),
            (ok, entries) =>
            {
                if (ok)
                {
                    results = entries;
                }

                completed = true;
            }
        );

        while (!completed)
        {
            yield return null;
        }

        entryDataList.Clear();

        if (results != null)
        {
            entryDataList.AddRange(
                results
                    .Where(
                        entry =>
                            entry != null &&
                            !string.IsNullOrWhiteSpace(
                                entry.playerName
                            ) &&
                            !string.IsNullOrWhiteSpace(
                                entry.playerCountry
                            )
                    )
                    .OrderBy(entry => entry.time)
            );
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (leaderboardContent == null ||
            leaderboardRowTemplate == null)
        {
            return;
        }

        ClearGeneratedRows();

        for (int index = 0;
             index < entryDataList.Count;
             index++)
        {
            LeaderboardEntryData entry =
                entryDataList[index];

            GameObject row =
                Instantiate(
                    leaderboardRowTemplate,
                    leaderboardContent
                );

            row.name =
                "LeaderboardRow_" +
                (index + 1);

            SetText(
                row.transform,
                "RankText",
                (index + 1).ToString()
            );

            SetText(
                row.transform,
                "PlayerNameText",
                entry.playerName
            );

            SetText(
                row.transform,
                "CountryText",
                entry.playerCountry
            );

            SetText(
                row.transform,
                "TimeText",
                FormatTime(entry.time)
            );

            row.SetActive(true);
            generatedRows.Add(row);
        }

        Canvas.ForceUpdateCanvases();
    }

    private void ClearGeneratedRows()
    {
        foreach (GameObject row in generatedRows)
        {
            if (row != null)
            {
                Destroy(row);
            }
        }

        generatedRows.Clear();
    }

    private void SetText(
        Transform row,
        string objectName,
        string value)
    {
        TMP_Text targetText =
            FindTextByName(
                row,
                objectName
            );

        if (targetText == null)
        {
            Debug.LogWarning(
                "LeaderboardManager: " +
                objectName +
                " was not found inside " +
                row.name
            );

            return;
        }

        targetText.text = value;
    }

    private TMP_Text FindTextByName(
        Transform parent,
        string objectName)
    {
        TMP_Text[] texts =
            parent.GetComponentsInChildren<TMP_Text>(
                true
            );

        foreach (TMP_Text text in texts)
        {
            if (text.gameObject.name == objectName)
            {
                return text;
            }
        }

        return null;
    }

    private string FormatTime(float time)
    {
        int minutes =
            Mathf.FloorToInt(time / 60f);

        int seconds =
            Mathf.FloorToInt(time % 60f);

        return $"{minutes:00}:{seconds:00}";
    }
}