using System;
using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers;

public class PickupAndPlaceWithEffect : MonoBehaviour
{
    [Header("Raycast Settings")]
    public float rayDistance = 3f;
    public LayerMask pickupLayer;

    [Header("Pickup Settings")]
    public Transform holdPoint;
    public float moveSpeed = 8f;
    public float rotateSpeed = 8f;
    public float holdDistance = 1.5f;

    [Header("Slot Settings")]
    public GameObject slotObject;
    public Transform slotPoint;

    [Header("Effects")]
    public AudioSource placeSound;
    public ParticleSystem placeEffect;

    [Header("Onion Settings")]
    public string onionTag = "Onion";

    public static bool OnionPlaced = false;

    public static Action OnOnionPlaced;
    public static Action OnOnionReset;

    private Transform heldObject;

    private bool isHolding;
    private bool isPlacing;

    private Transform initialParent;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 initialLocalScale;

    private Rigidbody onionRigidbody;
    private bool initialIsKinematic;

    private void Awake()
    {
        initialParent = transform.parent;
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        initialLocalScale = transform.localScale;

        onionRigidbody = GetComponent<Rigidbody>();

        if (onionRigidbody != null)
        {
            initialIsKinematic =
                onionRigidbody.isKinematic;
        }

        OnionPlaced = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (!isHolding)
            {
                TryPickup();
            }
            else
            {
                TryPlaceOrDrop();
            }
        }

        if (
            isHolding &&
            heldObject != null &&
            !isPlacing)
        {
            MoveHeldObject();
        }

        if (
            isPlacing &&
            heldObject != null &&
            slotPoint != null)
        {
            MoveToSlot();
        }
    }

    private void TryPickup()
    {
        if (Camera.main == null)
        {
            return;
        }

        Ray ray = new Ray(
            Camera.main.transform.position,
            Camera.main.transform.forward
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                rayDistance,
                pickupLayer))
        {
            return;
        }

        if (hit.collider.gameObject == gameObject)
        {
            if (!Manager_TapAway.CanPickOnion)
            {
                Debug.Log(
                    "You can't pick up the onion " +
                    "until all cells are removed."
                );

                return;
            }
        }

        heldObject = hit.collider.transform;

        if (heldObject.TryGetComponent(
                out Rigidbody heldRigidbody))
        {
            heldRigidbody.isKinematic = true;
        }

        isHolding = true;
    }

    private void TryPlaceOrDrop()
    {
        if (
            slotObject == null ||
            slotPoint == null)
        {
            Debug.LogWarning(
                "Slot object or slot point " +
                "is not assigned!"
            );

            DropObject();
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            slotObject.transform.position
        );

        if (distance < 2f)
        {
            isPlacing = true;
        }
        else
        {
            DropObject();
        }
    }

    private void MoveHeldObject()
    {
        if (holdPoint == null)
        {
            return;
        }

        Vector3 targetPosition =
            holdPoint.position +
            holdPoint.forward * holdDistance;

        heldObject.position = Vector3.Lerp(
            heldObject.position,
            targetPosition,
            Time.deltaTime * moveSpeed
        );

        Quaternion targetRotation =
            Quaternion.LookRotation(
                -holdPoint.forward
            );

        heldObject.rotation = Quaternion.Slerp(
            heldObject.rotation,
            targetRotation,
            Time.deltaTime * rotateSpeed
        );
    }

    private void MoveToSlot()
    {
        heldObject.position = Vector3.Lerp(
            heldObject.position,
            slotPoint.position,
            Time.deltaTime * moveSpeed
        );

        heldObject.rotation = Quaternion.Slerp(
            heldObject.rotation,
            slotPoint.rotation,
            Time.deltaTime * rotateSpeed
        );

        float distance = Vector3.Distance(
            heldObject.position,
            slotPoint.position
        );

        if (distance >= 0.02f)
        {
            return;
        }

        heldObject.position =
            slotPoint.position;

        heldObject.rotation =
            slotPoint.rotation;

        heldObject.SetParent(slotPoint);

        if (heldObject.TryGetComponent(
                out Rigidbody heldRigidbody))
        {
            heldRigidbody.isKinematic = true;
        }

        if (
            !OnionPlaced &&
            heldObject.CompareTag(onionTag))
        {
            OnionPlaced = true;
            OnOnionPlaced?.Invoke();

            Debug.Log(
                "Onion placed in slot. " +
                "Matching game can start."
            );
        }

        isHolding = false;
        isPlacing = false;

        Invoke(
            nameof(PlayPlacementEffect),
            1f
        );

        heldObject = null;
    }

    private void DropObject()
    {
        if (heldObject == null)
        {
            return;
        }

        if (heldObject.TryGetComponent(
                out Rigidbody heldRigidbody))
        {
            heldRigidbody.isKinematic = false;
        }

        heldObject = null;
        isHolding = false;
        isPlacing = false;
    }

    public void ResetOnion()
    {
        CancelInvoke(
            nameof(PlayPlacementEffect)
        );

        heldObject = null;
        isHolding = false;
        isPlacing = false;

        OnionPlaced = false;

        transform.SetParent(
            initialParent,
            false
        );

        transform.localPosition =
            initialLocalPosition;

        transform.localRotation =
            initialLocalRotation;

        transform.localScale =
            initialLocalScale;

        if (onionRigidbody != null)
        {
            onionRigidbody.linearVelocity =
                Vector3.zero;

            onionRigidbody.angularVelocity =
                Vector3.zero;

            onionRigidbody.isKinematic =
                initialIsKinematic;
        }

        if (placeSound != null)
        {
            placeSound.Stop();
        }

        if (placeEffect != null)
        {
            placeEffect.Stop(
                true,
                ParticleSystemStopBehavior
                    .StopEmittingAndClear
            );
        }

        OnOnionReset?.Invoke();

        Debug.Log(
            "Onion reset to its initial position."
        );
    }

    private void PlayPlacementEffect()
    {
        if (placeSound != null)
        {
            placeSound.Play();
        }

        if (placeEffect != null)
        {
            placeEffect.Play();
        }
    }

    private void OnDrawGizmos()
    {
        if (Camera.main == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;

        Gizmos.DrawRay(
            Camera.main.transform.position,
            Camera.main.transform.forward *
            rayDistance
        );

        if (slotPoint != null)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                slotPoint.position,
                0.05f
            );
        }
    }
}