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

    [Header("Handle interaction")]
    [SerializeField] private bool allowInteraction = false;
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private KeyCode interactionKey = KeyCode.E;

    private void Update()
    {
        if (!allowInteraction || moving || Time.timeScale <= 0f ||
            !Input.GetKeyDown(interactionKey))
            return;

        Camera cam = Camera.main;
        if (cam == null || !TryGetComponent(out BoxCollider handle) || !handle.enabled)
            return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!handle.Raycast(ray, out RaycastHit handleHit, interactionDistance))
            return;

        // The handle overlaps the door leaf. Only other solid objects block use.
        int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
        foreach (RaycastHit hit in Physics.RaycastAll(
            ray, handleHit.distance, mask, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(doorTransform))
                return;
        }

        Interact();
    }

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