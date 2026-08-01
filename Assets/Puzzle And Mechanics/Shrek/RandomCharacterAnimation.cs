using System.Collections;
using UnityEngine;

public class RandomCharacterAnimation : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private string animationTrigger = "PlayRandomAnimation";

    [SerializeField]
    private string idleStateName = "Idle";

    [Min(0f)]
    [SerializeField]
    private float animationDuration = 21f;

    [Header("Animation Conflict")]
    [Tooltip("اسکریپت انیمیشن سیگار روی شرک")]
    [SerializeField]
    private ShrekSmokingController smokingController;

    [Header("Puzzle Conditions")]
    [Tooltip("آبجکت اصلی TapAway که فعال و غیرفعال می‌شود")]
    [SerializeField]
    private GameObject tapAwayObject;

    [Tooltip("آبجکت اصلی Onion که فعال و غیرفعال می‌شود")]
    [SerializeField]
    private GameObject onionObject;

    [Header("Capsule Collider")]
    [SerializeField]
    private CapsuleCollider shrekCollider;

    [Tooltip("مرکز کولایدر هنگام ایستادن")]
    [SerializeField]
    private Vector3 standingCenter =
        new Vector3(0f, 1f, 0f);

    [Min(0.01f)]
    [Tooltip("ارتفاع کولایدر هنگام ایستادن")]
    [SerializeField]
    private float standingHeight = 2f;

    [Min(0f)]
    [SerializeField]
    private float colliderTransitionDuration = 0.5f;

    [Header("Sound")]
    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip animationSound;

    [Range(0f, 1f)]
    [SerializeField]
    private float volume = 1f;

    [Header("Random Delay")]
    [Min(0f)]
    [SerializeField]
    private float minimumDelay = 30f;

    [Min(0f)]
    [SerializeField]
    private float maximumDelay = 120f;

    public bool IsAnimationPlaying { get; private set; }

    private Coroutine randomRoutine;
    private Coroutine colliderRoutine;

    private bool stoppedByOnion;

    private Vector3 sittingCenter;
    private float sittingHeight;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (shrekCollider == null)
        {
            shrekCollider = GetComponent<CapsuleCollider>();
        }

        if (smokingController == null)
        {
            smokingController = GetComponent<ShrekSmokingController>();
        }

        if (shrekCollider != null)
        {
            sittingCenter = shrekCollider.center;
            sittingHeight = shrekCollider.height;
        }

        if (maximumDelay < minimumDelay)
        {
            maximumDelay = minimumDelay;
        }
    }

    private void OnEnable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced +=
            HandleOnionPlaced;

        PickupAndPlaceWithEffect.OnOnionReset +=
            HandleOnionReset;

        stoppedByOnion =
            PickupAndPlaceWithEffect.OnionPlaced;

        IsAnimationPlaying = false;
        ApplySittingColliderImmediately();

        StartRandomRoutine();
    }

    private void OnDisable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced -=
            HandleOnionPlaced;

        PickupAndPlaceWithEffect.OnOnionReset -=
            HandleOnionReset;

        StopRandomRoutine();
        StopColliderRoutine();

        IsAnimationPlaying = false;
        ApplySittingColliderImmediately();
    }

    private IEnumerator RandomAnimationLoop()
    {
        while (!stoppedByOnion)
        {
            yield return WaitUntilPuzzleIsReady();

            if (stoppedByOnion)
            {
                yield break;
            }

            float randomDelay = Random.Range(
                minimumDelay,
                maximumDelay
            );

            float elapsedDelay = 0f;

            while (elapsedDelay < randomDelay)
            {
                if (stoppedByOnion)
                {
                    yield break;
                }

                if (CanPlayAnimation())
                {
                    elapsedDelay += Time.deltaTime;
                }

                yield return null;
            }

            if (!CanPlayAnimation())
            {
                continue;
            }

            PlayCharacterAnimation();

            float soundDuration =
                animationSound != null
                    ? animationSound.length
                    : 0f;

            float busyDuration = Mathf.Max(
                animationDuration,
                soundDuration
            );

            float elapsedAnimation = 0f;
            bool interrupted = false;

            while (elapsedAnimation < busyDuration)
            {
                if (stoppedByOnion)
                {
                    yield break;
                }

                if (!CanContinueCurrentAnimation())
                {
                    StopCurrentAnimation();
                    interrupted = true;
                    break;
                }

                elapsedAnimation += Time.deltaTime;
                yield return null;
            }

            if (!interrupted)
            {
                IsAnimationPlaying = false;
                SetSittingCollider();
            }
        }
    }

    private IEnumerator WaitUntilPuzzleIsReady()
    {
        while (!CanPlayAnimation())
        {
            if (stoppedByOnion)
            {
                yield break;
            }

            yield return null;
        }
    }

    private bool CanPlayAnimation()
    {
        if (stoppedByOnion ||
            PickupAndPlaceWithEffect.OnionPlaced)
        {
            return false;
        }

        if (smokingController != null &&
            smokingController.IsSmoking)
        {
            return false;
        }

        if (tapAwayObject == null ||
            onionObject == null)
        {
            return false;
        }

        return
            tapAwayObject.activeInHierarchy &&
            onionObject.activeInHierarchy;
    }

    private bool CanContinueCurrentAnimation()
    {
        if (stoppedByOnion ||
            PickupAndPlaceWithEffect.OnionPlaced)
        {
            return false;
        }

        if (tapAwayObject == null ||
            onionObject == null)
        {
            return false;
        }

        return
            tapAwayObject.activeInHierarchy &&
            onionObject.activeInHierarchy;
    }

    private void PlayCharacterAnimation()
    {
        IsAnimationPlaying = true;

        if (animator != null)
        {
            animator.ResetTrigger(animationTrigger);
            animator.SetTrigger(animationTrigger);
        }

        SetStandingCollider();

        if (audioSource != null &&
            animationSound != null)
        {
            audioSource.PlayOneShot(
                animationSound,
                volume
            );
        }
    }

    private void StopCurrentAnimation()
    {
        IsAnimationPlaying = false;

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        if (animator != null)
        {
            animator.ResetTrigger(animationTrigger);

            animator.CrossFade(
                idleStateName,
                0.1f
            );
        }

        SetSittingCollider();
    }

    private void HandleOnionPlaced()
    {
        stoppedByOnion = true;

        StopRandomRoutine();
        StopCurrentAnimation();
    }

    private void HandleOnionReset()
    {
        stoppedByOnion = false;

        StopCurrentAnimation();
        StartRandomRoutine();
    }

    private void StartRandomRoutine()
    {
        if (randomRoutine != null ||
            stoppedByOnion)
        {
            return;
        }

        randomRoutine = StartCoroutine(
            RandomAnimationLoop()
        );
    }

    private void StopRandomRoutine()
    {
        if (randomRoutine == null)
        {
            return;
        }

        StopCoroutine(randomRoutine);
        randomRoutine = null;
    }

    private void SetStandingCollider()
    {
        StartColliderTransition(
            standingCenter,
            standingHeight
        );
    }

    private void SetSittingCollider()
    {
        StartColliderTransition(
            sittingCenter,
            sittingHeight
        );
    }

    private void StartColliderTransition(
        Vector3 targetCenter,
        float targetHeight)
    {
        if (shrekCollider == null)
        {
            return;
        }

        StopColliderRoutine();

        if (colliderTransitionDuration <= 0f)
        {
            ApplyColliderValues(
                targetCenter,
                targetHeight
            );

            return;
        }

        colliderRoutine = StartCoroutine(
            TransitionCollider(
                targetCenter,
                targetHeight
            )
        );
    }

    private IEnumerator TransitionCollider(
        Vector3 targetCenter,
        float targetHeight)
    {
        Vector3 startCenter =
            shrekCollider.center;

        float startHeight =
            shrekCollider.height;

        float elapsed = 0f;

        while (elapsed < colliderTransitionDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / colliderTransitionDuration
            );

            float smoothProgress =
                progress *
                progress *
                (3f - 2f * progress);

            ApplyColliderValues(
                Vector3.Lerp(
                    startCenter,
                    targetCenter,
                    smoothProgress
                ),
                Mathf.Lerp(
                    startHeight,
                    targetHeight,
                    smoothProgress
                )
            );

            yield return null;
        }

        ApplyColliderValues(
            targetCenter,
            targetHeight
        );

        colliderRoutine = null;
    }

    private void ApplyColliderValues(
        Vector3 center,
        float height)
    {
        if (shrekCollider == null)
        {
            return;
        }

        float minimumHeight =
            shrekCollider.radius * 2f;

        shrekCollider.center = center;
        shrekCollider.height = Mathf.Max(
            height,
            minimumHeight
        );
    }

    private void ApplySittingColliderImmediately()
    {
        ApplyColliderValues(
            sittingCenter,
            sittingHeight
        );
    }

    private void StopColliderRoutine()
    {
        if (colliderRoutine == null)
        {
            return;
        }

        StopCoroutine(colliderRoutine);
        colliderRoutine = null;
    }
}
