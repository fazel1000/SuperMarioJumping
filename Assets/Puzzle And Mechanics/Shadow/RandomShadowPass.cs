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
    [SerializeField] private AudioClip[] shadowSounds = new AudioClip[3];
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.75f;
    [SerializeField] private Vector2 randomPitchRange =
        new Vector2(0.92f, 1.08f);

    [Header("3D Audio")]
    [SerializeField, Min(0.01f)] private float minimumDistance = 1f;
    [SerializeField, Min(0.01f)] private float maximumDistance = 15f;

    private MeshRenderer shadowRenderer;
    private AudioSource audioSource;
    private Material runtimeMaterial;
    private Coroutine loopRoutine;

    private int lastStartPointIndex = -1;
    private int lastSoundIndex = -1;
    private int lastImageIndex = -1;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    private void Awake()
    {
        shadowRenderer = GetComponent<MeshRenderer>();
        audioSource = GetComponent<AudioSource>();

        runtimeMaterial = shadowRenderer.material;
        shadowRenderer.enabled = false;

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0.35f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = minimumDistance;
        audioSource.maxDistance = Mathf.Max(maximumDistance, minimumDistance);
    }

    private void OnValidate()
    {
        maximumDelay = Mathf.Max(maximumDelay, minimumDelay);
        shadowAppearanceDelay = Mathf.Max(0f, shadowAppearanceDelay);
        movementDuration = Mathf.Max(0.1f, movementDuration);
        maximumDistance = Mathf.Max(maximumDistance, minimumDistance);

        if (shadowSounds == null || shadowSounds.Length != 3)
        {
            AudioClip[] fixedSlots = new AudioClip[3];

            if (shadowSounds != null)
            {
                int count = Mathf.Min(3, shadowSounds.Length);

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
    }

    private IEnumerator ShadowLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minimumDelay, maximumDelay)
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

        int selectedStartIndex = SelectRandomValidIndex(
            startPoints,
            lastStartPointIndex
        );

        if (selectedStartIndex < 0)
            yield break;

        lastStartPointIndex = selectedStartIndex;

        Transform selectedPoint = startPoints[selectedStartIndex];

        Vector3 startPosition = selectedPoint.position;
        Quaternion startRotation = selectedPoint.rotation;

        Vector3 endPosition =
            startPosition +
            selectedPoint.right * horizontalDistance +
            selectedPoint.up * verticalDistance;

        transform.SetPositionAndRotation(
            startPosition,
            startRotation
        );

        shadowRenderer.enabled = false;

        ApplyRandomShadowImage();

        AudioClip selectedClip = SelectRandomSound();

        audioSource.pitch = Random.Range(
            Mathf.Min(randomPitchRange.x, randomPitchRange.y),
            Mathf.Max(randomPitchRange.x, randomPitchRange.y)
        );

        if (selectedClip != null)
        {
            audioSource.clip = selectedClip;
            audioSource.volume = soundVolume;
            audioSource.Play();
        }

        yield return new WaitForSeconds(shadowAppearanceDelay);

        shadowRenderer.enabled = true;

        float elapsed = 0f;

        while (elapsed < movementDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / movementDuration);
            float curvedT = movementCurve.Evaluate(t);

            transform.position = Vector3.LerpUnclamped(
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

        while (audioSource.isPlaying)
            yield return null;
    }

    private void ApplyRandomShadowImage()
    {
        Texture2D[] images =
        {
            shadowImage1,
            shadowImage2,
            shadowImage3
        };

        int selectedIndex = SelectRandomValidIndex(
            images,
            lastImageIndex
        );

        if (selectedIndex < 0 || runtimeMaterial == null)
            return;

        Texture2D selectedImage = images[selectedIndex];

        if (runtimeMaterial.HasProperty(BaseMapId))
            runtimeMaterial.SetTexture(BaseMapId, selectedImage);

        if (runtimeMaterial.HasProperty(MainTexId))
            runtimeMaterial.SetTexture(MainTexId, selectedImage);

        lastImageIndex = selectedIndex;
    }

    private AudioClip SelectRandomSound()
    {
        int selectedIndex = SelectRandomValidIndex(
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
        if (items == null || items.Length == 0)
            return -1;

        int validCount = 0;

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return -1;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            int candidate = Random.Range(0, items.Length);

            if (items[candidate] == null)
                continue;

            if (validCount == 1 || candidate != previousIndex)
                return candidate;
        }

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                return i;
        }

        return -1;
    }
}
