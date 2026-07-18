using System.Collections;
using UnityEngine;

public class RandomCharacterAnimation : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string animationTrigger =
        "PlayRandomAnimation";

    [Min(0f)]
    [SerializeField] private float animationDuration = 21f;

    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip animationSound;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    [Header("Random Delay")]
    [Min(0f)]
    [SerializeField] private float minimumDelay = 30f;

    [Min(0f)]
    [SerializeField] private float maximumDelay = 120f;

    private Coroutine randomRoutine;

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
        randomRoutine = StartCoroutine(
            RandomAnimationLoop()
        );
    }

    private void OnDisable()
    {
        if (randomRoutine != null)
        {
            StopCoroutine(randomRoutine);
            randomRoutine = null;
        }
    }

    private IEnumerator RandomAnimationLoop()
    {
        while (true)
        {
            float randomDelay = Random.Range(
                minimumDelay,
                maximumDelay
            );

            yield return new WaitForSeconds(randomDelay);

            if (animator != null)
            {
                animator.ResetTrigger(animationTrigger);
                animator.SetTrigger(animationTrigger);
            }

            if (audioSource != null &&
                animationSound != null)
            {
                audioSource.PlayOneShot(
                    animationSound,
                    volume
                );
            }

            float soundDuration =
                animationSound != null
                    ? animationSound.length
                    : 0f;

            float busyDuration = Mathf.Max(
                animationDuration,
                soundDuration
            );

            yield return new WaitForSeconds(busyDuration);
        }
    }
}