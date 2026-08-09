using UnityEngine;

[DisallowMultipleComponent]
public class SmokeGrenadePickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int amount = 1;
    private bool pickedUp;

    public bool TryPickup(SmokeGrenadeInventory inventory)
    {
        if (pickedUp || inventory == null)
            return false;

        pickedUp = true;
        inventory.AddSmokeGrenades(amount);
        Destroy(gameObject);
        return true;
    }
}