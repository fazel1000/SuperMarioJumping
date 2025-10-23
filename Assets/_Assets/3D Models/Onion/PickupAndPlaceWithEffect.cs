using System;
using UnityEngine;
using Assets._Scripts.FFF.InGame.TapAwayPuzzle.Managers; // اگر مسیر متفاوت است اصلاح کن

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

    [Header("Slot Settings (Manual)")]
    public GameObject slotObject;      // خود آبجکت اسلات
    public Transform slotPoint;        // نقطه‌ای که شیء در آن قرار می‌گیرد

    [Header("Effects")]
    public AudioSource placeSound;     // صدای پخش‌شونده بعد از قرارگیری
    public ParticleSystem placeEffect; // افکت نوری یا پارتیکل

    [Header("Onion settings")]
    public string onionTag = "Onion"; // تگ آبجکتی که باید به عنوان پیاز در نظر گرفته شود

    // وضعیت کلی قرارگیری پیاز (استاتیک تا کلاس‌های دیگر هم بتوانند بررسی کنند)
    public static bool OnionPlaced = false;
    public static Action OnOnionPlaced;

    private Transform heldObject;
    private bool isHolding = false;
    private bool isPlacing = false;

    void Update()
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

        if (isHolding && heldObject != null && !isPlacing)
        {
            MoveHeldObject();
        }

        if (isPlacing && heldObject != null && slotPoint != null)
        {
            MoveToSlot();
        }
    }

    void TryPickup()
    {
        if (Camera.main == null) return;

        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, pickupLayer))
        {
            // چک کن اگر این آبجکت پیاز است، فقط وقتی اجازه بده که همه سلول‌ها حذف شده باشند
            if (hit.collider.gameObject == this.gameObject)
            {
                if (!Manager_TapAway.CanPickOnion)
                {
                    // هنوز اجازه برداشتن پیاز نیست
                    Debug.Log("You can't pick up the onion until all cells are removed.");
                    return;
                }
            }

            heldObject = hit.collider.transform;

            if (heldObject.TryGetComponent<Rigidbody>(out Rigidbody rb))
                rb.isKinematic = true;

            isHolding = true;
        }
    }

    void TryPlaceOrDrop()
    {
        if (slotObject == null || slotPoint == null)
        {
            Debug.LogWarning("Slot object or slot point is not assigned!");
            DropObject();
            return;
        }

        // بررسی فاصله از اسلات
        float distance = Vector3.Distance(transform.position, slotObject.transform.position);
        if (distance < 2f)
        {
            // شروع فرآیند قرار دادن
            isPlacing = true;
        }
        else
        {
            // اگر دور بود، فقط رها کن
            DropObject();
        }
    }

    void MoveHeldObject()
    {
        Vector3 targetPos = holdPoint.position + holdPoint.forward * holdDistance;
        heldObject.position = Vector3.Lerp(heldObject.position, targetPos, Time.deltaTime * moveSpeed);
        Quaternion targetRot = Quaternion.LookRotation(-holdPoint.forward);
        heldObject.rotation = Quaternion.Slerp(heldObject.rotation, targetRot, Time.deltaTime * rotateSpeed);
    }

    void MoveToSlot()
    {
        heldObject.position = Vector3.Lerp(heldObject.position, slotPoint.position, Time.deltaTime * moveSpeed);
        heldObject.rotation = Quaternion.Slerp(heldObject.rotation, slotPoint.rotation, Time.deltaTime * rotateSpeed);

        float dist = Vector3.Distance(heldObject.position, slotPoint.position);
        if (dist < 0.02f)
        {
            // وقتی شیء در محل قرار گرفت
            heldObject.position = slotPoint.position;
            heldObject.rotation = slotPoint.rotation;
            heldObject.SetParent(slotPoint);

            if (heldObject.TryGetComponent<Rigidbody>(out Rigidbody rb))
                rb.isKinematic = true;

            // اگر این آبجکت همان onion است، علامت قرارگیری را ثبت کن و رویداد را فراخوانی کن
            if (!OnionPlaced && heldObject.CompareTag(onionTag))
            {
                OnionPlaced = true;
                OnOnionPlaced?.Invoke();
                Debug.Log("Onion placed in slot. Matching game can start.");
            }

            isHolding = false;
            isPlacing = false;

            // اجرای افکت با تاخیر
            Invoke(nameof(PlayPlacementEffect), 1f);

            heldObject = null;
        }
    }

    void DropObject()
    {
        if (heldObject == null) return;

        if (heldObject.TryGetComponent<Rigidbody>(out Rigidbody rb))
            rb.isKinematic = false;

        heldObject = null;
        isHolding = false;
    }

    void PlayPlacementEffect()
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

    void OnDrawGizmos()
    {
        if (Camera.main == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(Camera.main.transform.position, Camera.main.transform.forward * rayDistance);

        if (slotPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(slotPoint.position, 0.05f);
        }
    }
}