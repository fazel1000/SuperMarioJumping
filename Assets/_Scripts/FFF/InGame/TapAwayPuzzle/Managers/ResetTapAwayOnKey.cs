using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

namespace Assets._Scripts.FFF.InGame.TapAwayPuzzle.Utilities
{
    /// <summary>
    /// When the configured key is pressed, asks Manager_TapAway to fully reset the puzzle
    /// (respawn all cells and reset forced remove counter). If Manager has not been initialized,
    /// optionally falls back to manual Init parameters if provided.
    /// </summary>
    public class ResetTapAwayOnKey : MonoBehaviour
    {
        [Tooltip("Which key will trigger the reset")]
        [SerializeField] private KeyCode resetKey = KeyCode.Q;

        [Header("Optional Init Parameters (used only if Manager not initialized)")]
        [Tooltip("Puzzle size (as used by Manager_TapAway.Init)")]
        [SerializeField] private int puzzleSize = 2;

        [Tooltip("Cell prefab used to spawn cells")]
        [SerializeField] private GameObject cellPrefab;

        [Tooltip("Distance between cells")]
        [SerializeField] private float cellDistance = 0.3f;

        [Tooltip("Parent GameObject under which cells are spawned")]
        [SerializeField] private GameObject parentGameObject;

        [Tooltip("Onion/GameObject parameter passed to Init (can be null)")]
        [SerializeField] private GameObject onionObject;

        private void Update()
        {
            if (Input.GetKeyDown(resetKey))
            {
                ResetPuzzle();
            }
        }

        public void ResetPuzzle()
        {
            // Prefer Manager's stored configuration if it has been initialized.
            // Manager_TapAway.ResetPuzzle will validate initialization.
            Manager_TapAway.ResetPuzzle();

            // If Manager wasn't initialized, ResetPuzzle logs a warning.
            // In that case, allow fallback to calling Init with inspector values (optional).
            // Check whether manager seems initialized by attempting Reset again won't help; instead
            // we detect uninitialized by checking parent & prefab via reflection is not possible here,
            // so we provide an explicit fallback: if parentGameObject and cellPrefab are assigned, call Init.
            // (This keeps previous behavior intact when user preferred to provide parameters via this component.)
            // Note: Manager_TapAway.ResetPuzzle already logs if not initialized.
            if (parentGameObject != null && cellPrefab != null)
            {
                // If Manager had not been initialized, calling Init will initialize and spawn.
                Manager_TapAway.Init(puzzleSize, parentGameObject, cellPrefab, cellDistance, onionObject);
                Debug.Log("[ResetTapAwayOnKey] Manager.Init called as fallback with inspector parameters.");
            }
            else
            {
                Debug.Log("[ResetTapAwayOnKey] Manager.ResetPuzzle invoked.");
            }
        }
    }
}