using System.Collections;
using UnityEngine;

public class RandomCharacterAnimation : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator animator;

    [SerializeField]
    private string animationTrigger = "PlayRandomAnimation";

    [SerializeField]
    private string idleStateName = "Idle";

    [Min(0f)]
    [SerializeField]
    private float animationDuration = 21f;

    [Header("Required Objects")]
    [Tooltip("Drag the main TapAwayPuzzle object here")]
    [SerializeField]
    private GameObject tapAwayPuzzle;

    [Tooltip("Drag the Onion object here")]
    [SerializeField]
    private GameObject onion;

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

    private Coroutine randomRoutine;
    private bool stoppedByOnion;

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

        if (maximumDelay < minimumDelay)
        {
            maximumDelay = minimumDelay;
        }
    }

    private void OnEnable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced +=
            StopRandomAnimation;

        stoppedByOnion =
            PickupAndPlaceWithEffect.OnionPlaced;

        if (stoppedByOnion)
        {
            StopAnimationAndSound();
            return;
        }

        if (!AreRequiredObjectsActive())
        {
            StopAnimationAndSound();
        }

        randomRoutine = StartCoroutine(
            RandomAnimationLoop()
        );
    }

    private void OnDisable()
    {
        PickupAndPlaceWithEffect.OnOnionPlaced -=
            StopRandomAnimation;

        StopRoutine();
        StopAnimationAndSound();
    }

    private IEnumerator RandomAnimationLoop()
    {
        while (!stoppedByOnion)
        {
            while (
                !stoppedByOnion &&
                !AreRequiredObjectsActive())
            {
                yield return null;
            }

            if (stoppedByOnion)
            {
                yield break;
            }

            float remainingDelay = Random.Range(
                minimumDelay,
                maximumDelay
            );

            bool delayInterrupted = false;

            while (remainingDelay > 0f)
            {
                if (stoppedByOnion)
                {
                    yield break;
                }

                if (!AreRequiredObjectsActive())
                {
                    StopAnimationAndSound();
                    delayInterrupted = true;
                    break;
                }

                remainingDelay -= Time.deltaTime;
                yield return null;
            }

            if (delayInterrupted)
            {
                continue;
            }

            if (
                stoppedByOnion ||
                !AreRequiredObjectsActive())
            {
                continue;
            }

            PlayRandomAnimation();

            float soundDuration =
                animationSound != null
                    ? animationSound.length
                    : 0f;

            float remainingAnimationTime =
                Mathf.Max(
                    animationDuration,
                    soundDuration
                );

            while (remainingAnimationTime > 0f)
            {
                if (stoppedByOnion)
                {
                    yield break;
                }

                if (!AreRequiredObjectsActive())
                {
                    StopAnimationAndSound();
                    break;
                }

                remainingAnimationTime -=
                    Time.deltaTime;

                yield return null;
            }
        }
    }

    private bool AreRequiredObjectsActive()
    {
        if (
            tapAwayPuzzle == null ||
            onion == null)
        {
            return false;
        }

        return
            tapAwayPuzzle.activeInHierarchy &&
            onion.activeInHierarchy;
    }

    private void PlayRandomAnimation()
    {
        if (
            animator != null &&
            animator.isActiveAndEnabled)
        {
            animator.ResetTrigger(
                animationTrigger
            );

            animator.SetTrigger(
                animationTrigger
            );
        }

        if (
            audioSource != null &&
            animationSound != null)
        {
            audioSource.PlayOneShot(
                animationSound,
                volume
            );
        }
    }

    private void StopRandomAnimation()
    {
        stoppedByOnion = true;

        StopRoutine();
        StopAnimationAndSound();
    }

    private void StopAnimationAndSound()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        if (
            animator != null &&
            animator.isActiveAndEnabled)
        {
            animator.ResetTrigger(
                animationTrigger
            );

            animator.CrossFade(
                idleStateName,
                0.1f
            );
        }
    }

    private void StopRoutine()
    {
        if (randomRoutine == null)
        {
            return;
        }

        StopCoroutine(randomRoutine);
        randomRoutine = null;
    }
}