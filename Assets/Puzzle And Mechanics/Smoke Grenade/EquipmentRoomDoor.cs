using UnityEngine;
using System.Collections;

public class EquipmentRoomDoor : MonoBehaviour
{
    [Header("Door")]
    public Transform doorTransform;

    [Header("Rotation")]
    public float openAngle = -90f;
    public float duration = 4f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip doorSound;

    private bool isOpen = false;
    private bool moving = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    void Start()
    {
        if (doorTransform == null)
            doorTransform = transform;

        closedRotation = doorTransform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0, openAngle, 0);
    }

    public void Interact()
    {
        if (moving) return;

        isOpen = !isOpen;

        if (audioSource != null && doorSound != null)
            audioSource.PlayOneShot(doorSound);

        StartCoroutine(RotateDoor(
            isOpen ? openRotation : closedRotation
        ));
    }

    IEnumerator RotateDoor(Quaternion targetRotation)
    {
        moving = true;

        Quaternion startRotation = doorTransform.localRotation;
        float time = 0;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = time / duration;
            t = Mathf.SmoothStep(0, 1, t);

            doorTransform.localRotation =
                Quaternion.Lerp(startRotation, targetRotation, t);

            yield return null;
        }

        doorTransform.localRotation = targetRotation;
        moving = false;
    }
}