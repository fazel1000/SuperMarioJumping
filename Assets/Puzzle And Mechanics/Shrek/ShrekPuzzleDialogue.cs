using System.Collections;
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

    [Tooltip("کامپوننت Image پنل اصلی که Sprite آن تغییر می‌کند")]
    [SerializeField] private Image dialoguePanelImage;

    [Header("Dialogue Sprites")]
    [Tooltip("عکس پنل در حالت شروع پازل")]
    [SerializeField] private Sprite startPuzzleSprite;

    [Tooltip("عکس پنل وقتی پازل فعال است ولی پیاز هنوز داخل اسلات قرار نگرفته")]
    [SerializeField] private Sprite resetPuzzleSprite;

    [Header("After Onion Slot Panel")]
    [Tooltip("پنلی که بعد از قرارگرفتن پیاز داخل اسلات نمایش داده می‌شود")]
    [SerializeField] private GameObject afterOnionSlotPanel;

    [Tooltip("دکمه Back داخل After Onion Slot Panel")]
    [SerializeField] private Button afterOnionSlotBackButton;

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
    [Tooltip("Audio Source مشترک برای صدای دکمه‌ها")]
    [SerializeField] private AudioSource buttonAudioSource;

    [Tooltip("صدای دکمه Yes")]
    [SerializeField] private AudioClip yesButtonSound;

    [Tooltip("صدای دکمه Guide")]
    [SerializeField] private AudioClip guideButtonSound;

    [Tooltip("صدای فلش‌های چپ و راست Guide")]
    [SerializeField] private AudioClip guideArrowButtonSound;

    [Tooltip("صدای دکمه‌های No و Back")]
    [SerializeField] private AudioClip noAndBackButtonSound;

    [Range(0f, 1f)]
    [SerializeField] private float buttonSoundVolume = 1f;

    private DialogueMode currentMode;

    private bool dialogueIsOpen;
    private bool guideIsOpen;
    private bool afterOnionSlotIsOpen;

    private int selectedMainButtonIndex;
    private int selectedGuideButtonIndex;
    private int currentGuidePageIndex;
    private int guideOpenedFrame = -1;
    private int blockYesUntilFrame = -1;

    private Button[] mainButtons;
    private GameObject[] guidePages;
    private Button[][] guidePageButtons;

    private Coroutine guideSelectionRoutine;

    private void Start()
    {
        if (Keyboard.Restoring == null || gameObject.scene.name != "Shrek Play Room") return;
        SetObjectActive(tapAwayObject, false);
        SetObjectActive(tapAwayPuzzleLocationObject, false);
        SetObjectActive(onionObject, true);
        var pickup = onionObject.GetComponent<PickupAndPlaceWithEffect>();
        if (pickup && pickup.slotPoint)
        {
            var onion = onionObject.transform;
            onion.SetPositionAndRotation(pickup.slotPoint.position, pickup.slotPoint.rotation);
            onion.SetParent(pickup.slotPoint, true);
            if (onion.TryGetComponent<Rigidbody>(out var body)) body.isKinematic = true;
            pickup.enabled = false;
        }
        PickupAndPlaceWithEffect.OnionPlaced = true;
        PickupAndPlaceWithEffect.OnOnionPlaced?.Invoke();
    }

    private void Awake()
    {
        // ترتیب واقعی دکمه‌های پنل اصلی:
        // No → Guide → Yes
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

        // ترتیب واقعی دکمه‌های هر صفحه:
        // Back → Left Arrow → Right Arrow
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

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);
        SetObjectActive(afterOnionSlotPanel, false);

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

        if (afterOnionSlotIsOpen)
        {
            HandleAfterOnionSlotInput();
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
                HandleGuideButton
            );
        }

        if (afterOnionSlotBackButton != null)
        {
            afterOnionSlotBackButton.onClick.AddListener(
                HandleAfterOnionSlotBackButton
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
                HandleGuideBackButton
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.AddListener(
                HandleGuideLeftButton
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.AddListener(
                HandleGuideRightButton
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
                HandleGuideButton
            );
        }

        if (afterOnionSlotBackButton != null)
        {
            afterOnionSlotBackButton.onClick.RemoveListener(
                HandleAfterOnionSlotBackButton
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
                HandleGuideBackButton
            );
        }

        if (leftButton != null)
        {
            leftButton.onClick.RemoveListener(
                HandleGuideLeftButton
            );
        }

        if (rightButton != null)
        {
            rightButton.onClick.RemoveListener(
                HandleGuideRightButton
            );
        }
    }

    public void Interact()
    {
        OpenDialogue();
    }

    public void OpenDialogue()
    {
        // Check only on interaction. Keep the initial puzzle dialogue available.
        foreach (var pursuit in FindObjectsByType<ShrekChaseTrigger>(FindObjectsSortMode.None))
            if (pursuit.gameObject.scene == gameObject.scene && pursuit.IsChasing)
                return;

        dialogueIsOpen = true;
        guideIsOpen = false;
        afterOnionSlotIsOpen = false;

        StopGuideSelectionRoutine();

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = false;
        }

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);
        SetObjectActive(afterOnionSlotPanel, false);

        HideAllGuidePages();

        RefreshDialogueState();
    }

    private void RefreshDialogueState()
    {
        if (PickupAndPlaceWithEffect.OnionPlaced)
        {
            currentMode = DialogueMode.Completed;
            OpenAfterOnionSlotPanel();
            return;
        }

        afterOnionSlotIsOpen = false;

        SetObjectActive(afterOnionSlotPanel, false);
        SetObjectActive(dialoguePanel, true);

        if (IsPuzzleActive())
        {
            currentMode = DialogueMode.ResetPuzzle;
            SetDialogueSprite(resetPuzzleSprite);
        }
        else
        {
            currentMode = DialogueMode.StartPuzzle;
            SetDialogueSprite(startPuzzleSprite);
        }

        SetMainButtonsVisible(true);

        // Yes در شروع انتخاب می‌شود.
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

        if (Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            SelectPreviousMainButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.DownArrow))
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

    private void HandleAfterOnionSlotInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseAfterOnionSlotPanel();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            HandleAfterOnionSlotBackButton();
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

        if (Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            SelectPreviousGuideButton();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.DownArrow))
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

    private void HandleNoButton()
    {
        PlayButtonSound(noAndBackButtonSound);
        CloseDialogue();
    }

    private void HandleGuideButton()
    {
        blockYesUntilFrame = Time.frameCount + 2;

        PlayButtonSound(guideButtonSound);
        OpenGuidePanel();
    }

    private void HandleAfterOnionSlotBackButton()
    {
        PlayButtonSound(noAndBackButtonSound);
        CloseAfterOnionSlotPanel();
    }

    private void HandleGuideBackButton()
    {
        blockYesUntilFrame = Time.frameCount + 2;

        PlayButtonSound(noAndBackButtonSound);
        ReturnToDialoguePanel();
    }

    private void HandleGuideLeftButton()
    {
        PlayButtonSound(guideArrowButtonSound);
        PreviousGuidePage();
    }

    private void HandleGuideRightButton()
    {
        PlayButtonSound(guideArrowButtonSound);
        NextGuidePage();
    }

    private void HandleYesButton()
    {
        if (Time.frameCount <= blockYesUntilFrame)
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

    private void OpenAfterOnionSlotPanel()
    {
        guideIsOpen = false;
        afterOnionSlotIsOpen = true;

        StopGuideSelectionRoutine();
        HideAllGuidePages();
        ClearSelectedButton();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);
        SetObjectActive(afterOnionSlotPanel, true);

        if (afterOnionSlotBackButton != null)
        {
            SelectUnityButton(
                afterOnionSlotBackButton
            );
        }
    }

    public void CloseAfterOnionSlotPanel()
    {
        CloseDialogue();
    }

    public void OpenGuidePanel()
    {
        if (!dialogueIsOpen ||
            currentMode == DialogueMode.Completed)
        {
            return;
        }

        guideIsOpen = true;
        afterOnionSlotIsOpen = false;
        guideOpenedFrame = Time.frameCount;

        currentGuidePageIndex = 0;

        // Back هنگام ورود انتخاب می‌شود.
        selectedGuideButtonIndex = 0;

        ClearSelectedButton();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(afterOnionSlotPanel, false);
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
            SelectGuideButton(
                selectedGuideButtonIndex
            );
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

        // پس از تغییر صفحه، همان فلشی که اجرا شد
        // در صفحه جدید هم انتخاب می‌ماند.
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
        // ترتیب دکمه‌ها:
        // 0 = Back
        // 1 = Left Arrow
        // 2 = Right Arrow

        switch (selectedGuideButtonIndex)
        {
            case 0:
                HandleGuideBackButton();
                break;

            case 1:
                HandleGuideLeftButton();
                break;

            case 2:
                HandleGuideRightButton();
                break;
        }
    }

    public void ReturnToDialoguePanel()
    {
        if (!dialogueIsOpen ||
            !guideIsOpen)
        {
            return;
        }

        if (Time.frameCount <=
            guideOpenedFrame + 1)
        {
            return;
        }

        guideIsOpen = false;
        afterOnionSlotIsOpen = false;

        StopGuideSelectionRoutine();
        HideAllGuidePages();
        ClearSelectedButton();

        SetObjectActive(guidePanel, false);
        SetObjectActive(afterOnionSlotPanel, false);
        SetObjectActive(dialoguePanel, true);

        if (currentMode == DialogueMode.StartPuzzle)
        {
            SetDialogueSprite(startPuzzleSprite);
        }
        else if (currentMode == DialogueMode.ResetPuzzle)
        {
            SetDialogueSprite(resetPuzzleSprite);
        }

        SelectMainButton(2);
    }

    public void CloseDialogue()
    {
        dialogueIsOpen = false;
        guideIsOpen = false;
        afterOnionSlotIsOpen = false;

        StopGuideSelectionRoutine();

        SetObjectActive(dialoguePanel, false);
        SetObjectActive(guidePanel, false);
        SetObjectActive(afterOnionSlotPanel, false);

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

        currentMode = DialogueMode.Completed;
        OpenAfterOnionSlotPanel();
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
                HandleGuideButton();
                break;

            case 2:
                HandleYesButton();
                break;
        }
    }

    private bool IsButtonUsable(Button button)
    {
        return
            button != null &&
            button.gameObject.activeInHierarchy &&
            button.interactable;
    }

    private void SelectUnityButton(Button button)
    {
        if (!IsButtonUsable(button))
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

    private void PlayButtonSound(AudioClip clip)
    {
        if (buttonAudioSource == null ||
            clip == null)
        {
            return;
        }

        buttonAudioSource.PlayOneShot(
            clip,
            buttonSoundVolume
        );
    }

    private void SetDialogueSprite(Sprite sprite)
    {
        if (dialoguePanelImage != null &&
            sprite != null)
        {
            dialoguePanelImage.sprite = sprite;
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