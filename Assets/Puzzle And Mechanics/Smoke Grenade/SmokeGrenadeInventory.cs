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

    [Header("Pickup / Throw Point")]
    [SerializeField] private Transform throwOrigin;

    [Header("Throw")]
    [SerializeField] private GameObject throwableSmokeGrenadePrefab;
    [SerializeField] private KeyCode throwKey = KeyCode.G;

    [SerializeField, Min(0.1f)] private float minimumThrowDistance = 1f;
    [SerializeField, Min(0.1f)] private float maximumThrowDistance = 5f;
    [SerializeField, Min(0.1f)] private float maximumChargeTime = 3f;

    [SerializeField, Min(0.15f)] private float minimumFlightTime = 0.4f;
    [SerializeField, Min(0.15f)] private float maximumFlightTime = 0.85f;

    [SerializeField] private float targetHeightOffset = -0.55f;
    [SerializeField, Min(0f)] private float spinStrength = 8f;

    [Header("Inventory")]
    [SerializeField, Min(0)] private int smokeGrenadeCount = 0;

    public int Count => smokeGrenadeCount;
    public bool IsChargingThrow => isChargingThrow;

    private bool isChargingThrow;
    private float throwChargeStartTime;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        RefreshUI();
    }

    private void Update()
    {
        if (!CardboardEscapeController.InteractConsumed && Input.GetKeyDown(pickupKey))
            TryPickupLookedAtGrenade();

        HandleChargedThrow();
    }

    private void HandleChargedThrow()
    {
        if (Input.GetKeyDown(throwKey))
        {
            if (smokeGrenadeCount <= 0)
                return;

            isChargingThrow = true;
            throwChargeStartTime = Time.time;
        }

        if (Input.GetKeyUp(throwKey) && isChargingThrow)
        {
            float heldTime = Mathf.Max(0f, Time.time - throwChargeStartTime);
            float charge01 = Mathf.Clamp01(heldTime / maximumChargeTime);

            float throwDistance =
                Mathf.Lerp(minimumThrowDistance, maximumThrowDistance, charge01);

            float flightTime =
                Mathf.Lerp(minimumFlightTime, maximumFlightTime, charge01);

            isChargingThrow = false;
            TryThrowSmokeGrenade(throwDistance, flightTime);
        }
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
            return;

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

    public Vector3 GetPickupAnimationTargetPosition()
    {
        if (throwOrigin != null)
            return throwOrigin.position;

        if (playerCamera != null)
        {
            return
                playerCamera.transform.position +
                playerCamera.transform.forward * 0.45f +
                Vector3.down * 0.25f;
        }

        return transform.position;
    }

    public Quaternion GetPickupAnimationTargetRotation()
    {
        if (throwOrigin != null)
            return throwOrigin.rotation;

        if (playerCamera != null)
            return playerCamera.transform.rotation;

        return transform.rotation;
    }

    private void TryThrowSmokeGrenade(float throwDistance, float flightTime)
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
            spawnPosition = GetPickupAnimationTargetPosition();
            spawnRotation = throwableSmokeGrenadePrefab.transform.rotation;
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

        float t = Mathf.Max(0.15f, flightTime);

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
            thrownSmoke.StartFuse();

        smokeGrenadeCount--;
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (smokeGrenadeCountText != null)
            smokeGrenadeCountText.text = smokeGrenadeCount.ToString();

        if (smokeGrenadePanel != null)
            smokeGrenadePanel.SetActive(smokeGrenadeCount > 0);
    }
}