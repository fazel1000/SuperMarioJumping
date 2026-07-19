using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

public class ShrekPuzzleDialogue : MonoBehaviour
{
    private enum DialogueMode
    {
        StartPuzzle,
        ResetPuzzle,
        Completed
    }

    [Header("Main Dialogue")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Main Buttons")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;
    [SerializeField] private Button guideButton;

    [Header("Guide Canvas")]
    [SerializeField] private GameObject guidePanel;

    [Header("Guide Pages")]
    [SerializeField] private GameObject guidePage1;
    [SerializeField] private GameObject guidePage2;
    [SerializeField] private GameObject guidePage3;

    [Header("Guide Page 1 Buttons")]
    [SerializeField] private Button page1BackButton;
    [SerializeField] private Button page1LeftButton;
    [SerializeField] private Button page1RightButton;

    [Header("Guide Page 2 Buttons")]
    [SerializeField] private Button page2BackButton;
    [SerializeField] private Button page2LeftButton;
    [SerializeField] private Button page2RightButton;

    [Header("Guide Page 3 Buttons")]
    [SerializeField] private Button page3BackButton;
    [SerializeField] private Button page3LeftButton;
    [SerializeField] private Button page3RightButton;

    [Header("Puzzle Objects")]
    [SerializeField] private GameObject tapAwayObject;
    [SerializeField] private GameObject tapAwayPuzzleLocationObject;
    [SerializeField] private GameObject onionObject;

    [Header("Interaction")]
    [SerializeField] private GazeInteraction gazeInteraction;

    [Header("Dialogue Texts")]
    [TextArea(2, 5)]
    [SerializeField]
    private string startPuzzleText =
        "Do you want to start the puzzle?";

    [TextArea(2, 5)]
    [SerializeField]
    private string resetPuzzleText =
        "Do you want to reset the puzzle?";

    [TextArea(2, 5)]
    [SerializeField]
    private string completedText =
        "You have already completed the puzzle.";

    private DialogueMode currentMode;

    private bool dialogueIsOpen;
    private bool guideIsOpen;

    private int selectedButtonIndex;
    private int currentGuidePageIndex;
    private int guideOpenedFrame = -1;

    private Button[] selectableButtons;
    private GameObject[] guidePages;
    private Button[] guideBackButtons;

    private Coroutine guideSelectionRoutine;

    private void Awake()
    {
        selectableButtons = new Button[]
        {
            yesButton,
            noButton,
            guideButton
        };

        guidePages = new GameObject[]
        {
            guidePage1,
            guidePage2,
            guidePage3
        };

        guideBackButtons = new Button[]
        {
            page1BackButton,
            page2BackButton,
            page3BackButton
        };

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);

        HideAllGuidePages();

        SetPuzzleObjectsActive(false);

        RegisterButtonEvents();
    }

    private void OnEnable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced +=
            HandleOnionPlaced;
    }

    private void OnDisable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced -=
            HandleOnionPlaced;

        StopGuideSelectionRoutine();
    }

    private void OnDestroy()
    {
        UnregisterButtonEvents();
    }

    private void Update()
    {
        if (!dialogueIsOpen)
        {
            return;
        }

        if (guideIsOpen)
        {
            HandleGuideInput();
            return;
        }

        HandleMainDialogueInput();
    }

    private void RegisterButtonEvents()
    {
        if (yesButton != null)
        {
            yesButton.onClick.AddListener(
                HandleYesButton
            );
        }

        if (noButton != null)
        {
            noButton.onClick.AddListener(
                CloseDialogue
            );
        }

        if (guideButton != null)
        {
            guideButton.onClick.AddListener(
                OpenGuidePanel
            );
        }

        RegisterGuidePageButtons(
            page1BackButton,
            page1LeftButton,
            page1RightButton
        );

        RegisterGuidePageButtons(
            page2BackButton,
            page2LeftButton,
            page2RightButton
        );

        RegisterGuidePageButtons(
            page3BackButton,
            page3LeftButton,
            page3RightButton
        );
    }

    private void RegisterGuidePageButtons(
        Button backButton,
        Button leftButton,
        Button rightButton)
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(
                ReturnToDialoguePanel
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.AddListener(
                PreviousGuidePage
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.AddListener(
                NextGuidePage
            );
        }
    }

    private void UnregisterButtonEvents()
    {
        if (yesButton != null)
        {
            yesButton.onClick.RemoveListener(
                HandleYesButton
            );
        }

        if (noButton != null)
        {
            noButton.onClick.RemoveListener(
                CloseDialogue
            );
        }

        if (guideButton != null)
        {
            guideButton.onClick.RemoveListener(
                OpenGuidePanel
            );
        }

        UnregisterGuidePageButtons(
            page1BackButton,
            page1LeftButton,
            page1RightButton
        );

        UnregisterGuidePageButtons(
            page2BackButton,
            page2LeftButton,
            page2RightButton
        );

        UnregisterGuidePageButtons(
            page3BackButton,
            page3LeftButton,
            page3RightButton
        );
    }

    private void UnregisterGuidePageButtons(
        Button backButton,
        Button leftButton,
        Button rightButton)
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveListener(
                ReturnToDialoguePanel
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.RemoveListener(
                PreviousGuidePage
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.RemoveListener(
                NextGuidePage
            );
        }
    }

    public void Interact()
    {
        OpenDialogue();
    }

    public void OpenDialogue()
    {
        dialogueIsOpen = true;
        guideIsOpen = false;

        StopGuideSelectionRoutine();

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = false;
        }

        SetObjectActive(guidePanel, false);
        HideAllGuidePages();

        SetObjectActive(dialoguePanel, true);

        RefreshDialogueState();
    }

    private void RefreshDialogueState()
    {
        if (PickupAndPlaceWithEffect.OnionPlaced)
        {
            currentMode = DialogueMode.Completed;

            SetDialogueText(completedText);
            SetMainButtonsVisible(false);
            ClearSelectedButton();

            return;
        }

        if (IsPuzzleActive())
        {
            currentMode = DialogueMode.ResetPuzzle;
            SetDialogueText(resetPuzzleText);
        }
        else
        {
            currentMode = DialogueMode.StartPuzzle;
            SetDialogueText(startPuzzleText);
        }

        SetMainButtonsVisible(true);
        SelectButton(0);
    }

    private bool IsPuzzleActive()
    {
        return
            IsObjectActive(tapAwayObject) ||
            IsObjectActive(tapAwayPuzzleLocationObject) ||
            IsObjectActive(onionObject);
    }

    private void HandleMainDialogueInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseDialogue();
            return;
        }

        if (currentMode == DialogueMode.Completed)
        {
            if (Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                CloseDialogue();
            }

            return;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            SelectPreviousButton();
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.DownArrow))
        {
            SelectNextButton();
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            PressSelectedButton();
        }
    }

    private void HandleGuideInput()
    {
        if (Time.frameCount <= guideOpenedFrame + 1)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToDialoguePanel();
            return;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            PreviousGuidePage();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            NextGuidePage();
        }
    }

    private void HandleYesButton()
    {
        if (currentMode == DialogueMode.StartPuzzle)
        {
            ActivatePuzzle();
        }
        else if (currentMode == DialogueMode.ResetPuzzle)
        {
            ResetPuzzle();
        }

        CloseDialogue();
    }

    private void ActivatePuzzle()
    {
        SetPuzzleObjectsActive(true);
    }

    private void ResetPuzzle()
    {
        SetPuzzleObjectsActive(true);

        RandomMaterialController
            .SelectNewMaterialForNextPuzzle();

        Manager_TapAway.ResetPuzzle();
    }

    private void SetPuzzleObjectsActive(bool active)
    {
        SetObjectActive(tapAwayObject, active);

        SetObjectActive(
            tapAwayPuzzleLocationObject,
            active
        );

        SetObjectActive(onionObject, active);
    }

    public void OpenGuidePanel()
    {
        if (!dialogueIsOpen ||
            currentMode == DialogueMode.Completed)
        {
            return;
        }

        guideIsOpen = true;
        guideOpenedFrame = Time.frameCount;
        currentGuidePageIndex = 0;

        ClearSelectedButton();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, true);

        ShowCurrentGuidePage();

        StopGuideSelectionRoutine();

        guideSelectionRoutine = StartCoroutine(
            SelectGuideButtonNextFrame()
        );
    }

    private IEnumerator SelectGuideButtonNextFrame()
    {
        yield return null;
        yield return null;

        if (guideIsOpen)
        {
            SelectCurrentGuideBackButton();
        }

        guideSelectionRoutine = null;
    }

    public void PreviousGuidePage()
    {
        if (!guideIsOpen)
        {
            return;
        }

        MoveGuidePage(-1);
    }

    public void NextGuidePage()
    {
        if (!guideIsOpen)
        {
            return;
        }

        MoveGuidePage(1);
    }

    private void MoveGuidePage(int direction)
    {
        if (guidePages == null ||
            guidePages.Length == 0)
        {
            return;
        }

        int startIndex = currentGuidePageIndex;

        do
        {
            currentGuidePageIndex += direction;

            if (currentGuidePageIndex < 0)
            {
                currentGuidePageIndex =
                    guidePages.Length - 1;
            }
            else if (
                currentGuidePageIndex >=
                guidePages.Length)
            {
                currentGuidePageIndex = 0;
            }

            if (guidePages[currentGuidePageIndex] != null)
            {
                break;
            }
        }
        while (currentGuidePageIndex != startIndex);

        ShowCurrentGuidePage();
        SelectCurrentGuideBackButton();
    }

    private void ShowCurrentGuidePage()
    {
        if (guidePages == null)
        {
            return;
        }

        for (int i = 0; i < guidePages.Length; i++)
        {
            SetObjectActive(
                guidePages[i],
                i == currentGuidePageIndex
            );
        }
    }

    private void SelectCurrentGuideBackButton()
    {
        if (guideBackButtons == null ||
            currentGuidePageIndex < 0 ||
            currentGuidePageIndex >=
            guideBackButtons.Length)
        {
            return;
        }

        SelectUnityButton(
            guideBackButtons[currentGuidePageIndex]
        );
    }

    private void HideAllGuidePages()
    {
        if (guidePages == null)
        {
            return;
        }

        foreach (GameObject page in guidePages)
        {
            SetObjectActive(page, false);
        }
    }

    public void ReturnToDialoguePanel()
    {
        if (!dialogueIsOpen ||
            !guideIsOpen)
        {
            return;
        }

        if (Time.frameCount <= guideOpenedFrame + 1)
        {
            return;
        }

        guideIsOpen = false;

        StopGuideSelectionRoutine();

        HideAllGuidePages();
        SetObjectActive(guidePanel, false);
        SetObjectActive(dialoguePanel, true);

        RefreshDialogueState();
    }

    public void CloseDialogue()
    {
        dialogueIsOpen = false;
        guideIsOpen = false;

        StopGuideSelectionRoutine();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);

        HideAllGuidePages();
        ClearSelectedButton();

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = true;
        }
    }

    private void HandleOnionPlaced()
    {
        if (!dialogueIsOpen)
        {
            return;
        }

        guideIsOpen = false;

        StopGuideSelectionRoutine();

        HideAllGuidePages();
        SetObjectActive(guidePanel, false);
        SetObjectActive(dialoguePanel, true);

        RefreshDialogueState();
    }

    private void SetMainButtonsVisible(bool visible)
    {
        SetButtonVisible(yesButton, visible);
        SetButtonVisible(noButton, visible);
        SetButtonVisible(guideButton, visible);
    }

    private void SelectPreviousButton()
    {
        selectedButtonIndex--;

        if (selectedButtonIndex < 0)
        {
            selectedButtonIndex =
                selectableButtons.Length - 1;
        }

        SelectButton(selectedButtonIndex);
    }

    private void SelectNextButton()
    {
        selectedButtonIndex++;

        if (selectedButtonIndex >=
            selectableButtons.Length)
        {
            selectedButtonIndex = 0;
        }

        SelectButton(selectedButtonIndex);
    }

    private void SelectButton(int index)
    {
        if (selectableButtons == null ||
            selectableButtons.Length == 0)
        {
            return;
        }

        selectedButtonIndex = Mathf.Clamp(
            index,
            0,
            selectableButtons.Length - 1
        );

        SelectUnityButton(
            selectableButtons[selectedButtonIndex]
        );
    }

    private void SelectUnityButton(Button button)
    {
        if (button == null ||
            !button.gameObject.activeInHierarchy ||
            !button.interactable)
        {
            return;
        }

        button.Select();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                button.gameObject
            );
        }
    }

    private void PressSelectedButton()
    {
        if (selectableButtons == null ||
            selectedButtonIndex < 0 ||
            selectedButtonIndex >= selectableButtons.Length)
        {
            return;
        }

        Button selectedButton =
            selectableButtons[selectedButtonIndex];

        if (selectedButton == null ||
            !selectedButton.gameObject.activeInHierarchy ||
            !selectedButton.interactable)
        {
            return;
        }

        selectedButton.onClick.Invoke();
    }

    private void ClearSelectedButton()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void StopGuideSelectionRoutine()
    {
        if (guideSelectionRoutine == null)
        {
            return;
        }

        StopCoroutine(guideSelectionRoutine);
        guideSelectionRoutine = null;
    }

    private void SetDialogueText(string value)
    {
        if (dialogueText != null)
        {
            dialogueText.text = value;
        }
    }

    private bool IsObjectActive(GameObject target)
    {
        return
            target != null &&
            target.activeInHierarchy;
    }

    private void SetObjectActive(
        GameObject target,
        bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }

    private void SetButtonVisible(
        Button button,
        bool visible)
    {
        if (button != null)
        {
            button.gameObject.SetActive(visible);
        }
    }
}