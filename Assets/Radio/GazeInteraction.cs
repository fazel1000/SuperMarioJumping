using TMPro;
using UnityEngine;

[System.Serializable]
public class InteractionSetting
{
    [Tooltip("نام Layer آبجکت")]
    public string layerName;

    [Tooltip("متنی که برای این Layer نمایش داده می‌شود")]
    public TextMeshProUGUI textToDisplay;

    [Min(0.1f)]
    [Tooltip("فاصله مجاز تعامل با این Layer")]
    public float interactionDistance = 2f;

    [Min(0f)]
    [Tooltip("مدت نمایش متن")]
    public float showDuration = 1f;
}

public class GazeInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField]
    private InteractionSetting[] interactionSettings;

    [Header("Tap Away Mistake Counter")]
    [Tooltip("Layer سلول‌های TapAway")]
    [SerializeField]
    private string tapAwayCellLayerName = "Interactable";

    [Tooltip("متن Mistake Fixes Left")]
    [SerializeField]
    private TextMeshProUGUI mistakeFixesText;

    private float hideTime = -1f;

    private TextMeshProUGUI currentTextObject;
    private GameObject currentTargetObject;
    private InteractionSetting currentSetting;

    private void Start()
    {
        HideAllInteractionTexts();

        if (mistakeFixesText != null)
        {
            mistakeFixesText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        float maximumDistance =
            GetMaximumInteractionDistance();

        Ray ray = new Ray(
            transform.position,
            transform.forward
        );

        bool hasHit = Physics.Raycast(
            ray,
            out RaycastHit hit,
            maximumDistance
        );

        if (hasHit)
        {
            HandleHit(hit);
        }
        else
        {
            ClearCurrentTarget();
            SetMistakeFixesVisible(false);
        }

        UpdateNormalTextTimer();
    }

    private void HandleHit(RaycastHit hit)
    {
        GameObject hitObject =
            hit.collider.gameObject;

        string hitLayerName =
            LayerMask.LayerToName(
                hitObject.layer
            );

        InteractionSetting matchedSetting =
            FindMatchingSetting(
                hitLayerName
            );

        bool isInsideSettingDistance =
            matchedSetting != null &&
            hit.distance <=
            matchedSetting.interactionDistance;

        bool isTapAwayCell =
            hitLayerName == tapAwayCellLayerName &&
            isInsideSettingDistance;

        SetMistakeFixesVisible(
            isTapAwayCell
        );

        if (!isInsideSettingDistance)
        {
            ClearCurrentTarget();
            return;
        }

        if (currentTargetObject == hitObject &&
            currentSetting == matchedSetting)
        {
            return;
        }

        HideCurrentInteractionText();

        ShowSpecificText(
            matchedSetting
        );

        currentTargetObject = hitObject;
        currentSetting = matchedSetting;
    }

    private InteractionSetting FindMatchingSetting(
        string layerName)
    {
        if (interactionSettings == null)
        {
            return null;
        }

        foreach (
            InteractionSetting setting
            in interactionSettings)
        {
            if (setting == null)
            {
                continue;
            }

            if (setting.layerName == layerName)
            {
                return setting;
            }
        }

        return null;
    }

    private float GetMaximumInteractionDistance()
    {
        float maximumDistance = 0.1f;

        if (interactionSettings == null)
        {
            return maximumDistance;
        }

        foreach (
            InteractionSetting setting
            in interactionSettings)
        {
            if (setting == null)
            {
                continue;
            }

            maximumDistance = Mathf.Max(
                maximumDistance,
                setting.interactionDistance
            );
        }

        return maximumDistance;
    }

    private void ShowSpecificText(
        InteractionSetting setting)
    {
        if (setting == null)
        {
            return;
        }

        if (setting.textToDisplay == null)
        {
            Debug.LogWarning(
                $"GazeInteraction: Text for layer " +
                $"'{setting.layerName}' is not assigned."
            );

            return;
        }

        currentTextObject =
            setting.textToDisplay;

        currentTextObject
            .gameObject
            .SetActive(true);

        hideTime =
            Time.time +
            Mathf.Max(
                0f,
                setting.showDuration
            );
    }

    private void UpdateNormalTextTimer()
    {
        if (currentTextObject == null)
        {
            return;
        }

        if (!currentTextObject.gameObject.activeSelf)
        {
            return;
        }

        if (Time.time < hideTime)
        {
            return;
        }

        HideCurrentInteractionText();
    }

    private void SetMistakeFixesVisible(
        bool visible)
    {
        if (mistakeFixesText == null)
        {
            return;
        }

        GameObject textObject =
            mistakeFixesText.gameObject;

        if (textObject.activeSelf != visible)
        {
            textObject.SetActive(visible);
        }
    }

    private void ClearCurrentTarget()
    {
        HideCurrentInteractionText();

        currentTargetObject = null;
        currentSetting = null;
    }

    private void HideCurrentInteractionText()
    {
        if (currentTextObject != null)
        {
            currentTextObject
                .gameObject
                .SetActive(false);
        }

        currentTextObject = null;
        hideTime = -1f;
    }

    private void HideAllInteractionTexts()
    {
        if (interactionSettings == null)
        {
            return;
        }

        foreach (
            InteractionSetting setting
            in interactionSettings)
        {
            if (setting == null ||
                setting.textToDisplay == null)
            {
                continue;
            }

            setting.textToDisplay
                .gameObject
                .SetActive(false);
        }
    }

    private void OnDisable()
    {
        ClearCurrentTarget();
        SetMistakeFixesVisible(false);
    }
}