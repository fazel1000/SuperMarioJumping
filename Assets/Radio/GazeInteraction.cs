using TMPro;
using UnityEngine;

[System.Serializable]
public class InteractionSetting
{
    [Tooltip("نام Layer آبجکت")]
    public string layerName;

    [Tooltip("متنی که برای این Layer نمایش داده می‌شود")]
    public TextMeshProUGUI textToDisplay;

    [Tooltip("مدت نمایش متن عادی")]
    public float showDuration = 1f;
}

public class GazeInteraction : MonoBehaviour
{
    [Header("General Settings")]
    [SerializeField]
    private float interactionDistance = 2f;

    [SerializeField]
    private InteractionSetting[] interactionSettings;

    [Header("Tap Away Mistake Counter")]
    [Tooltip("Layer سلول‌های TapAway")]
    [SerializeField]
    private string tapAwayCellLayerName = "Interactable";

    [Tooltip("متن Mistake Fixes Left را اینجا قرار بده")]
    [SerializeField]
    private TextMeshProUGUI mistakeFixesText;

    private float hideTime = -1f;

    private TextMeshProUGUI currentTextObject;
    private GameObject currentTargetObject;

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
        Ray ray = new Ray(
            transform.position,
            transform.forward
        );

        bool hasHit = Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance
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

        bool isTapAwayCell =
            hitLayerName == tapAwayCellLayerName;

        SetMistakeFixesVisible(
            isTapAwayCell
        );

        InteractionSetting matchedSetting =
            FindMatchingSetting(
                hitLayerName
            );

        if (matchedSetting == null)
        {
            ClearCurrentTarget();
            return;
        }

        if (currentTargetObject == hitObject)
        {
            return;
        }

        HideCurrentInteractionText();

        ShowSpecificText(
            matchedSetting
        );

        currentTargetObject =
            hitObject;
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
            if (
                setting != null &&
                setting.layerName == layerName
            )
            {
                return setting;
            }
        }

        return null;
    }

    private void ShowSpecificText(
        InteractionSetting setting)
    {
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
    }

    private void HideCurrentInteractionText()
    {
        if (currentTextObject == null)
        {
            return;
        }

        currentTextObject
            .gameObject
            .SetActive(false);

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
            if (
                setting != null &&
                setting.textToDisplay != null
            )
            {
                setting.textToDisplay
                    .gameObject
                    .SetActive(false);
            }
        }
    }

    private void OnDisable()
    {
        ClearCurrentTarget();
        SetMistakeFixesVisible(false);
    }
}