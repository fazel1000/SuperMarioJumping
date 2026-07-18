using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Leaderboard;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform content;

    [Header("Leaderboard Title")]
    [SerializeField]
    private string leaderboardTitle =
        "GLOBAL CARD MATCHING PUZZLE LEADERBOARD";

    [SerializeField] private float titleHeight = 110f;
    [SerializeField] private float titleFontSize = 38f;

    [SerializeField] private Color titleBackgroundColor =
        new Color(0.01f, 0.01f, 0.01f, 0.98f);

    [SerializeField] private Color titleTextColor =
        new Color(1f, 0.82f, 0.15f, 1f);

    [Header("Column Titles")]
    [SerializeField] private string rankHeader = "Rank";
    [SerializeField] private string nameHeader = "Name";
    [SerializeField] private string countryHeader = "Country";
    [SerializeField] private string timeHeader = "Time";

    [Header("Column Widths")]
    [Min(40f)]
    [SerializeField] private float rankColumnWidth = 130f;

    [SerializeField] private float nameColumnRatio = 1.4f;
    [SerializeField] private float countryColumnRatio = 1f;
    [SerializeField] private float timeColumnRatio = 0.9f;

    [Header("Row Appearance")]
    [SerializeField] private float headerHeight = 70f;
    [SerializeField] private float rowHeight = 62f;
    [SerializeField] private float rowSpacing = 6f;
    [SerializeField] private int contentPadding = 6;

    [SerializeField] private Color headerColor =
        new Color(0.02f, 0.02f, 0.02f, 0.95f);

    [SerializeField] private Color firstRowColor =
        new Color(0.08f, 0.08f, 0.08f, 0.82f);

    [SerializeField] private Color secondRowColor =
        new Color(0.13f, 0.13f, 0.13f, 0.82f);

    [Header("Text Appearance")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float headerFontSize = 28f;
    [SerializeField] private float rowFontSize = 25f;
    [SerializeField] private Color headerTextColor = Color.white;
    [SerializeField] private Color rowTextColor = Color.white;

    [Header("Row Stroke")]
    [SerializeField] private bool showRowStroke = true;

    [SerializeField] private Color rowStrokeColor =
        new Color(1f, 1f, 1f, 0.55f);

    [SerializeField] private Vector2 rowStrokeDistance =
        new Vector2(2f, -2f);

    [Header("Settings")]
    [Min(1)]
    [SerializeField] private int requestLimit = 10000;

    [Header("Proxy Client")]
    [SerializeField] private LeaderboardProxyClient proxyClient;

    private readonly List<LeaderboardEntryData> entryDataList =
        new List<LeaderboardEntryData>();

    private ScrollRect scrollRect;

    private void Start()
    {
        if (content == null)
        {
            Debug.LogError(
                "LeaderboardManager: Content is not assigned."
            );

            return;
        }

        ConfigureContent();

        scrollRect =
            content.GetComponentInParent<ScrollRect>();

        if (proxyClient == null)
        {
            proxyClient =
                GetComponent<LeaderboardProxyClient>();
        }

        if (proxyClient == null)
        {
            proxyClient =
                FindFirstObjectByType<LeaderboardProxyClient>();
        }

        if (proxyClient == null)
        {
            Debug.LogWarning(
                "LeaderboardManager: Proxy Client not found."
            );

            RefreshUI();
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
            Debug.LogWarning(
                "LeaderboardManager: Proxy Client is missing."
            );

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
                (success, response) =>
                {
                    if (success)
                    {
                        StartCoroutine(RefreshFromProxy());
                    }
                    else
                    {
                        Debug.LogWarning(
                            "SubmitScore failed: " + response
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
        bool succeeded = false;

        LeaderboardEntryData[] results = null;

        yield return proxyClient.GetTopScores(
            requestLimit,
            (success, entries) =>
            {
                completed = true;
                succeeded = success;
                results = entries;
            }
        );

        if (!completed || !succeeded)
        {
            Debug.LogWarning(
                "LeaderboardManager: Failed to load leaderboard."
            );

            yield break;
        }

        entryDataList.Clear();

        if (results != null)
        {
            entryDataList.AddRange(
                results
                    .Where(entry =>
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

    private void ConfigureContent()
    {
        content.anchorMin =
            new Vector2(0f, 1f);

        content.anchorMax =
            new Vector2(1f, 1f);

        content.pivot =
            new Vector2(0.5f, 1f);

        VerticalLayoutGroup layout =
            content.GetComponent<VerticalLayoutGroup>();

        if (layout == null)
        {
            layout =
                content.gameObject.AddComponent<
                    VerticalLayoutGroup
                >();
        }

        layout.padding =
            new RectOffset(
                contentPadding,
                contentPadding,
                contentPadding,
                contentPadding
            );

        layout.spacing = rowSpacing;

        layout.childAlignment =
            TextAnchor.UpperCenter;

        layout.childControlWidth = true;
        layout.childControlHeight = true;

        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            content.GetComponent<ContentSizeFitter>();

        if (fitter == null)
        {
            fitter =
                content.gameObject.AddComponent<
                    ContentSizeFitter
                >();
        }

        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
    }

    private void RefreshUI()
    {
        ClearRows();

        CreateTitle();
        CreateHeader();

        for (int index = 0;
             index < entryDataList.Count;
             index++)
        {
            CreateEntryRow(
                entryDataList[index],
                index
            );
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            content
        );

        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void ClearRows()
    {
        for (int index = content.childCount - 1;
             index >= 0;
             index--)
        {
            Transform child =
                content.GetChild(index);

            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    private void CreateTitle()
    {
        GameObject titleRow =
            CreateBaseRow(
                "Leaderboard Title",
                titleBackgroundColor,
                titleHeight,
                false
            );

        GameObject titleCell =
            CreateTextObject(
                titleRow.transform,
                leaderboardTitle,
                titleFontSize,
                titleTextColor,
                true
            );

        LayoutElement titleLayout =
            titleCell.GetComponent<LayoutElement>();

        titleLayout.minWidth = 0f;
        titleLayout.preferredWidth = 0f;
        titleLayout.flexibleWidth = 1f;
        titleLayout.flexibleHeight = 1f;

        TextMeshProUGUI titleText =
            titleCell.GetComponent<TextMeshProUGUI>();

        titleText.enableAutoSizing = true;
        titleText.fontSizeMax = titleFontSize;
        titleText.fontSizeMin = 20f;

        titleText.enableWordWrapping = false;

        titleText.overflowMode =
            TextOverflowModes.Ellipsis;
    }

    private void CreateHeader()
    {
        GameObject header =
            CreateBaseRow(
                "Leaderboard Header",
                headerColor,
                headerHeight,
                false
            );

        CreateFixedTextCell(
            header.transform,
            rankHeader,
            headerFontSize,
            headerTextColor,
            rankColumnWidth,
            true
        );

        CreateFlexibleTextCell(
            header.transform,
            nameHeader,
            headerFontSize,
            headerTextColor,
            nameColumnRatio,
            true
        );

        CreateFlexibleTextCell(
            header.transform,
            countryHeader,
            headerFontSize,
            headerTextColor,
            countryColumnRatio,
            true
        );

        CreateFlexibleTextCell(
            header.transform,
            timeHeader,
            headerFontSize,
            headerTextColor,
            timeColumnRatio,
            true
        );
    }

    private void CreateEntryRow(
        LeaderboardEntryData entry,
        int index)
    {
        Color backgroundColor =
            index % 2 == 0
                ? firstRowColor
                : secondRowColor;

        GameObject row =
            CreateBaseRow(
                $"Leaderboard Row {index + 1}",
                backgroundColor,
                rowHeight,
                showRowStroke
            );

        CreateFixedTextCell(
            row.transform,
            (index + 1).ToString(),
            rowFontSize,
            rowTextColor,
            rankColumnWidth,
            true
        );

        CreateFlexibleTextCell(
            row.transform,
            entry.playerName,
            rowFontSize,
            rowTextColor,
            nameColumnRatio,
            false
        );

        CreateFlexibleTextCell(
            row.transform,
            entry.playerCountry,
            rowFontSize,
            rowTextColor,
            countryColumnRatio,
            false
        );

        CreateFlexibleTextCell(
            row.transform,
            FormatTime(entry.time),
            rowFontSize,
            rowTextColor,
            timeColumnRatio,
            false
        );
    }

    private GameObject CreateBaseRow(
        string objectName,
        Color backgroundColor,
        float height,
        bool addStroke)
    {
        GameObject row =
            new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement)
            );

        row.transform.SetParent(content, false);

        RectTransform rowRect =
            row.GetComponent<RectTransform>();

        rowRect.anchorMin =
            new Vector2(0f, 1f);

        rowRect.anchorMax =
            new Vector2(1f, 1f);

        rowRect.pivot =
            new Vector2(0.5f, 1f);

        rowRect.sizeDelta =
            new Vector2(0f, height);

        Image rowImage =
            row.GetComponent<Image>();

        rowImage.color = backgroundColor;
        rowImage.raycastTarget = true;

        LayoutElement rowLayout =
            row.GetComponent<LayoutElement>();

        rowLayout.minHeight = height;
        rowLayout.preferredHeight = height;
        rowLayout.flexibleHeight = 0f;

        HorizontalLayoutGroup horizontalLayout =
            row.GetComponent<HorizontalLayoutGroup>();

        horizontalLayout.padding =
            new RectOffset(8, 8, 2, 2);

        horizontalLayout.spacing = 4f;

        horizontalLayout.childAlignment =
            TextAnchor.MiddleCenter;

        horizontalLayout.childControlWidth = true;
        horizontalLayout.childControlHeight = true;

        horizontalLayout.childForceExpandWidth = false;
        horizontalLayout.childForceExpandHeight = true;

        if (addStroke)
        {
            UnityEngine.UI.Outline outline =
                row.AddComponent<UnityEngine.UI.Outline>();

            outline.effectColor =
                rowStrokeColor;

            outline.effectDistance =
                rowStrokeDistance;

            outline.useGraphicAlpha = false;
        }

        return row;
    }

    private void CreateFixedTextCell(
        Transform parent,
        string value,
        float fontSize,
        Color textColor,
        float fixedWidth,
        bool bold)
    {
        GameObject cell =
            CreateTextObject(
                parent,
                value,
                fontSize,
                textColor,
                bold
            );

        LayoutElement layoutElement =
            cell.GetComponent<LayoutElement>();

        layoutElement.minWidth = fixedWidth;
        layoutElement.preferredWidth = fixedWidth;
        layoutElement.flexibleWidth = 0f;
        layoutElement.flexibleHeight = 1f;
    }

    private void CreateFlexibleTextCell(
        Transform parent,
        string value,
        float fontSize,
        Color textColor,
        float flexibleWidth,
        bool bold)
    {
        GameObject cell =
            CreateTextObject(
                parent,
                value,
                fontSize,
                textColor,
                bold
            );

        LayoutElement layoutElement =
            cell.GetComponent<LayoutElement>();

        layoutElement.minWidth = 0f;
        layoutElement.preferredWidth = 0f;

        layoutElement.flexibleWidth =
            Mathf.Max(0.01f, flexibleWidth);

        layoutElement.flexibleHeight = 1f;
    }

    private GameObject CreateTextObject(
        Transform parent,
        string value,
        float fontSize,
        Color textColor,
        bool bold)
    {
        GameObject cell =
            new GameObject(
                "Text Cell",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(LayoutElement),
                typeof(TextMeshProUGUI)
            );

        cell.transform.SetParent(parent, false);

        TextMeshProUGUI text =
            cell.GetComponent<TextMeshProUGUI>();

        text.text =
            string.IsNullOrWhiteSpace(value)
                ? "-"
                : value;

        if (font != null)
        {
            text.font = font;
        }

        text.fontSize = fontSize;
        text.color = textColor;

        text.alignment =
            TextAlignmentOptions.Center;

        text.enableWordWrapping = false;

        text.overflowMode =
            TextOverflowModes.Ellipsis;

        text.raycastTarget = false;

        text.margin =
            Vector4.zero;

        text.fontStyle =
            bold
                ? FontStyles.Bold
                : FontStyles.Normal;

        return cell;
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