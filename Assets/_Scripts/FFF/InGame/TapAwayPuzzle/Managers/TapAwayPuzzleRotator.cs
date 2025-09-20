using System.Collections;
using UnityEngine;

public class TapAwayPuzzleRotator : MonoBehaviour
{
    [SerializeField] private Transform puzzleParent; // _parent که تمام سلول‌ها به آن وصل هستند
    [SerializeField] private float rotationDuration = 0.5f; // مدت زمان چرخش
    private bool isRotating = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T) && !isRotating)
        {
            StartCoroutine(RotatePuzzle90());
        }
    }

    private IEnumerator RotatePuzzle90()
    {
        isRotating = true;

        Quaternion startRotation = puzzleParent.rotation;
        Quaternion endRotation = startRotation * Quaternion.Euler(90f, 0f, 0f); // ۹۰ درجه حول محور X
        float elapsed = 0f;

        while (elapsed < rotationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rotationDuration);
            puzzleParent.rotation = Quaternion.Slerp(startRotation, endRotation, t);
            yield return null;
        }

        puzzleParent.rotation = endRotation;
        isRotating = false;
    }
}