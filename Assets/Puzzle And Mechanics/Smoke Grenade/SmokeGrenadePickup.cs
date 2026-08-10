using UnityEngine;

[DisallowMultipleComponent]
public class SmokeGrenadePickup : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField, Min(1)] private int amount = 1;

    [Header("Pickup Sound")]
    [Tooltip("Sound played when the player picks up this smoke grenade.")]
    [SerializeField] private AudioClip pickupSound;

    [Range(0f, 1f)]
    [SerializeField] private float pickupVolume = 1f;

    private bool pickedUp;

    public bool TryPickup(SmokeGrenadeInventory inventory)
    {
        if (pickedUp || inventory == null)
            return false;

        pickedUp = true;

        inventory.AddSmokeGrenades(amount);

        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(
                pickupSound,
                transform.position,
                pickupVolume
            );
        }

        Destroy(gameObject);
        return true;
    }
}