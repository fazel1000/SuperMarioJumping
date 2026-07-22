using UnityEngine;
using GameCreator.Runtime.Characters;

public class LockPlayerMovementWhileDialogueOpen : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField]
    private GameObject shrekDialoguePanel;

    [SerializeField]
    private GameObject guidePanel;

    [Header("Game Creator Player")]
    [SerializeField]
    private Character playerCharacter;

    private bool movementIsLocked;
    private bool previousControllableState = true;

    private void Update()
    {
        if (playerCharacter == null)
        {
            return;
        }

        bool shouldLock =
            IsPanelOpen(shrekDialoguePanel) ||
            IsPanelOpen(guidePanel);

        if (shouldLock == movementIsLocked)
        {
            return;
        }

        if (shouldLock)
        {
            previousControllableState =
                playerCharacter.Player.IsControllable;

            playerCharacter.Player.IsControllable =
                false;
        }
        else
        {
            playerCharacter.Player.IsControllable =
                previousControllableState;
        }

        movementIsLocked = shouldLock;
    }

    private bool IsPanelOpen(GameObject panel)
    {
        return
            panel != null &&
            panel.activeInHierarchy;
    }

    private void OnDisable()
    {
        if (playerCharacter != null &&
            movementIsLocked)
        {
            playerCharacter.Player.IsControllable =
                previousControllableState;
        }

        movementIsLocked = false;
    }
}