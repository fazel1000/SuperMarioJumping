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

    private bool dialogueOpen;
    private bool puzzleStarted;

    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;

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
        }

        if (noButton != null)
        {
            noButton.onClick.AddListener(
                OnNoButtonPressed
            );
        }
    }

    private void Update()
    {
        if (dialogueOpen)
        {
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
        dialogueOpen = true;

        previousCursorLockMode =
            Cursor.lockState;

        previousCursorVisible =
            Cursor.visible;

        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible = true;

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

        if (choiceRoutine != null)
        {
            StopCoroutine(choiceRoutine);
        }

        choiceRoutine = StartCoroutine(
            ShowChoiceButtonsAfterDelay()
        );
    }

    private void PlayShrekDialogue()
    {
        if (
            shrekAnimator != null &&
            !string.IsNullOrWhiteSpace(
                talkAnimationTrigger
            ))
        {
            shrekAnimator.ResetTrigger(
                talkAnimationTrigger
            );

            shrekAnimator.SetTrigger(
                talkAnimationTrigger
            );
        }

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

    private IEnumerator ShowChoiceButtonsAfterDelay()
    {
        float delay = choiceButtonsDelay;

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

        SetChoiceButtonsVisible(true);
        choiceRoutine = null;
    }

    private void OnYesButtonPressed()
    {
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

    private void CloseDialogue()
    {
        dialogueOpen = false;

        if (choiceRoutine != null)
        {
            StopCoroutine(choiceRoutine);
            choiceRoutine = null;
        }

        if (shrekAudioSource != null)
        {
            shrekAudioSource.Stop();
        }

        SetChoiceButtonsVisible(false);

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        Cursor.lockState =
            previousCursorLockMode;

        Cursor.visible =
            previousCursorVisible;

        if (gazeInteraction != null)
        {
            gazeInteraction.enabled = true;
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