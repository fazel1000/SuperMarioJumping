using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(AudioSource))]
public class RandomShadowPass : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(0f)] private float minimumDelay = 20f;
    [SerializeField, Min(0f)] private float maximumDelay = 60f;
    [SerializeField, Min(0f)] private float shadowAppearanceDelay = 3f;
    [SerializeField, Min(0.1f)] private float movementDuration = 1.5f;

    [Header("Fan Reaction")]
    [SerializeField] private FanCreepyRotation ceilingFan;

    [Tooltip("چند ثانیه قبل از پایان حرکت سایه، افزایش سرعت فن شروع شود")]
    [SerializeField, Min(0.01f)] private float fanBoostLeadTime = 1f;

    [Tooltip("سرعت تصادفی اول فن")]
    [SerializeField, Min(0f)] private float fanBoostSpeed1 = 250f;

    [Tooltip("سرعت تصادفی دوم فن")]
    [SerializeField, Min(0f)] private float fanBoostSpeed2 = 300f;

    [Tooltip("سرعت تصادفی سوم فن")]
    [SerializeField, Min(0f)] private float fanBoostSpeed3 = 350f;

    [Tooltip("مدت برگشت نرم فن به سرعت عادی بعد از رد شدن سایه")]
    [SerializeField, Min(0.01f)] private float fanReturnDuration = 5f;

    [Header("Flag Animation Reaction")]
    [SerializeField] private Animator flagAnimator;

    [Tooltip("نام GameObject یا Animator Controller پرچم")]
    [SerializeField] private string flagAnimatorName = "Flag Controller";

    [Tooltip("چند ثانیه قبل از پایان حرکت سایه، سرعت پرچم زیاد شود")]
    [SerializeField, Min(0.01f)] private float flagBoostLeadTime = 1f;

    [Tooltip("سرعت انیمیشن پرچم هنگام عبور سایه")]
    [SerializeField, Min(0f)] private float flagBoostSpeed = 2f;

    [Tooltip("مدت برگشت نرم سرعت پرچم به حالت عادی")]
    [SerializeField, Min(0.01f)] private float flagReturnDuration = 5f;

    [Header("Random Start Points - Position + Rotation")]
    [SerializeField] private Transform startPoint1;
    [SerializeField] private Transform startPoint2;
    [SerializeField] private Transform startPoint3;
    [SerializeField] private Transform startPoint4;

    [Header("Movement From Selected Start Point")]
    [Tooltip("حرکت روی محور Local X نقطه انتخاب‌شده")]
    [SerializeField] private float horizontalDistance = 8f;

    [Tooltip("حرکت روی محور Local Y نقطه انتخاب‌شده")]
    [SerializeField] private float verticalDistance = 2f;

    [SerializeField] private AnimationCurve movementCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Random Shadow Images - 3 Slots")]
    [SerializeField] private Texture2D shadowImage1;
    [SerializeField] private Texture2D shadowImage2;
    [SerializeField] private Texture2D shadowImage3;

    [Header("Random Sounds - 3 Slots")]
    [SerializeField] private AudioClip[] shadowSounds =
        new AudioClip[3];

    [SerializeField, Range(0f, 1f)]
    private float soundVolume = 0.75f;

    [SerializeField] private Vector2 randomPitchRange =
        new Vector2(0.92f, 1.08f);

    [Header("3D Audio")]
    [SerializeField, Min(0.01f)]
    private float minimumDistance = 1f;

    [SerializeField, Min(0.01f)]
    private float maximumDistance = 15f;

    private MeshRenderer shadowRenderer;
    private AudioSource audioSource;
    private Material runtimeMaterial;
    private Coroutine loopRoutine;
    private Coroutine flagSpeedRoutine;
    private float flagNormalSpeed = 1f;

    private int lastStartPointIndex = -1;
    private int lastSoundIndex = -1;
    private int lastImageIndex = -1;
    private int lastFanBoostSpeedIndex = -1;

    private static readonly int BaseMapId =
        Shader.PropertyToID("_BaseMap");

    private static readonly int MainTexId =
        Shader.PropertyToID("_MainTex");

    private void Awake()
    {
        shadowRenderer = GetComponent<MeshRenderer>();
        audioSource = GetComponent<AudioSource>();

        if (ceilingFan == null)
        {
            ceilingFan =
                FindFirstObjectByType<FanCreepyRotation>();
        }

        FindFlagAnimator();

        if (flagAnimator != null)
            flagNormalSpeed = flagAnimator.speed;

        runtimeMaterial = shadowRenderer.material;
        shadowRenderer.enabled = false;

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0.35f;
        audioSource.rolloffMode =
            AudioRolloffMode.Logarithmic;

        audioSource.minDistance = minimumDistance;
        audioSource.maxDistance = Mathf.Max(
            maximumDistance,
            minimumDistance
        );
    }

    private void OnValidate()
    {
        maximumDelay = Mathf.Max(
            maximumDelay,
            minimumDelay
        );

        shadowAppearanceDelay = Mathf.Max(
            0f,
            shadowAppearanceDelay
        );

        movementDuration = Mathf.Max(
            0.1f,
            movementDuration
        );

        fanBoostLeadTime = Mathf.Max(
            0.01f,
            fanBoostLeadTime
        );

        fanBoostSpeed1 = Mathf.Max(
            0f,
            fanBoostSpeed1
        );

        fanBoostSpeed2 = Mathf.Max(
            0f,
            fanBoostSpeed2
        );

        fanBoostSpeed3 = Mathf.Max(
            0f,
            fanBoostSpeed3
        );

        fanReturnDuration = Mathf.Max(
            0.01f,
            fanReturnDuration
        );

        flagBoostLeadTime = Mathf.Max(
            0.01f,
            flagBoostLeadTime
        );

        flagBoostSpeed = Mathf.Max(
            0f,
            flagBoostSpeed
        );

        flagReturnDuration = Mathf.Max(
            0.01f,
            flagReturnDuration
        );

        maximumDistance = Mathf.Max(
            maximumDistance,
            minimumDistance
        );

        if (shadowSounds == null ||
            shadowSounds.Length != 3)
        {
            AudioClip[] fixedSlots =
                new AudioClip[3];

            if (shadowSounds != null)
            {
                int count = Mathf.Min(
                    3,
                    shadowSounds.Length
                );

                for (int i = 0; i < count; i++)
                    fixedSlots[i] = shadowSounds[i];
            }

            shadowSounds = fixedSlots;
        }
    }

    private void OnEnable()
    {
        if (loopRoutine == null)
            loopRoutine = StartCoroutine(ShadowLoop());
    }

    private void OnDisable()
    {
        if (loopRoutine != null)
        {
            StopCoroutine(loopRoutine);
            loopRoutine = null;
        }

        if (shadowRenderer != null)
            shadowRenderer.enabled = false;

        if (audioSource != null)
            audioSource.Stop();

        if (ceilingFan != null)
        {
            ceilingFan.ReturnFromShadowBoost(
                fanReturnDuration
            );
        }

        if (flagSpeedRoutine != null)
        {
            StopCoroutine(flagSpeedRoutine);
            flagSpeedRoutine = null;
        }

        if (flagAnimator != null)
            flagAnimator.speed = flagNormalSpeed;
    }

    private IEnumerator ShadowLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(
                    minimumDelay,
                    maximumDelay
                )
            );

            yield return PlayShadowPass();
        }
    }

    private IEnumerator PlayShadowPass()
    {
        Transform[] startPoints =
        {
            startPoint1,
            startPoint2,
            startPoint3,
            startPoint4
        };

        int selectedStartIndex =
            SelectRandomValidIndex(
                startPoints,
                lastStartPointIndex
            );

        if (selectedStartIndex < 0)
            yield break;

        lastStartPointIndex =
            selectedStartIndex;

        Transform selectedPoint =
            startPoints[selectedStartIndex];

        Vector3 startPosition =
            selectedPoint.position;

        Quaternion startRotation =
            selectedPoint.rotation;

        Vector3 endPosition =
            startPosition +
            selectedPoint.right *
            horizontalDistance +
            selectedPoint.up *
            verticalDistance;

        transform.SetPositionAndRotation(
            startPosition,
            startRotation
        );

        shadowRenderer.enabled = false;

        ApplyRandomShadowImage();

        AudioClip selectedClip =
            SelectRandomSound();

        audioSource.pitch = Random.Range(
            Mathf.Min(
                randomPitchRange.x,
                randomPitchRange.y
            ),
            Mathf.Max(
                randomPitchRange.x,
                randomPitchRange.y
            )
        );

        if (selectedClip != null)
        {
            audioSource.clip = selectedClip;
            audioSource.volume = soundVolume;
            audioSource.Play();
        }

        yield return new WaitForSeconds(
            shadowAppearanceDelay
        );

        shadowRenderer.enabled = true;

        float elapsed = 0f;
        bool fanBoostStarted = false;
        bool flagBoostStarted = false;

        float selectedFanBoostSpeed =
            SelectRandomFanBoostSpeed();

        float actualLeadTime = Mathf.Min(
            fanBoostLeadTime,
            movementDuration
        );

        float actualFlagLeadTime = Mathf.Min(
            flagBoostLeadTime,
            movementDuration
        );

        while (elapsed < movementDuration)
        {
            elapsed += Time.deltaTime;

            float remainingTime =
                movementDuration - elapsed;

            if (!fanBoostStarted &&
                ceilingFan != null &&
                remainingTime <= actualLeadTime)
            {
                fanBoostStarted = true;

                ceilingFan.BeginShadowSpeedBoost(
                    selectedFanBoostSpeed,
                    Mathf.Max(
                        0.01f,
                        remainingTime
                    )
                );
            }

            if (!flagBoostStarted &&
                flagAnimator != null &&
                remainingTime <= actualFlagLeadTime)
            {
                flagBoostStarted = true;

                StartFlagSpeedChange(
                    flagBoostSpeed,
                    Mathf.Max(
                        0.01f,
                        remainingTime
                    )
                );
            }

            float t = Mathf.Clamp01(
                elapsed / movementDuration
            );

            float curvedT =
                movementCurve.Evaluate(t);

            transform.position =
                Vector3.LerpUnclamped(
                    startPosition,
                    endPosition,
                    curvedT
                );

            transform.rotation = startRotation;

            yield return null;
        }

        transform.position = endPosition;
        transform.rotation = startRotation;
        shadowRenderer.enabled = false;

        if (ceilingFan != null)
        {
            ceilingFan.ReturnFromShadowBoost(
                fanReturnDuration
            );
        }

        if (flagAnimator != null)
        {
            StartFlagSpeedChange(
                flagNormalSpeed,
                flagReturnDuration
            );
        }

        while (audioSource.isPlaying)
            yield return null;
    }

    private void FindFlagAnimator()
    {
        if (flagAnimator != null)
            return;

        Animator[] animators = FindObjectsByType<Animator>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Animator animator in animators)
        {
            if (animator == null)
                continue;

            bool objectNameMatches =
                string.Equals(
                    animator.gameObject.name,
                    flagAnimatorName,
                    System.StringComparison.OrdinalIgnoreCase
                );

            bool controllerNameMatches =
                animator.runtimeAnimatorController != null &&
                string.Equals(
                    animator.runtimeAnimatorController.name,
                    flagAnimatorName,
                    System.StringComparison.OrdinalIgnoreCase
                );

            if (objectNameMatches || controllerNameMatches)
            {
                flagAnimator = animator;
                return;
            }
        }
    }

    private void StartFlagSpeedChange(
        float targetSpeed,
        float duration
    )
    {
        if (flagAnimator == null)
            return;

        if (flagSpeedRoutine != null)
            StopCoroutine(flagSpeedRoutine);

        flagSpeedRoutine = StartCoroutine(
            ChangeFlagSpeedSmoothly(
                Mathf.Max(0f, targetSpeed),
                Mathf.Max(0.01f, duration)
            )
        );
    }

    private IEnumerator ChangeFlagSpeedSmoothly(
        float targetSpeed,
        float duration
    )
    {
        float startSpeed = flagAnimator.speed;
        float elapsed = 0f;

        while (elapsed < duration &&
               flagAnimator != null)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            flagAnimator.speed = Mathf.Lerp(
                startSpeed,
                targetSpeed,
                t
            );

            yield return null;
        }

        if (flagAnimator != null)
            flagAnimator.speed = targetSpeed;

        flagSpeedRoutine = null;
    }

    private float SelectRandomFanBoostSpeed()
    {
        float[] speeds =
        {
            fanBoostSpeed1,
            fanBoostSpeed2,
            fanBoostSpeed3
        };

        int selectedIndex;

        do
        {
            selectedIndex = Random.Range(
                0,
                speeds.Length
            );
        }
        while (speeds.Length > 1 &&
               selectedIndex == lastFanBoostSpeedIndex);

        lastFanBoostSpeedIndex = selectedIndex;
        return speeds[selectedIndex];
    }

    private void ApplyRandomShadowImage()
    {
        Texture2D[] images =
        {
            shadowImage1,
            shadowImage2,
            shadowImage3
        };

        int selectedIndex =
            SelectRandomValidIndex(
                images,
                lastImageIndex
            );

        if (selectedIndex < 0 ||
            runtimeMaterial == null)
        {
            return;
        }

        Texture2D selectedImage =
            images[selectedIndex];

        if (runtimeMaterial.HasProperty(BaseMapId))
        {
            runtimeMaterial.SetTexture(
                BaseMapId,
                selectedImage
            );
        }

        if (runtimeMaterial.HasProperty(MainTexId))
        {
            runtimeMaterial.SetTexture(
                MainTexId,
                selectedImage
            );
        }

        lastImageIndex = selectedIndex;
    }

    private AudioClip SelectRandomSound()
    {
        int selectedIndex =
            SelectRandomValidIndex(
                shadowSounds,
                lastSoundIndex
            );

        if (selectedIndex < 0)
            return null;

        lastSoundIndex = selectedIndex;
        return shadowSounds[selectedIndex];
    }

    private int SelectRandomValidIndex<T>(
        T[] items,
        int previousIndex
    ) where T : Object
    {
        if (items == null ||
            items.Length == 0)
        {
            return -1;
        }

        int validCount = 0;

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return -1;

        for (int attempt = 0;
             attempt < 20;
             attempt++)
        {
            int candidate = Random.Range(
                0,
                items.Length
            );

            if (items[candidate] == null)
                continue;

            if (validCount == 1 ||
                candidate != previousIndex)
            {
                return candidate;
            }
        }

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                return i;
        }

        return -1;
    }
}
