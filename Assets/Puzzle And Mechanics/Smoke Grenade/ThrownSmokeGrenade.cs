using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class ThrownSmokeGrenade : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody grenadeBody;

    [Tooltip("Visual Effect component on the child Smoke VFX object.")]
    [SerializeField] private VisualEffect smokeVFX;

    [Tooltip("Optional AudioSource on the grenade. Recommended: Spatial Blend = 1.")]
    [SerializeField] private AudioSource grenadeAudioSource;

    [Header("Impact")]
    [Tooltip("Sound played on the first valid surface impact.")]
    [SerializeField] private AudioClip impactSound;

    [Range(0f, 1f)]
    [SerializeField] private float impactVolume = 1f;

    [Tooltip("Only collisions with these layers can start the fuse. Set this to your Floor/Environment layers if possible.")]
    [SerializeField] private LayerMask fuseSurfaceMask = ~0;

    [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.15f;

    [Header("Fuse")]
    [Tooltip("Delay AFTER the first valid impact before smoke starts.")]
    [SerializeField, Min(0f)] private float fuseDelay = 3f;

    [Header("Smoke Start Sound")]
    [Tooltip("Sound played exactly when the smoke VFX starts.")]
    [SerializeField] private AudioClip smokeStartSound;

    [Range(0f, 1f)]
    [SerializeField] private float smokeStartVolume = 1f;

    [Header("Ground Alignment")]
    [Tooltip("Layers that count as ground for placing the smoke VFX.")]
    [SerializeField] private LayerMask groundMask = ~0;

    [Tooltip("Ray starts this far above the grenade.")]
    [SerializeField, Min(0f)] private float groundRayStartHeight = 1f;

    [Tooltip("Maximum downward ray distance used to find the floor.")]
    [SerializeField, Min(0.1f)] private float groundRayDistance = 3f;

    [Tooltip("Moves the smoke origin slightly above the floor so particles do not start under it.")]
    [SerializeField, Min(0f)] private float smokeHeightOffset = 0.08f;

    [Tooltip("Detach the VFX from the grenade when smoke starts so grenade tilt/rolling cannot rotate the smoke.")]
    [SerializeField] private bool detachVFXOnSmokeStart = true;

    private Coroutine fuseRoutine;

    private bool armed;
    private bool firstImpactHandled;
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
    /// Call immediately after the grenade is spawned/thrown.
    /// This only ARMS the grenade. The 3-second fuse begins on first valid impact.
    /// </summary>
    public void StartFuse()
    {
        armed = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!armed || firstImpactHandled || smokeStarted)
            return;

        int collisionLayerBit = 1 << collision.gameObject.layer;

        if ((fuseSurfaceMask.value & collisionLayerBit) == 0)
            return;

        if (collision.relativeVelocity.magnitude < minimumImpactSpeed)
            return;

        firstImpactHandled = true;

        PlayImpactSound();

        if (fuseRoutine != null)
            StopCoroutine(fuseRoutine);

        fuseRoutine = StartCoroutine(FuseRoutine());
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

        smokeVFX.Reinit();
        smokeVFX.Play();

        PlaySmokeStartSound();
    }

    private void AlignSmokeVFXToGround()
    {
        Transform vfxTransform = smokeVFX.transform;

        if (detachVFXOnSmokeStart)
            vfxTransform.SetParent(null, true);

        Vector3 rayOrigin =
            transform.position + Vector3.up * groundRayStartHeight;

        if (Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                groundRayDistance,
                groundMask,
                QueryTriggerInteraction.Ignore))
        {
            vfxTransform.position =
                hit.point + hit.normal * smokeHeightOffset;

            // VFX up-axis follows the floor normal, not the grenade's tilt.
            vfxTransform.rotation =
                Quaternion.FromToRotation(Vector3.up, hit.normal);
        }
        else
        {
            // Safe fallback if the ground ray finds nothing.
            vfxTransform.position =
                transform.position + Vector3.up * smokeHeightOffset;

            vfxTransform.rotation = Quaternion.identity;
        }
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
        if (fuseRoutine != null)
        {
            StopCoroutine(fuseRoutine);
            fuseRoutine = null;
        }

        // Do not stop a detached smoke VFX here after it has already started.
        if (!smokeStarted && smokeVFX != null)
            smokeVFX.Stop();
    }
}