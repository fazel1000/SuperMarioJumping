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
    // Graph emits for 10-25 seconds; particles live another 7-10 seconds.
    // Bound stale GPU counts (e.g. when the effect is culled off camera).
    private const float MaxCloudTime = 36f;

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

    [Tooltip("Detach the VFX so grenade rotation cannot tilt the smoke.")]
    [SerializeField] private bool detachVFXOnSmokeStart = true;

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

        if (smokeVFX != null)
            smokeVFX.Stop();
    }

    /// <summary>
    /// Arms the grenade after it is spawned.
    /// The smoke fuse begins on the first valid floor landing.
    /// </summary>
    public void StartFuse()
    {
        armed = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!armed || landed || smokeStarted)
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

        if (fuseRoutine != null)
            StopCoroutine(fuseRoutine);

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

        if (smokeVFX == null)
        {
            Debug.LogWarning(
                "ThrownSmokeGrenade: Smoke VFX reference is missing.",
                this
            );
            return;
        }

        AlignSmokeVFXToGround();

        // VFX START FIX:
        // Reinit sends the Visual Effect component's Initial Event, so force
        // that event to a harmless name and then explicitly send OnPlay.
        // This avoids relying on the prefab's Initial Event Name setting.
        smokeVFX.Stop();
        smokeVFX.initialEventName = "DoNotPlay";
        smokeVFX.Reinit();
        smokeVFX.SendEvent("OnPlay");

        PlaySmokeStartSound();
        StartCoroutine(CheckExposure());
    }

    private IEnumerator CheckExposure()
    {
        float began = Time.time;
        float lastAlive = began;
        bool seenParticles = false;
        var poll = new WaitForSeconds(0.08f);
        while (smokeVFX && smokeVFX.isActiveAndEnabled && isActiveAndEnabled)
        {
            float now = Time.time;
            float age = now - began;
            if (age >= MaxCloudTime) yield break;
            // Allow for asynchronous particle readback and short zero-count gaps.
            if (smokeVFX.aliveParticleCount > 0)
            {
                seenParticles = true;
                lastAlive = now;
            }
            else if (seenParticles && now - lastAlive > 0.16f)
            {
                yield break;
            }
            if (seenParticles || age < 1f)
                SmokeCoughResponse.CheckCloud(smokeVFX.transform.position, cloudRadius);
            yield return poll;
        }
    }

    private void AlignSmokeVFXToGround()
    {
        Transform vfxTransform = smokeVFX.transform;

        // IMPORTANT:
        // Never use the grenade's rotation to decide the smoke direction.
        // The grenade can roll and stop on any side, but smoke must always
        // travel opposite gravity (normally World Up).
        Vector3 downDirection =
            Physics.gravity.sqrMagnitude > 0.0001f
                ? Physics.gravity.normalized
                : Vector3.down;

        Vector3 upDirection = -downDirection;

        if (detachVFXOnSmokeStart)
            vfxTransform.SetParent(null, true);

        Vector3 rayOrigin =
            transform.position +
            upDirection * groundRayStartHeight;

        if (Physics.Raycast(
                rayOrigin,
                downDirection,
                out RaycastHit hit,
                groundRayDistance,
                groundMask,
                QueryTriggerInteraction.Ignore))
        {
            // Put the emitter slightly ABOVE the detected floor.
            // We intentionally do not use hit.normal for direction because
            // a slope could tilt the VFX and send part of the smoke downward.
            vfxTransform.position =
                hit.point + upDirection * smokeHeightOffset;
        }
        else
        {
            vfxTransform.position =
                transform.position +
                upDirection * smokeHeightOffset;
        }

        // Force the VFX local +Y axis to point opposite gravity.
        // This completely ignores whatever rotation the grenade ended with.
        vfxTransform.rotation =
            Quaternion.FromToRotation(Vector3.up, upDirection);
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
            smokeVFX != null
                ? smokeVFX.transform.position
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
        if (fuseRoutine != null)
        {
            StopCoroutine(fuseRoutine);
            fuseRoutine = null;
        }

        if (freezeRoutine != null)
        {
            StopCoroutine(freezeRoutine);
            freezeRoutine = null;
        }

        if (!smokeStarted && smokeVFX != null)
            smokeVFX.Stop();
    }
}