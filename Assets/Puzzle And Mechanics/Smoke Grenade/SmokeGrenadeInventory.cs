using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class SmokeGrenadeInventory : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float pickupDistance = 3f;
    [SerializeField] private LayerMask pickupMask = ~0;
    [SerializeField] private KeyCode pickupKey = KeyCode.E;

    [Header("UI")]
    [SerializeField] private GameObject smokeGrenadePanel;
    [SerializeField] private TMP_Text smokeGrenadeCountText;

    [Header("Throw")]
    [SerializeField] private GameObject throwableSmokeGrenadePrefab;
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private KeyCode throwKey = KeyCode.G;

    [Tooltip("Horizontal target distance in front of the player.")]
    [SerializeField, Min(0.5f)] private float throwDistance = 3f;

    [Tooltip("Approximate flight time to the target point.")]
    [SerializeField, Min(0.15f)] private float throwFlightTime = 0.65f;

    [Tooltip("Target point height relative to spawn point.")]
    [SerializeField] private float targetHeightOffset = -0.55f;

    [SerializeField, Min(0f)] private float spinStrength = 8f;

    [Header("Inventory")]
    [SerializeField, Min(0)] private int smokeGrenadeCount = 0;

    public int Count => smokeGrenadeCount;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        RefreshUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(pickupKey))
            TryPickupLookedAtGrenade();

        if (Input.GetKeyDown(throwKey))
            TryThrowSmokeGrenade();
    }

    private void TryPickupLookedAtGrenade()
    {
        if (playerCamera == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                pickupDistance,
                pickupMask,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

        SmokeGrenadePickup pickup =
            hit.collider.GetComponentInParent<SmokeGrenadePickup>();

        if (pickup != null)
            pickup.TryPickup(this);
    }

    public void AddSmokeGrenades(int amount)
    {
        if (amount <= 0)
            return;

        smokeGrenadeCount += amount;
        RefreshUI();
    }

    private void TryThrowSmokeGrenade()
    {
        if (smokeGrenadeCount <= 0)
            return;

        if (throwableSmokeGrenadePrefab == null || playerCamera == null)
            return;

        Vector3 horizontalForward =
            Vector3.ProjectOnPlane(
                playerCamera.transform.forward,
                Vector3.up
            ).normalized;

        if (horizontalForward.sqrMagnitude < 0.001f)
            horizontalForward = transform.forward;

        Vector3 spawnPosition;
        Quaternion spawnRotation;

        if (throwOrigin != null)
        {
            spawnPosition = throwOrigin.position;
            spawnRotation = throwOrigin.rotation;
        }
        else
        {
            spawnPosition =
                playerCamera.transform.position +
                horizontalForward * 0.45f +
                Vector3.down * 0.25f;

            spawnRotation =
                throwableSmokeGrenadePrefab.transform.rotation;
        }

        GameObject grenade = Instantiate(
            throwableSmokeGrenadePrefab,
            spawnPosition,
            spawnRotation
        );

        Rigidbody body = grenade.GetComponent<Rigidbody>();

        if (body == null)
        {
            Debug.LogError(
                "SmokeGrenadeInventory: Rigidbody is missing on throwable prefab.",
                grenade
            );

            Destroy(grenade);
            return;
        }

        Vector3 targetPosition =
            spawnPosition +
            horizontalForward * throwDistance +
            Vector3.up * targetHeightOffset;

        float t = Mathf.Max(0.15f, throwFlightTime);

        Vector3 launchVelocity =
            (targetPosition - spawnPosition) / t -
            0.5f * Physics.gravity * t;

#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = launchVelocity;
#else
        body.velocity = launchVelocity;
#endif

        body.angularVelocity =
            Random.insideUnitSphere * spinStrength;

        ThrownSmokeGrenade thrownSmoke =
            grenade.GetComponent<ThrownSmokeGrenade>();

        if (thrownSmoke != null)
        {
            // Arms the grenade. The fuse itself starts at first valid impact.
            thrownSmoke.StartFuse();
        }
        else
        {
            Debug.LogWarning(
                "SmokeGrenadeInventory: ThrownSmokeGrenade is missing from the throwable prefab.",
                grenade
            );
        }

        smokeGrenadeCount--;
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (smokeGrenadeCountText != null)
            smokeGrenadeCountText.text =
                smokeGrenadeCount.ToString();

        if (smokeGrenadePanel != null)
            smokeGrenadePanel.SetActive(smokeGrenadeCount > 0);
    }
}