using System.Collections;
using UnityEngine;

public class TapAwayPuzzleRotator : MonoBehaviour
{
    [SerializeField]
    private Transform puzzleParent;

    [SerializeField]
    private float rotationDuration = 0.5f;

    private bool isRotating = false;

    private void Update()
    {
        if (
            Input.GetKeyDown(KeyCode.R) &&
            !isRotating)
        {
            StartCoroutine(
                RotatePuzzle90()
            );
        }
    }

    private IEnumerator RotatePuzzle90()
    {
        if (puzzleParent == null)
        {
            Debug.LogWarning(
                "TapAwayPuzzleRotator: " +
                "Puzzle Parent is not assigned."
            );

            yield break;
        }

        isRotating = true;

        Quaternion startRotation =
            puzzleParent.rotation;

        Quaternion endRotation =
            startRotation *
            Quaternion.Euler(
                90f,
                0f,
                0f
            );

        float elapsed = 0f;

        while (elapsed < rotationDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed / rotationDuration
                );

            puzzleParent.rotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    progress
                );

            yield return null;
        }

        puzzleParent.rotation =
            endRotation;

        isRotating = false;
    }
}