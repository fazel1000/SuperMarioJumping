using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class ThrownSmokeGrenade : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody grenadeBody;
    [SerializeField] private VisualEffect smokeVFX;

    [Tooltip("Recommended: AudioSource on the grenade root with Spatial Blend = 1.")]
    [SerializeField] private AudioSource grenadeAudioSource;

    [Header("Smoke gameplay")]
    [SerializeField, Min(0.1f)] private float cloudRadius = 3f;
    [SerializeField, Min(0f)] private float spreadDelay = 2f;
    // Graph emits for up to 25 seconds, with up to 10 seconds of particle lifetime.
    private const float MaxCloudTime = 36f;
    private GameObject cloudRoot;

    [Header("Floor Detection")]
    [Tooltip("Only these layers can count as a floor landing.")]
    [SerializeField] private LayerMask floorSurfaceMask = ~0;

    [Tooltip("How upward-facing the contact normal must be. 0.65 accepts ramps up to roughly 49 degrees.")]
    [Range(0f, 1f)]
    [SerializeField] private float minimumFloorNormalY = 0.65f;

    [Tooltip("Minimum collision speed needed before the landing is accepted.")]
    [SerializeField, Min(0f)] private float minimumLandingSpeed = 0.15f;

    [Header("Freeze After Landing")]
    [Tooltip("Wait this long after the first valid floor impact before freezing the grenade.")]
    [SerializeField, Min(0f)] private float freezeDelayAfterLanding = 1f;

    [Tooltip("Freeze the grenade after the delay so the player cannot kick it around.")]
    [SerializeField] private bool freezeAfterLanding = true;

    [Tooltip("After freezing, make all grenade colliders Triggers so they do not block the player.")]
    [SerializeField] private bool makeCollidersTriggerAfterFreeze = true;

    [Header("Impact")]
    [SerializeField] private AudioClip impactSound;

    [Range(0f, 1f)]
    [SerializeField] private float impactVolume = 1f;

    [Header("Fuse")]
    [Tooltip("Delay AFTER the grenade first lands on the floor.")]
    [SerializeField, Min(0f)] private float fuseDelay = 3f;

    [Header("Smoke Start Sound")]
    [SerializeField] private AudioClip smokeStartSound;

    [Range(0f, 1f)]
    [SerializeField] private float smokeStartVolume = 1f;

    [Header("Ground Alignment")]
    [SerializeField] private LayerMask groundMask = ~0;

    [SerializeField, Min(0f)] private float groundRayStartHeight = 1f;

    [SerializeField, Min(0.1f)] private float groundRayDistance = 3f;

    [SerializeField, Min(0f)] private float smokeHeightOffset = 0.08f;

    private Coroutine fuseRoutine;
    private Coroutine freezeRoutine;

    private bool armed;
    private bool landed;
    private bool frozen;
    private bool smokeStarted;

    private void Awake()
    {
        if (grenadeBody == null)
            grenadeBody = GetComponent<Rigidbody>();

        if (smokeVFX == null)
            smokeVFX = GetComponentInChildren<VisualEffect>(true);

        if (grenadeAudioSource == null)
            grenadeAudioSource = GetComponent<AudioSource>();

        if (smokeVFX) smokeVFX.enabled = false;
    }

    /// <summary>
    /// Arms the grenade after it is spawned.
    /// The smoke fuse begins on the first valid floor landing.
    /// </summary>
    public void StartFuse() => StartFuse(1f);

    public void StartFuse(float flightTime)
    {
        if (armed) return;
        armed = true;
        StartCoroutine(EnsureIgnition(flightTime));
    }

    private IEnumerator EnsureIgnition(float flightTime)
    {
        // A grazing contact or a sleeping body may never register a floor hit.
        yield return new WaitForSeconds(Mathf.Max(.1f, flightTime) + fuseDelay);
        if (!landed && !smokeStarted) StartSmoke();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!armed || landed)
            return;

        if (!IsValidFloorLanding(collision))
            return;

        landed = true;

        PlayImpactSound();

        // Let the grenade keep a little of its throw energy for a natural roll/bounce.
        if (freezeAfterLanding)
        {
            if (freezeRoutine != null)
                StopCoroutine(freezeRoutine);

            freezeRoutine = StartCoroutine(FreezeAfterDelayRoutine());
        }

        if (smokeStarted) return;

        fuseRoutine = StartCoroutine(FuseRoutine());
    }

    private bool IsValidFloorLanding(Collision collision)
    {
        int collisionLayerBit =
            1 << collision.collider.gameObject.layer;

        if ((floorSurfaceMask.value & collisionLayerBit) == 0)
            return false;

        if (collision.relativeVelocity.magnitude < minimumLandingSpeed)
            return false;

        // Floor: normal.y is mostly positive.
        // Wall: normal.y is around 0.
        // Ceiling: normal.y is negative.
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);

            if (contact.normal.y >= minimumFloorNormalY)
                return true;
        }

        return false;
    }

    private IEnumerator FreezeAfterDelayRoutine()
    {
        yield return new WaitForSeconds(freezeDelayAfterLanding);

        FreezeGrenade();

        freezeRoutine = null;
    }

    private void FreezeGrenade()
    {
        if (grenadeBody == null || frozen)
            return;

        frozen = true;

        // IMPORTANT ORDER:
        // 1) Stop motion.
        // 2) Disable gravity.
        // 3) Make Rigidbody kinematic.
        // 4) Only then turn colliders into triggers.
        // This keeps the grenade fixed in place instead of falling through the floor.

#if UNITY_6000_0_OR_NEWER
        grenadeBody.linearVelocity = Vector3.zero;
#else
        grenadeBody.velocity = Vector3.zero;
#endif

        grenadeBody.angularVelocity = Vector3.zero;
        grenadeBody.useGravity = false;
        grenadeBody.isKinematic = true;

        if (makeCollidersTriggerAfterFreeze)
            MakeGrenadeCollidersTriggers();
    }

    private void MakeGrenadeCollidersTriggers()
    {
        Collider[] grenadeColliders =
            GetComponentsInChildren<Collider>(true);

        foreach (Collider col in grenadeColliders)
        {
            if (col != null)
                col.isTrigger = true;
        }
    }

    private IEnumerator FuseRoutine()
    {
        yield return new WaitForSeconds(fuseDelay);

        StartSmoke();

        fuseRoutine = null;
    }

    private void StartSmoke()
    {
        if (smokeStarted)
            return;

        smokeStarted = true;

        Vector3 origin = SmokeOrigin();
        if (!smokeVFX || !smokeVFX.visualEffectAsset || !SystemInfo.supportsComputeShaders)
        {
            Debug.LogError("Smoke grenade requires SmokeGrenade.vfx and compute shader support.", this);
            return;
        }

        // The prefab uses DoNotPlay. Start a fresh instance of its original graph
        // in world space, with no inherited grenade scale, rotation or event overrides.
        cloudRoot = new GameObject("SmokeGrenade (VFX)");
        cloudRoot.SetActive(false);
        cloudRoot.transform.position = origin;
        var cam = Camera.main;
        if (cam && (cam.cullingMask & 1) == 0) cloudRoot.layer = gameObject.layer;
        var effect = cloudRoot.AddComponent<VisualEffect>();
        effect.visualEffectAsset = smokeVFX.visualEffectAsset;
        effect.initialEventName = "OnPlay";
        cloudRoot.SetActive(true);
        effect.pause = false;
        effect.playRate = 1f;
        effect.Reinit();
        PlaySmokeStartSound();
        StartCoroutine(ObserveCloud(effect, origin));
    }

    private IEnumerator ObserveCloud(VisualEffect effect, Vector3 origin)
    {
        float started = Time.time;
        float firstParticle = -1f;
        float lastAlive = started;
        bool warned = false;
        var poll = new WaitForSeconds(.08f);
        while (effect && Time.time - started < MaxCloudTime)
        {
            if (effect.aliveParticleCount > 0)
            {
                lastAlive = Time.time;
                if (firstParticle < 0f) firstParticle = lastAlive;
                if (Time.time - firstParticle >= spreadDelay)
                    SmokeCoughResponse.CheckCloud(origin, cloudRadius);
            }
            else if (firstParticle >= 0f && Time.time - lastAlive > 1f) break;
            else if (!warned && firstParticle < 0f && Time.time - started >= 3f)
            {
                warned = true;
                Debug.LogWarning("SmokeGrenade.vfx has no live particles after 3 seconds. Culled: " + effect.culled, effect);
            }
            yield return poll;
        }
        ClearSmoke();
    }

    private void ClearSmoke()
    {
        if (cloudRoot) Destroy(cloudRoot);
        cloudRoot = null;
    }

    private Vector3 SmokeOrigin()
    {
        // IMPORTANT:
        // Never use the grenade's rotation to decide the smoke direction.
        // The grenade can roll and stop on any side, but smoke must always
        // travel opposite gravity (normally World Up).
        Vector3 downDirection =
            Physics.gravity.sqrMagnitude > 0.0001f
                ? Physics.gravity.normalized
                : Vector3.down;

        Vector3 upDirection = -downDirection;


        Vector3 rayOrigin =
            transform.position +
            upDirection * groundRayStartHeight;

        float best=groundRayDistance;
        Vector3 ground=transform.position;
        foreach(var h in Physics.RaycastAll(rayOrigin,downDirection,groundRayDistance,groundMask,QueryTriggerInteraction.Ignore))
        {
            if(h.collider.transform.IsChildOf(transform) || h.distance>best ||
               Vector3.Dot(h.normal,upDirection)<minimumFloorNormalY)continue;
            best=h.distance;
            ground=h.point;
        }
        return ground+upDirection*smokeHeightOffset;
    }

    private void PlayImpactSound()
    {
        if (impactSound == null)
            return;

        if (grenadeAudioSource != null)
        {
            grenadeAudioSource.PlayOneShot(
                impactSound,
                impactVolume
            );
        }
        else
        {
            AudioSource.PlayClipAtPoint(
                impactSound,
                transform.position,
                impactVolume
            );
        }
    }

    private void PlaySmokeStartSound()
    {
        if (smokeStartSound == null)
            return;

        Vector3 soundPosition =
            cloudRoot != null
                ? cloudRoot.transform.position
                : transform.position;

        if (grenadeAudioSource != null)
        {
            grenadeAudioSource.PlayOneShot(
                smokeStartSound,
                smokeStartVolume
            );
        }
        else
        {
            AudioSource.PlayClipAtPoint(
                smokeStartSound,
                soundPosition,
                smokeStartVolume
            );
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (smokeStarted) ClearSmoke();
        fuseRoutine = freezeRoutine = null;
    }
}