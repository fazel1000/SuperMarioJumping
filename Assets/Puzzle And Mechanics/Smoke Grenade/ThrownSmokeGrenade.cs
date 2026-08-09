using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

[DisallowMultipleComponent]
public class ThrownSmokeGrenade : MonoBehaviour
{
    [Header("Smoke VFX")]
    [Tooltip("Visual Effect component on the child object.")]
    [SerializeField] private VisualEffect smokeVFX;

    [Header("Fuse")]
    [Tooltip("Delay after throwing before smoke starts.")]
    [SerializeField, Min(0f)] private float fuseDelay = 3f;

    [Tooltip("Leave OFF. The throw script will call StartFuse() after spawning/throwing.")]
    [SerializeField] private bool autoStartFuseOnEnable = false;

    private Coroutine fuseRoutine;
    private bool fuseStarted;
    private bool smokeStarted;

    private void Awake()
    {
        if (smokeVFX == null)
            smokeVFX = GetComponentInChildren<VisualEffect>(true);

        if (smokeVFX != null)
            smokeVFX.Stop();
    }

    private void OnEnable()
    {
        if (autoStartFuseOnEnable)
            StartFuse();
    }

    public void StartFuse()
    {
        if (fuseStarted || smokeStarted)
            return;

        fuseStarted = true;

        if (fuseRoutine != null)
            StopCoroutine(fuseRoutine);

        fuseRoutine = StartCoroutine(FuseRoutine());
    }

    private IEnumerator FuseRoutine()
    {
        yield return new WaitForSeconds(fuseDelay);

        PlaySmoke();
        fuseRoutine = null;
    }

    private void PlaySmoke()
    {
        if (smokeStarted)
            return;

        smokeStarted = true;

        if (smokeVFX == null)
        {
            Debug.LogWarning("ThrownSmokeGrenade: Smoke VFX reference is missing.", this);
            return;
        }

        smokeVFX.Reinit();
        smokeVFX.Play();
    }

    private void OnDisable()
    {
        if (fuseRoutine != null)
        {
            StopCoroutine(fuseRoutine);
            fuseRoutine = null;
        }

        fuseStarted = false;
        smokeStarted = false;

        if (smokeVFX != null)
            smokeVFX.Stop();
    }
}