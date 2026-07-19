using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

public class ShrekPuzzleDialogue : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField]
    private Transform raycastOrigin;

    [Min(0.1f)]
    [SerializeField]
    private float interactionDistance = 3.5f;

    [SerializeField]
    private string shrekLayerName = "ShrekInteractable";

    [SerializeField]
    private KeyCode interactionKey = KeyCode.E;

    [Header("Dialogue UI")]
    [SerializeField]
    private GameObject dialoguePanel;

    [SerializeField]
    private TextMeshProUGUI dialogueText;

    [SerializeField]
    private Button yesButton;

    [SerializeField]
    private Button noButton;

    [Min(0f)]
    [SerializeField]
    private float choiceButtonsDelay = 2f;

    [TextArea(2, 5)]
    [SerializeField]
    private string firstDialogueText =
        "To escape this room, you must solve a puzzle.\n" +
        "Should I set it up for you?";

    [TextArea(2, 5)]
    [SerializeField]
    private string resetDialogueText =
        "Do you want me to rebuild the puzzle from the beginning?";

    [TextArea(2, 5)]
    [SerializeField]
    private string completedDialogueText =
        "You solved the puzzle.\n" +
        "The way out is now open.";

    [Min(0.5f)]
    [SerializeField]
    private float completedDialogueDuration = 4f;

    [Header("Keyboard Choice Navigation")]
    [Tooltip("رنگ گزینه انتخاب‌شده")]
    [SerializeField]
    private Color selectedChoiceColor =
        new Color(0.25f, 0.85f, 0.25f, 1f);

    [Tooltip("رنگ گزینه انتخاب‌نشده")]
    [SerializeField]
    private Color unselectedChoiceColor =
        Color.white;

    [Header("Puzzle Objects")]
    [SerializeField]
    private GameObject tapAwayPuzzle;

    [SerializeField]
    private GameObject tapAwayPuzzleLocation;

    [SerializeField]
    private GameObject onion;

    [Tooltip("PickupAndPlaceWithEffect component on the Onion")]
    [SerializeField]
    private PickupAndPlaceWithEffect onionController;

    [Header("Shrek Animation")]
    [SerializeField]
    private Animator shrekAnimator;

    [SerializeField]
    private string talkAnimationTrigger = "";

    [Header("Shrek Voice")]
    [SerializeField]
    private AudioSource shrekAudioSource;

    [SerializeField]
    private AudioClip dialogueAudioClip;

    [Header("Other")]
    [Tooltip("GazeInteraction component on the Main Camera")]
    [SerializeField]
    private Behaviour gazeInteraction;

    private Coroutine choiceRoutine;
    private Coroutine completedDialogueRoutine;

    private bool dialogueOpen;
    private bool puzzleStarted;
    private bool showingCompletedDialogue;
    private bool choiceButtonsAvailable;

    private int selectedChoiceIndex;

    private void Awake()
    {
        if (raycastOrigin == null)
        {
            raycastOrigin = transform;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (tapAwayPuzzle != null)
        {
            tapAwayPuzzle.SetActive(false);
        }

        if (tapAwayPuzzleLocation != null)
        {
            tapAwayPuzzleLocation.SetActive(false);
        }

        if (onion != null)
        {
            onion.SetActive(false);
        }

        if (yesButton != null)
        {
            yesButton.onClick.AddListener(
                OnYesButtonPressed
            );

            yesButton.transition =
                Selectable.Transition.None;
        }

        if (noButton != null)
        {
            noButton.onClick.AddListener(
                OnNoButtonPressed
            );

            noButton.transition =
                Selectable.Transition.None;
        }

        SetChoiceButtonsVisible(false);
    }

    private void OnEnable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced +=
            HandleOnionPlaced;

        PickupAndPlaceWithEffect.OnOnionReset +=
            HandleOnionReset;
    }

    private void OnDisable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced -=
            HandleOnionPlaced;

        PickupAndPlaceWithEffect.OnOnionReset -=
            HandleOnionReset;

        StopAllDialogueCoroutines();
    }

    private void Update()
    {
        if (dialogueOpen)
        {
            HandleDialogueInput();
            return;
        }

        if (!Input.GetKeyDown(interactionKey))
        {
            return;
        }

        if (IsLookingAtShrek())
        {
            OpenDialogue();
        }
    }

    private void HandleDialogueInput()
    {
        if (showingCompletedDialogue)
        {
            if (Input.GetKeyDown(interactionKey))
            {
                CloseDialogue();
            }

            return;
        }

        if (!choiceButtonsAvailable)
        {
            return;
        }

        if (
            Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            selectedChoiceIndex =
                selectedChoiceIndex == 0 ? 1 : 0;

            UpdateChoiceVisuals();
        }

        if (
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            SubmitSelectedChoice();
        }
    }

    private void SubmitSelectedChoice()
    {
        if (!choiceButtonsAvailable)
        {
            return;
        }

        choiceButtonsAvailable = false;

        if (selectedChoiceIndex == 0)
        {
            OnYesButtonPressed();
        }
        else
        {
            OnNoButtonPressed();
        }
    }

    private bool IsLookingAtShrek()
    {
        if (raycastOrigin == null)
        {
            return false;
        }

        Ray ray = new Ray(
            raycastOrigin.position,
            raycastOrigin.forward
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactionDistance))
        {
            return false;
        }

        string hitLayerName =
            LayerMask.LayerToName(
                hit.collider.gameObject.layer
            );

        return hitLayerName == shrekLayerName;
    }

    private void OpenDialogue()
    {
        if (PickupAndPlaceWithEffect.OnionPlaced)
        {
            OpenCompletedDialogue();
            return;
        }

        OpenPuzzleChoiceDialogue();
    }

    private void OpenPuzzleChoiceDialogue()
    {
        dialogueOpen = true;
        showingCompletedDialogue = false;
        choiceButtonsAvailable = false;

        /*
         * Cursor عمداً تغییر نمی‌کند.
         * بنابراین دوربین همچنان با موس می‌چرخد.
         */

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = false;
        }

        if (dialogueText != null)
        {
            dialogueText.text =
                puzzleStarted
                    ? resetDialogueText
                    : firstDialogueText;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
        }

        SetChoiceButtonsVisible(false);
        PlayShrekDialogue();

        StopAllDialogueCoroutines();

        choiceRoutine = StartCoroutine(
            ShowChoiceButtonsAfterDelay()
        );
    }

    private void OpenCompletedDialogue()
    {
        dialogueOpen = true;
        showingCompletedDialogue = true;
        choiceButtonsAvailable = false;

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = false;
        }

        if (dialogueText != null)
        {
            dialogueText.text =
                completedDialogueText;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
        }

        SetChoiceButtonsVisible(false);
        SetChoiceButtonsInteractable(false);

        PlayShrekAnimation();

        StopAllDialogueCoroutines();

        completedDialogueRoutine = StartCoroutine(
            CloseCompletedDialogueAfterDelay()
        );
    }

    private void PlayShrekDialogue()
    {
        PlayShrekAnimation();

        if (
            shrekAudioSource != null &&
            dialogueAudioClip != null)
        {
            shrekAudioSource.Stop();

            shrekAudioSource.clip =
                dialogueAudioClip;

            shrekAudioSource.Play();
        }
    }

    private void PlayShrekAnimation()
    {
        if (
            shrekAnimator == null ||
            string.IsNullOrWhiteSpace(
                talkAnimationTrigger
            ))
        {
            return;
        }

        shrekAnimator.ResetTrigger(
            talkAnimationTrigger
        );

        shrekAnimator.SetTrigger(
            talkAnimationTrigger
        );
    }

    private IEnumerator ShowChoiceButtonsAfterDelay()
    {
        float delay =
            choiceButtonsDelay;

        if (dialogueAudioClip != null)
        {
            delay = Mathf.Max(
                delay,
                dialogueAudioClip.length
            );
        }

        yield return new WaitForSecondsRealtime(
            delay
        );

        if (
            PickupAndPlaceWithEffect.OnionPlaced ||
            !dialogueOpen ||
            showingCompletedDialogue)
        {
            choiceRoutine = null;
            yield break;
        }

        selectedChoiceIndex = 0;
        choiceButtonsAvailable = true;

        SetChoiceButtonsInteractable(true);
        SetChoiceButtonsVisible(true);
        UpdateChoiceVisuals();

        choiceRoutine = null;
    }

    private IEnumerator CloseCompletedDialogueAfterDelay()
    {
        yield return new WaitForSecondsRealtime(
            completedDialogueDuration
        );

        completedDialogueRoutine = null;

        if (
            dialogueOpen &&
            showingCompletedDialogue)
        {
            CloseDialogue();
        }
    }

    private void UpdateChoiceVisuals()
    {
        if (
            yesButton != null &&
            yesButton.targetGraphic != null)
        {
            yesButton.targetGraphic.color =
                selectedChoiceIndex == 0
                    ? selectedChoiceColor
                    : unselectedChoiceColor;
        }

        if (
            noButton != null &&
            noButton.targetGraphic != null)
        {
            noButton.targetGraphic.color =
                selectedChoiceIndex == 1
                    ? selectedChoiceColor
                    : unselectedChoiceColor;
        }
    }

    private void OnYesButtonPressed()
    {
        if (
            showingCompletedDialogue ||
            PickupAndPlaceWithEffect.OnionPlaced)
        {
            return;
        }

        choiceButtonsAvailable = false;

        if (puzzleStarted)
        {
            ResetPuzzle();
        }
        else
        {
            StartPuzzle();
        }

        CloseDialogue();
    }

    private void OnNoButtonPressed()
    {
        if (
            showingCompletedDialogue ||
            PickupAndPlaceWithEffect.OnionPlaced)
        {
            return;
        }

        choiceButtonsAvailable = false;
        CloseDialogue();
    }

    private void StartPuzzle()
    {
        if (tapAwayPuzzleLocation != null)
        {
            tapAwayPuzzleLocation.SetActive(true);
        }

        if (onion != null)
        {
            onion.SetActive(true);
        }

        if (tapAwayPuzzle != null)
        {
            tapAwayPuzzle.SetActive(true);
        }

        puzzleStarted = true;
    }

    private void ResetPuzzle()
    {
        if (tapAwayPuzzleLocation != null)
        {
            tapAwayPuzzleLocation.SetActive(true);
        }

        if (onion != null)
        {
            onion.SetActive(true);
        }

        if (tapAwayPuzzle != null)
        {
            tapAwayPuzzle.SetActive(true);
        }

        if (onionController != null)
        {
            onionController.ResetOnion();
        }
        else
        {
            Debug.LogWarning(
                "ShrekPuzzleDialogue: " +
                "Onion Controller is not assigned."
            );
        }

        RandomMaterialController
            .SelectNewMaterialForNextPuzzle();

        Manager_TapAway.ResetPuzzle();

        Debug.Log(
            "TapAway puzzle reset with a new random material."
        );
    }

    private void HandleOnionPlaced()
    {
        choiceButtonsAvailable = false;

        SetChoiceButtonsVisible(false);
        SetChoiceButtonsInteractable(false);

        if (
            dialogueOpen &&
            !showingCompletedDialogue)
        {
            CloseDialogue();
        }
    }

    private void HandleOnionReset()
    {
        showingCompletedDialogue = false;
        SetChoiceButtonsInteractable(true);
    }

    private void CloseDialogue()
    {
        dialogueOpen = false;
        showingCompletedDialogue = false;
        choiceButtonsAvailable = false;

        StopAllDialogueCoroutines();

        if (shrekAudioSource != null)
        {
            shrekAudioSource.Stop();
        }

        SetChoiceButtonsVisible(false);

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = true;
        }
    }

    private void StopAllDialogueCoroutines()
    {
        if (choiceRoutine != null)
        {
            StopCoroutine(choiceRoutine);
            choiceRoutine = null;
        }

        if (completedDialogueRoutine != null)
        {
            StopCoroutine(completedDialogueRoutine);
            completedDialogueRoutine = null;
        }
    }

    private void SetChoiceButtonsVisible(
        bool visible)
    {
        if (yesButton != null)
        {
            yesButton.gameObject.SetActive(
                visible
            );
        }

        if (noButton != null)
        {
            noButton.gameObject.SetActive(
                visible
            );
        }
    }

    private void SetChoiceButtonsInteractable(
        bool interactable)
    {
        if (yesButton != null)
        {
            yesButton.interactable =
                interactable;
        }

        if (noButton != null)
        {
            noButton.interactable =
                interactable;
        }
    }

    private void OnDestroy()
    {
        if (yesButton != null)
        {
            yesButton.onClick.RemoveListener(
                OnYesButtonPressed
            );
        }

        if (noButton != null)
        {
            noButton.onClick.RemoveListener(
                OnNoButtonPressed
            );
        }
    }
}