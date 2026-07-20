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

    [Header("Button Sounds")]
    [Tooltip("Audio Source مخصوص صدای دکمه‌ها")]
    [SerializeField] private AudioSource buttonAudioSource;

    [Tooltip("صدای دکمه Yes")]
    [SerializeField] private AudioClip yesButtonSound;

    [Tooltip("صدای دکمه Guide")]
    [SerializeField] private AudioClip guideButtonSound;

    [Tooltip("صدای مشترک فلش‌های چپ و راست هر سه صفحه")]
    [SerializeField] private AudioClip guideArrowButtonSound;

    [Tooltip("صدای مشترک دکمه No و تمام دکمه‌های Back")]
    [SerializeField] private AudioClip noAndBackButtonSound;

    [Range(0f, 1f)]
    [SerializeField] private float buttonSoundVolume = 1f;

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

    private int selectedMainButtonIndex;
    private int selectedGuideButtonIndex;
    private int currentGuidePageIndex;

    private int inputBlockedUntilFrame = -1;
    private int lastGuideCommandFrame = -1;

    private Button[] mainButtons;
    private GameObject[] guidePages;
    private Button[][] guidePageButtons;

    private Coroutine guideSelectionRoutine;

    private void Awake()
    {
        mainButtons = new Button[]
        {
            noButton,
            guideButton,
            yesButton
        };

        guidePages = new GameObject[]
        {
            guidePage1,
            guidePage2,
            guidePage3
        };

        guidePageButtons = new Button[][]
        {
            new Button[]
            {
                page1BackButton,
                page1LeftButton,
                page1RightButton
            },

            new Button[]
            {
                page2BackButton,
                page2LeftButton,
                page2RightButton
            },

            new Button[]
            {
                page3BackButton,
                page3LeftButton,
                page3RightButton
            }
        };

        if (buttonAudioSource == null)
        {
            buttonAudioSource =
                GetComponent<AudioSource>();
        }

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

        if (IsInputBlocked())
        {
            return;
        }

        if (guideIsOpen)
        {
            HandleGuideInput();
        }
        else
        {
            HandleMainDialogueInput();
        }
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
                HandleNoButton
            );
        }

        if (guideButton != null)
        {
            guideButton.onClick.AddListener(
                OpenGuidePanel
            );
        }

        RegisterGuideButtons(
            page1BackButton,
            page1LeftButton,
            page1RightButton
        );

        RegisterGuideButtons(
            page2BackButton,
            page2LeftButton,
            page2RightButton
        );

        RegisterGuideButtons(
            page3BackButton,
            page3LeftButton,
            page3RightButton
        );
    }

    private void RegisterGuideButtons(
        Button backButton,
        Button leftButton,
        Button rightButton)
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(
                HandleBackButton
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.AddListener(
                HandlePreviousGuidePageButton
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.AddListener(
                HandleNextGuidePageButton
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
                HandleNoButton
            );
        }

        if (guideButton != null)
        {
            guideButton.onClick.RemoveListener(
                OpenGuidePanel
            );
        }

        UnregisterGuideButtons(
            page1BackButton,
            page1LeftButton,
            page1RightButton
        );

        UnregisterGuideButtons(
            page2BackButton,
            page2LeftButton,
            page2RightButton
        );

        UnregisterGuideButtons(
            page3BackButton,
            page3LeftButton,
            page3RightButton
        );
    }

    private void UnregisterGuideButtons(
        Button backButton,
        Button leftButton,
        Button rightButton)
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveListener(
                HandleBackButton
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.RemoveListener(
                HandlePreviousGuidePageButton
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.RemoveListener(
                HandleNextGuidePageButton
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
        BlockInputForFrames(1);

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = false;
        }

        HideAllGuidePages();

        SetObjectActive(guidePanel, false);
        SetObjectActive(dialoguePanel, true);

        BringDialoguePanelToFront();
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

        // Yes در شروع انتخاب شود
        SelectMainButton(2);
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
            Input.GetKeyDown(KeyCode.UpArrow) ||
            Input.GetKeyDown(KeyCode.A))
        {
            SelectPreviousMainButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.DownArrow) ||
            Input.GetKeyDown(KeyCode.D))
        {
            SelectNextMainButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            PressSelectedMainButton();
        }
    }

    private void HandleGuideInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToDialoguePanel();
            return;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow) ||
            Input.GetKeyDown(KeyCode.A))
        {
            SelectPreviousGuideButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.DownArrow) ||
            Input.GetKeyDown(KeyCode.D))
        {
            SelectNextGuideButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ExecuteSelectedGuideButton();
        }
    }

    private void HandleYesButton()
    {
        if (!dialogueIsOpen ||
            guideIsOpen)
        {
            return;
        }

        PlayButtonSound(yesButtonSound);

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

    private void HandleNoButton()
    {
        if (!dialogueIsOpen ||
            guideIsOpen)
        {
            return;
        }

        PlayButtonSound(
            noAndBackButtonSound
        );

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
        SetObjectActive(
            tapAwayObject,
            active
        );

        SetObjectActive(
            tapAwayPuzzleLocationObject,
            active
        );

        SetObjectActive(
            onionObject,
            active
        );
    }

    public void OpenGuidePanel()
    {
        if (!dialogueIsOpen ||
            guideIsOpen ||
            currentMode == DialogueMode.Completed)
        {
            return;
        }

        PlayButtonSound(
            guideButtonSound
        );

        guideIsOpen = true;
        currentGuidePageIndex = 0;

        // Back هنگام ورود انتخاب شود
        selectedGuideButtonIndex = 0;

        BlockInputForFrames(2);
        ClearSelectedButton();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, true);

        BringGuidePanelToFront();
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
            SelectGuideButton(
                selectedGuideButtonIndex
            );
        }

        guideSelectionRoutine = null;
    }

    private void HandlePreviousGuidePageButton()
    {
        if (!guideIsOpen ||
            !TryBeginGuideCommand())
        {
            return;
        }

        PlayButtonSound(
            guideArrowButtonSound
        );

        MoveGuidePage(-1);
    }

    private void HandleNextGuidePageButton()
    {
        if (!guideIsOpen ||
            !TryBeginGuideCommand())
        {
            return;
        }

        PlayButtonSound(
            guideArrowButtonSound
        );

        MoveGuidePage(1);
    }

    private void HandleBackButton()
    {
        if (!dialogueIsOpen ||
            !guideIsOpen ||
            !TryBeginGuideCommand())
        {
            return;
        }

        PlayButtonSound(
            noAndBackButtonSound
        );

        ReturnToDialoguePanelInternal();
    }

    public void PreviousGuidePage()
    {
        if (!guideIsOpen ||
            !TryBeginGuideCommand())
        {
            return;
        }

        MoveGuidePage(-1);
    }

    public void NextGuidePage()
    {
        if (!guideIsOpen ||
            !TryBeginGuideCommand())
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

        ShowCurrentGuidePage();

        // همان فلش در صفحه جدید انتخاب بماند
        SelectGuideButton(
            selectedGuideButtonIndex
        );
    }

    private void ShowCurrentGuidePage()
    {
        if (guidePages == null)
        {
            return;
        }

        for (int i = 0;
             i < guidePages.Length;
             i++)
        {
            SetObjectActive(
                guidePages[i],
                i == currentGuidePageIndex
            );
        }
    }

    private Button[] GetCurrentGuideButtons()
    {
        if (guidePageButtons == null ||
            currentGuidePageIndex < 0 ||
            currentGuidePageIndex >=
            guidePageButtons.Length)
        {
            return null;
        }

        return guidePageButtons[
            currentGuidePageIndex
        ];
    }

    private void SelectPreviousGuideButton()
    {
        MoveGuideButtonSelection(-1);
    }

    private void SelectNextGuideButton()
    {
        MoveGuideButtonSelection(1);
    }

    private void MoveGuideButtonSelection(
        int direction)
    {
        Button[] buttons =
            GetCurrentGuideButtons();

        if (buttons == null ||
            buttons.Length == 0)
        {
            return;
        }

        for (int i = 1;
             i <= buttons.Length;
             i++)
        {
            int index =
                selectedGuideButtonIndex +
                direction * i;

            index =
                (index % buttons.Length +
                 buttons.Length) %
                buttons.Length;

            if (IsButtonUsable(buttons[index]))
            {
                selectedGuideButtonIndex = index;

                SelectUnityButton(
                    buttons[index]
                );

                return;
            }
        }
    }

    private void SelectGuideButton(int index)
    {
        Button[] buttons =
            GetCurrentGuideButtons();

        if (buttons == null ||
            buttons.Length == 0)
        {
            return;
        }

        index =
            (index % buttons.Length +
             buttons.Length) %
            buttons.Length;

        for (int i = 0;
             i < buttons.Length;
             i++)
        {
            int candidateIndex =
                (index + i) %
                buttons.Length;

            if (IsButtonUsable(
                    buttons[candidateIndex]))
            {
                selectedGuideButtonIndex =
                    candidateIndex;

                SelectUnityButton(
                    buttons[candidateIndex]
                );

                return;
            }
        }
    }

    private void ExecuteSelectedGuideButton()
    {
        // 0 = Back
        // 1 = Left Arrow
        // 2 = Right Arrow

        switch (selectedGuideButtonIndex)
        {
            case 0:
                HandleBackButton();
                break;

            case 1:
                HandlePreviousGuidePageButton();
                break;

            case 2:
                HandleNextGuidePageButton();
                break;
        }
    }

    public void ReturnToDialoguePanel()
    {
        if (!dialogueIsOpen ||
            !guideIsOpen ||
            !TryBeginGuideCommand())
        {
            return;
        }

        ReturnToDialoguePanelInternal();
    }

    private void ReturnToDialoguePanelInternal()
    {
        guideIsOpen = false;

        StopGuideSelectionRoutine();
        ClearSelectedButton();
        HideAllGuidePages();

        SetObjectActive(guidePanel, false);
        SetObjectActive(dialoguePanel, true);

        BringDialoguePanelToFront();
        RefreshDialogueState();

        BlockInputForFrames(2);
    }

    public void CloseDialogue()
    {
        if (!dialogueIsOpen)
        {
            return;
        }

        dialogueIsOpen = false;
        guideIsOpen = false;

        StopGuideSelectionRoutine();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);

        HideAllGuidePages();
        ClearSelectedButton();

        BlockInputForFrames(1);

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
        ClearSelectedButton();
        HideAllGuidePages();

        SetObjectActive(guidePanel, false);
        SetObjectActive(dialoguePanel, true);

        BringDialoguePanelToFront();
        RefreshDialogueState();

        BlockInputForFrames(2);
    }

    private void SetMainButtonsVisible(bool visible)
    {
        SetButtonVisible(yesButton, visible);
        SetButtonVisible(noButton, visible);
        SetButtonVisible(guideButton, visible);
    }

    private void SelectPreviousMainButton()
    {
        MoveMainButtonSelection(-1);
    }

    private void SelectNextMainButton()
    {
        MoveMainButtonSelection(1);
    }

    private void MoveMainButtonSelection(
        int direction)
    {
        if (mainButtons == null ||
            mainButtons.Length == 0)
        {
            return;
        }

        selectedMainButtonIndex += direction;

        if (selectedMainButtonIndex < 0)
        {
            selectedMainButtonIndex =
                mainButtons.Length - 1;
        }
        else if (
            selectedMainButtonIndex >=
            mainButtons.Length)
        {
            selectedMainButtonIndex = 0;
        }

        SelectMainButton(
            selectedMainButtonIndex
        );
    }

    private void SelectMainButton(int index)
    {
        if (mainButtons == null ||
            mainButtons.Length == 0)
        {
            return;
        }

        selectedMainButtonIndex =
            Mathf.Clamp(
                index,
                0,
                mainButtons.Length - 1
            );

        SelectUnityButton(
            mainButtons[selectedMainButtonIndex]
        );
    }

    private void PressSelectedMainButton()
    {
        switch (selectedMainButtonIndex)
        {
            case 0:
                HandleNoButton();
                break;

            case 1:
                OpenGuidePanel();
                break;

            case 2:
                HandleYesButton();
                break;
        }
    }

    private void PlayButtonSound(
        AudioClip sound)
    {
        if (buttonAudioSource == null ||
            sound == null)
        {
            return;
        }

        buttonAudioSource.PlayOneShot(
            sound,
            buttonSoundVolume
        );
    }

    private bool TryBeginGuideCommand()
    {
        if (lastGuideCommandFrame ==
            Time.frameCount)
        {
            return false;
        }

        lastGuideCommandFrame =
            Time.frameCount;

        return true;
    }

    private void BlockInputForFrames(
        int frameCount)
    {
        inputBlockedUntilFrame =
            Mathf.Max(
                inputBlockedUntilFrame,
                Time.frameCount +
                Mathf.Max(0, frameCount)
            );
    }

    private bool IsInputBlocked()
    {
        return
            Time.frameCount <=
            inputBlockedUntilFrame;
    }

    private void BringDialoguePanelToFront()
    {
        if (dialoguePanel != null)
        {
            dialoguePanel.transform
                .SetAsLastSibling();
        }
    }

    private void BringGuidePanelToFront()
    {
        if (guidePanel != null)
        {
            guidePanel.transform
                .SetAsLastSibling();
        }
    }

    private bool IsButtonUsable(
        Button button)
    {
        return
            button != null &&
            button.gameObject.activeInHierarchy &&
            button.interactable;
    }

    private void SelectUnityButton(
        Button button)
    {
        if (!IsButtonUsable(button))
        {
            return;
        }

        button.Select();

        if (EventSystem.current != null)
        {
            EventSystem.current
                .SetSelectedGameObject(
                    button.gameObject
                );
        }
    }

    private void ClearSelectedButton()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current
                .SetSelectedGameObject(null);
        }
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

    private void StopGuideSelectionRoutine()
    {
        if (guideSelectionRoutine == null)
        {
            return;
        }

        StopCoroutine(
            guideSelectionRoutine
        );

        guideSelectionRoutine = null;
    }

    private void SetDialogueText(
        string value)
    {
        if (dialogueText != null)
        {
            dialogueText.text = value;
        }
    }

    private bool IsObjectActive(
        GameObject target)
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