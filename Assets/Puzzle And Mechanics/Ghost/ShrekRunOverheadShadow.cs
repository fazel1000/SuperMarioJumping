using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public class ShrekRunOverheadShadowV9 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator shrekAnimator;
    [SerializeField] private Transform playerView;

    [Header("Animator State")]
    [SerializeField] private string runStateName = "Shrek 1_Shrek_Run";
    [SerializeField] private int animatorLayer = 0;

    [Header("Timing")]
    [SerializeField] private Vector2 delayRange = new Vector2(2f, 6f);
    [SerializeField] private Vector2 visibleDurationRange = new Vector2(2f, 4f);
    [SerializeField] private Vector2 fadeInDurationRange = new Vector2(1.5f, 1.5f);
    [SerializeField] private Vector2 fadeOutDurationRange = new Vector2(1.5f, 1.5f);

    [Header("Follow Player - Y Only")]
    [Tooltip("Only Local Rotation Y changes. Position and Rotation X/Z are never changed.")]
    [SerializeField] private bool followPlayerOnY = true;

    [Tooltip("How fast Ghost turns toward Player, in degrees per second.")]
    [SerializeField] private float yFollowSpeed = 360f;

    [Header("Ghost Audio")]
    [Tooltip("AudioSource placed on the Ghost. If empty, the script tries GetComponent<AudioSource>().")]
    [SerializeField] private AudioSource ghostAudioSource;

    [Tooltip("Drag the Ghost sound clip here.")]
    [SerializeField] private AudioClip ghostSound;

    [Range(0f, 1f)]
    [Tooltip("Maximum volume multiplier. Audio volume follows Ghost alpha smoothly.")]
    [SerializeField] private float maximumVolume = 1f;

    [Header("Alpha")]
    [Range(0f, 1f)]
    [SerializeField] private float maximumAlpha = 1f;

    [Header("Optional Random Images")]
    [Tooltip("Leave all empty to keep the current material texture.")]
    [SerializeField] private Texture2D shadowImage1;
    [SerializeField] private Texture2D shadowImage2;
    [SerializeField] private Texture2D shadowImage3;

    private MeshRenderer shadowRenderer;
    private Material runtimeMaterial;

    private Coroutine loopRoutine;
    private Coroutine exitFadeRoutine;

    private bool wasRunActive;
    private bool runActiveCached;
    private int lastImageIndex = -1;

    private int runShortHash;
    private int runFullHash;
    private int colorPropertyId = -1;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    private void Awake()
    {
        if (shrekAnimator == null)
            shrekAnimator = GetComponentInParent<Animator>();

        CacheStateHashes();

        shadowRenderer = GetComponent<MeshRenderer>();
        runtimeMaterial = shadowRenderer.material;

        if (ghostAudioSource == null)
            ghostAudioSource = GetComponent<AudioSource>();

        if (ghostAudioSource != null)
        {
            if (ghostSound != null)
                ghostAudioSource.clip = ghostSound;

            ghostAudioSource.volume = 0f;
            ghostAudioSource.Stop();
        }

        if (runtimeMaterial.HasProperty(BaseColorId))
            colorPropertyId = BaseColorId;
        else if (runtimeMaterial.HasProperty(ColorId))
            colorPropertyId = ColorId;
        else
            Debug.LogWarning(
                "ShrekRunOverheadShadowV9: Material has no _BaseColor or _Color property, so alpha fading cannot work.",
                this
            );

        SetAlpha(0f);
        shadowRenderer.enabled = false;
    }

    private void Update()
    {
        runActiveCached = IsRunActive();

        if (runActiveCached && !wasRunActive)
            StartLoop();
        else if (!runActiveCached && wasRunActive)
            StopLoopAndFade();

        wasRunActive = runActiveCached;
    }

    private void LateUpdate()
    {
        if (runActiveCached)
            RotateOnlyYToPlayer();
    }

    private void RotateOnlyYToPlayer()
    {
        if (!followPlayerOnY || playerView == null || transform.parent == null)
            return;

        // Convert Player direction into the Ghost parent's local space.
        Vector3 worldDirection = playerView.position - transform.position;
        worldDirection.y = 0f;

        if (worldDirection.sqrMagnitude < 0.0001f)
            return;

        Vector3 localDirection =
            transform.parent.InverseTransformDirection(worldDirection.normalized);

        // Ghost's visible/front direction is +X.
        // This computes the Y angle needed for local +X to point at Player.
        float targetLocalY =
            Mathf.Atan2(-localDirection.z, localDirection.x) * Mathf.Rad2Deg - 90f;

        Vector3 localEuler = transform.localEulerAngles;

        // ONLY Y changes. X and Z stay exactly as they are.
        localEuler.y = Mathf.MoveTowardsAngle(
            localEuler.y,
            targetLocalY,
            yFollowSpeed * Time.deltaTime
        );

        transform.localEulerAngles = localEuler;
    }

    private void CacheStateHashes()
    {
        string shortName = runStateName;

        int dot = shortName.LastIndexOf('.');
        if (dot >= 0)
            shortName = shortName.Substring(dot + 1);

        runShortHash = Animator.StringToHash(shortName);
        runFullHash = Animator.StringToHash("Base Layer." + shortName);
    }

    private void StartLoop()
    {
        if (exitFadeRoutine != null)
        {
            StopCoroutine(exitFadeRoutine);
            exitFadeRoutine = null;
        }

        if (loopRoutine != null)
            StopCoroutine(loopRoutine);

        SetAlpha(0f);
        shadowRenderer.enabled = false;

        loopRoutine = StartCoroutine(ShadowLoop());
    }

    private void StopLoopAndFade()
    {
        if (loopRoutine != null)
        {
            StopCoroutine(loopRoutine);
            loopRoutine = null;
        }

        if (exitFadeRoutine != null)
            StopCoroutine(exitFadeRoutine);

        if (shadowRenderer.enabled)
        {
            exitFadeRoutine = StartCoroutine(
                FadeOutAndDisable(RandomRange(fadeOutDurationRange), false)
            );
        }
        else
        {
            SetAlpha(0f);
        }
    }

    private IEnumerator ShadowLoop()
    {
        while (IsRunActive())
        {
            yield return WaitWhileRunActive(RandomRange(delayRange));

            if (!IsRunActive())
                yield break;

            ApplyRandomImage();

            SetAlpha(0f);
            shadowRenderer.enabled = true;
            StartGhostAudio();

            yield return FadeTo(
                maximumAlpha,
                RandomRange(fadeInDurationRange),
                true
            );

            if (!IsRunActive())
                yield break;

            yield return WaitWhileRunActive(
                RandomRange(visibleDurationRange)
            );

            if (!IsRunActive())
                yield break;

            yield return FadeOutAndDisable(
                RandomRange(fadeOutDurationRange),
                true
            );
        }

        loopRoutine = null;
    }

    private IEnumerator WaitWhileRunActive(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!IsRunActive())
                yield break;

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator FadeTo(float targetAlpha, float duration, bool requireRun)
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            yield break;

        float startAlpha = GetAlpha();

        if (duration <= 0.001f)
        {
            SetAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (requireRun && !IsRunActive())
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    private IEnumerator FadeOutAndDisable(float duration, bool requireRun)
    {
        yield return FadeTo(0f, duration, requireRun);

        SetAlpha(0f);
        shadowRenderer.enabled = false;
        StopGhostAudio();

        if (!requireRun)
            exitFadeRoutine = null;
    }

    private bool IsRunActive()
    {
        if (shrekAnimator == null || !shrekAnimator.isActiveAndEnabled)
            return false;

        AnimatorStateInfo current =
            shrekAnimator.GetCurrentAnimatorStateInfo(animatorLayer);

        bool currentRun = IsRunState(current);

        if (!shrekAnimator.IsInTransition(animatorLayer))
            return currentRun;

        AnimatorStateInfo next =
            shrekAnimator.GetNextAnimatorStateInfo(animatorLayer);

        bool nextRun = IsRunState(next);

        if (nextRun)
            return true;

        if (currentRun && !nextRun)
            return false;

        return currentRun;
    }

    private bool IsRunState(AnimatorStateInfo info)
    {
        return
            info.shortNameHash == runShortHash ||
            info.fullPathHash == runFullHash;
    }

    private void ApplyRandomImage()
    {
        if (runtimeMaterial == null)
            return;

        int validCount = 0;

        if (shadowImage1 != null) validCount++;
        if (shadowImage2 != null) validCount++;
        if (shadowImage3 != null) validCount++;

        if (validCount == 0)
            return;

        int selectedIndex = ChooseRandomImageIndex(validCount);
        Texture2D selectedImage = GetImageByIndex(selectedIndex);

        if (selectedImage == null)
            return;

        if (runtimeMaterial.HasProperty(BaseMapId))
            runtimeMaterial.SetTexture(BaseMapId, selectedImage);

        if (runtimeMaterial.HasProperty(MainTexId))
            runtimeMaterial.SetTexture(MainTexId, selectedImage);

        lastImageIndex = selectedIndex;
    }

    private int ChooseRandomImageIndex(int validCount)
    {
        if (validCount == 1)
        {
            if (shadowImage1 != null) return 0;
            if (shadowImage2 != null) return 1;
            return 2;
        }

        int selectedIndex = -1;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            int candidate = Random.Range(0, 3);

            if (candidate == lastImageIndex)
                continue;

            if (GetImageByIndex(candidate) != null)
            {
                selectedIndex = candidate;
                break;
            }
        }

        if (selectedIndex >= 0)
            return selectedIndex;

        if (shadowImage1 != null && lastImageIndex != 0) return 0;
        if (shadowImage2 != null && lastImageIndex != 1) return 1;
        if (shadowImage3 != null && lastImageIndex != 2) return 2;

        if (shadowImage1 != null) return 0;
        if (shadowImage2 != null) return 1;
        return 2;
    }

    private Texture2D GetImageByIndex(int index)
    {
        switch (index)
        {
            case 0: return shadowImage1;
            case 1: return shadowImage2;
            case 2: return shadowImage3;
            default: return null;
        }
    }

    private void StartGhostAudio()
    {
        if (ghostAudioSource == null || ghostAudioSource.clip == null)
            return;

        ghostAudioSource.volume = 0f;

        if (!ghostAudioSource.isPlaying)
            ghostAudioSource.Play();
    }

    private void StopGhostAudio()
    {
        if (ghostAudioSource == null)
            return;

        ghostAudioSource.volume = 0f;

        if (ghostAudioSource.isPlaying)
            ghostAudioSource.Stop();
    }

    private float GetAlpha()
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            return 0f;

        return runtimeMaterial.GetColor(colorPropertyId).a;
    }

    private void SetAlpha(float value)
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            return;

        Color color = runtimeMaterial.GetColor(colorPropertyId);
        color.a = Mathf.Clamp01(value);

        runtimeMaterial.SetColor(colorPropertyId, color);

        if (ghostAudioSource != null)
            ghostAudioSource.volume = Mathf.Clamp01(value) * maximumVolume;
    }

    private static float RandomRange(Vector2 range)
    {
        return Random.Range(
            Mathf.Min(range.x, range.y),
            Mathf.Max(range.x, range.y)
        );
    }

    private void OnDisable()
    {
        if (loopRoutine != null)
            StopCoroutine(loopRoutine);

        if (exitFadeRoutine != null)
            StopCoroutine(exitFadeRoutine);

        if (shadowRenderer != null)
        {
            SetAlpha(0f);
            shadowRenderer.enabled = false;
        }

        StopGhostAudio();

        loopRoutine = null;
        exitFadeRoutine = null;
        wasRunActive = false;
        runActiveCached = false;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }
}