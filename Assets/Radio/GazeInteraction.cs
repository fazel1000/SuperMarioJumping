using TMPro;
using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

[System.Serializable]
public class InteractionSetting
{
    [Tooltip("نام Layer آبجکت")]
    public string layerName;

    [Tooltip("متنی که برای این Layer نمایش داده می‌شود")]
    public TextMeshProUGUI textToDisplay;

    [Min(0.1f)]
    [Tooltip("فاصله مجاز نمایش متن")]
    public float interactionDistance = 2f;

    [Min(0f)]
    [Tooltip("مدت نمایش متن معمولی")]
    public float showDuration = 1f;
}

public class GazeInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField]
    private InteractionSetting[] interactionSettings;

    [Header("Shrek Interaction")]
    [SerializeField]
    private string shrekLayerName = "ShrekInteractable";

    [SerializeField]
    private KeyCode shrekInteractionKey = KeyCode.E;

    [SerializeField]
    private ShrekPuzzleDialogue shrekPuzzleDialogue;

    [Header("TapAway Texts")]
    [Tooltip("Layer سلول‌های TapAway")]
    [SerializeField]
    private string tapAwayCellLayerName = "Interactable";

    [Tooltip("متن Mistake Fixes Left")]
    [SerializeField]
    private TextMeshProUGUI mistakeFixesText;

    [Tooltip("هشدار تمام‌شدن Mistake Fixes")]
    [SerializeField]
    private TextMeshProUGUI noMistakeFixesText;

    private float hideTime = -1f;

    private TextMeshProUGUI currentTextObject;
    private GameObject currentTargetObject;
    private InteractionSetting currentSetting;

    private void Awake()
    {
        if (shrekPuzzleDialogue == null)
        {
            shrekPuzzleDialogue =
                GetComponent<ShrekPuzzleDialogue>();
        }
    }

    private void Start()
    {
        HideAllInteractionTexts();
        HideTapAwayTexts();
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
            HideTapAwayTexts();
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

        UpdateTapAwayTexts(
            isTapAwayCell
        );

        if (!isInsideSettingDistance)
        {
            ClearCurrentTarget();
            return;
        }

        HandleShrekInteraction(
            hitLayerName
        );

        if (
            currentTargetObject == hitObject &&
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

    private void HandleShrekInteraction(
        string hitLayerName)
    {
        if (hitLayerName != shrekLayerName)
        {
            return;
        }

        if (!Input.GetKeyDown(
                shrekInteractionKey))
        {
            return;
        }

        if (shrekPuzzleDialogue == null)
        {
            Debug.LogWarning(
                "GazeInteraction: " +
                "Shrek Puzzle Dialogue is not assigned."
            );

            return;
        }

        HideCurrentInteractionText();
        HideTapAwayTexts();

        shrekPuzzleDialogue.OpenDialogue();
    }

    private void UpdateTapAwayTexts(
        bool lookingAtTapAwayCell)
    {
        if (!lookingAtTapAwayCell)
        {
            HideTapAwayTexts();
            return;
        }

        SetTextVisible(
            mistakeFixesText,
            true
        );

        bool noMistakeFixesLeft =
            Manager_TapAway.ForcedRemovesLeft <= 0;

        SetTextVisible(
            noMistakeFixesText,
            noMistakeFixesLeft
        );
    }

    private void HideTapAwayTexts()
    {
        SetTextVisible(
            mistakeFixesText,
            false
        );

        SetTextVisible(
            noMistakeFixesText,
            false
        );
    }

    private void SetTextVisible(
        TextMeshProUGUI textObject,
        bool visible)
    {
        if (textObject == null)
        {
            return;
        }

        if (
            textObject.gameObject.activeSelf !=
            visible)
        {
            textObject.gameObject.SetActive(
                visible
            );
        }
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
        if (
            setting == null ||
            setting.textToDisplay == null)
        {
            return;
        }

        currentTextObject =
            setting.textToDisplay;

        currentTextObject.gameObject.SetActive(
            true
        );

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
            currentTextObject.gameObject.SetActive(
                false
            );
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
            if (
                setting == null ||
                setting.textToDisplay == null)
            {
                continue;
            }

            setting.textToDisplay.gameObject.SetActive(
                false
            );
        }
    }

    private void OnDisable()
    {
        ClearCurrentTarget();
        HideTapAwayTexts();
    }
}