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

    // Keep the serialized exit-door marker used by the scene, gaze and pursuit systems.
    [SerializeField] private bool closeOnly = false;
    [SerializeField] private float closeAngleY = 90f;
    public bool IsCloseOnly => closeOnly;
    private Quaternion initialOpenRotation;
    private bool closeRequested, openedByGuard;
    internal bool ClosingOrClosed => closeOnly && closeRequested;
    internal bool FullyOpen => closeOnly && !moving && !closeRequested &&
        doorTransform && Quaternion.Angle(doorTransform.localRotation, initialOpenRotation) < .1f;
    internal bool FullyClosed => closeOnly && !moving && closeRequested &&
        doorTransform && Quaternion.Angle(doorTransform.localRotation, CloseTarget()) < .1f;

    // Use the original open leaf axes, not the moving door's current rotation.
    // At the authored lower exit sill, +X across the closed leaf, +Z into the room.
    private Quaternion RoomRotation => doorTransform.parent ?
        doorTransform.parent.rotation * initialOpenRotation : initialOpenRotation;
    internal Vector3 RoomPoint(Vector3 p) => doorTransform.position + RoomRotation * p;
    internal Vector3 RoomLocal(Vector3 point) =>
        Quaternion.Inverse(RoomRotation) * (point - doorTransform.position);

    internal bool OpenForWitness()
    {
        if (!FullyClosed || openedByGuard || CardboardEscapeController.EndingInProgress) return false;
        closeRequested = false;
        openedByGuard = true;
        PlayAndRotate(initialOpenRotation);
        return true;
    }

    internal void EndRoomVisit() => openedByGuard = false;

    private void Update()
    {
        // The escape controller owns E and its prompt for close-only doors.
        if (closeOnly || !allowInteraction || moving || Time.timeScale <= 0f ||
            CardboardEscapeController.InteractConsumed || CardboardEscapeController.EndingInProgress ||
            !Input.GetKeyDown(interactionKey))
            return;

        if (IsHandleFocused(Camera.main))
            Interact();
    }

    internal bool LockedLeaf => doorTransform &&
        (doorTransform.name == "Door Enter (2)" || doorTransform.name == "Door Enter (4)" || doorTransform.name == "Door Enter (5)");

    internal bool ExitHandleFocused(Camera cam)
    {
        return closeOnly && allowInteraction && isActiveAndEnabled && IsHandleFocused(cam);
    }

    private Quaternion CloseTarget()
    {
        Vector3 localAngles = doorTransform.localEulerAngles;
        return Quaternion.Euler(localAngles.x, closeAngleY, localAngles.z);
    }

    internal bool LockedHandleFocused(Camera cam) => LockedLeaf && IsHandleFocused(cam,2f);

    private bool IsHandleFocused(Camera cam,float range=0f)
    {
        if (cam == null || doorTransform == null || !TryGetComponent(out BoxCollider handle) || !handle.enabled)
            return false;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!handle.Raycast(ray, out RaycastHit handleHit, range>0f ? range : interactionDistance))
            return false;

        // The handle overlaps the door leaf. Only other solid objects block use.
        int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
        foreach (RaycastHit hit in Physics.RaycastAll(
            ray, handleHit.distance, mask, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(doorTransform))
                return false;
        }

        return true;
    }

    void Start()
    {
        if (doorTransform == null)
            doorTransform = transform;

        initialOpenRotation = doorTransform.localRotation;
        if (closeOnly && doorTransform.name == "Door Enter (3)")
        {
            // The final door is authored closed. Its room coordinates use the open axes.
            closeAngleY = 90f;
            initialOpenRotation = Quaternion.identity;
            closeRequested = Quaternion.Angle(doorTransform.localRotation, CloseTarget()) <
                             Quaternion.Angle(doorTransform.localRotation, initialOpenRotation);
        }
        closedRotation = doorTransform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0, openAngle, 0);
    }

    public void Interact()
    {
        if (moving || doorTransform == null || LockedLeaf) return;

        Quaternion targetRotation;
        if (closeOnly)
        {
            if (CardboardEscapeController.EndingInProgress) return;
            // Each new close is a fresh opportunity for a pursuing guard to reopen it.
            closeRequested = !closeRequested;
            openedByGuard = false;
            targetRotation = closeRequested ? CloseTarget() : initialOpenRotation;
        }
        else
        {
            isOpen = !isOpen;
            targetRotation = isOpen ? openRotation : closedRotation;
        }

        PlayAndRotate(targetRotation);
    }

    private void PlayAndRotate(Quaternion rotation)
    {
        if (audioSource != null && doorSound != null)
            audioSource.PlayOneShot(doorSound);
        StartCoroutine(RotateDoor(rotation));
    }

    IEnumerator RotateDoor(Quaternion targetRotation)
    {
        moving = true;

        Quaternion startRotation = doorTransform.localRotation;
        float time = 0;

        while (time < duration)
        {
            if(closeOnly && CardboardEscapeController.EndingInProgress)
            {
                moving=false;
                yield break;
            }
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