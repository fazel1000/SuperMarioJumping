using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class SmokeGrenadePickup : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField, Min(1)] private int amount = 1;

    [Header("Pickup Animation")]
    [SerializeField, Min(0.05f)] private float pickupMoveDuration = 0.5f;
    [SerializeField] private float pickupSpinDegrees = 180f;

    [Header("Pickup Sound")]
    [SerializeField] private AudioClip pickupSound;
    [Range(0f, 1f)]
    [SerializeField] private float pickupVolume = 1f;

    private bool pickedUp;

    public bool TryPickup(SmokeGrenadeInventory inventory)
    {
        if (pickedUp || inventory == null)
            return false;

        pickedUp = true;

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in colliders)
            col.enabled = false;

        Rigidbody rb = GetComponentInParent<Rigidbody>();
        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        StartCoroutine(PickupAnimationRoutine(inventory));
        return true;
    }

    private IEnumerator PickupAnimationRoutine(SmokeGrenadeInventory inventory)
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        float elapsed = 0f;

        while (elapsed < pickupMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / pickupMoveDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 targetPosition = inventory.GetPickupAnimationTargetPosition();
            transform.position = Vector3.Lerp(startPosition, targetPosition, easedT);

            Quaternion spinRotation =
                Quaternion.AngleAxis(pickupSpinDegrees * easedT, Vector3.up);

            transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    inventory.GetPickupAnimationTargetRotation(),
                    easedT
                ) * spinRotation;

            yield return null;
        }

        transform.position = inventory.GetPickupAnimationTargetPosition();
        inventory.AddSmokeGrenades(amount);
        Destroy(gameObject);
    }
}