using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class HauntedPaintingController : MonoBehaviour
{
    [Header("Look Detection")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Collider paintingCollider;

    [Tooltip("رویداد فقط از فاصله کمتر از این مقدار فعال می‌شود")]
    [SerializeField, Min(0.1f)] private float activationDistance = 2f;

    [Tooltip("از این زمان، آلفای تکسچر دوم شروع به کم و زیاد شدن می‌کند")]
    [SerializeField, Min(0f)] private float pulseStartLookTime = 2f;

    [Tooltip("بعد از این زمان نگاه پیوسته، کج‌شدن و افتادن شروع می‌شود")]
    [SerializeField, Min(0.1f)] private float finalTriggerLookTime = 6f;

    [SerializeField] private LayerMask lookRayMask = ~0;

    [Header("Texture Overlay Pulse")]
    [Tooltip("Renderer خود سطح عکس، نه قاب تابلو")]
    [SerializeField] private Renderer pictureRenderer;

    [SerializeField] private Texture2D hauntedTexture;

    [Tooltip("سرعت کامل‌شدن آلفای تکسچر دوم پس از 6 ثانیه")]
    [SerializeField, Min(0.05f)] private float textureFadeDuration = 0.5f;

    [SerializeField, Range(0f, 1f)] private float pulseMinimumAlpha = 0.12f;
    [SerializeField, Range(0f, 1f)] private float pulseMaximumAlpha = 0.85f;

    [Tooltip("تعداد دفعات کم و زیادشدن آلفا در هر ثانیه")]
    [SerializeField, Min(0.05f)] private float pulseCyclesPerSecond = 0.8f;

    [Tooltip("سرعت نرم برگشتن آلفا به صفر وقتی پلیر نگاهش را قطع می‌کند")]
    [SerializeField, Min(0.05f)] private float alphaReturnSpeed = 2.5f;

    [Tooltip("اگر تکسچر دوم پشت تصویر افتاد، علامت Z را برعکس کن")]
    [SerializeField] private Vector3 overlayLocalOffset =
        new Vector3(0f, 0f, -0.001f);

    [Header("Haunted Sounds")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] ambientHauntedSounds;
    [SerializeField, Min(1f)] private float ambientSoundInterval = 60f;
    [SerializeField, Min(0f)] private float ambientVolume = 1.65f;

    [SerializeField] private AudioClip longStareSound;
    [SerializeField, Min(0f)] private float longStareVolume = 3f;

    [Header("Event Sounds")]
    [SerializeField] private AudioClip tiltSound;
    [SerializeField, Min(0f)] private float tiltSoundVolume = 3f;

    [SerializeField] private AudioClip groundImpactSound;
    [SerializeField, Min(0f)] private float groundImpactVolume = 3f;

    [SerializeField, Min(0f)] private float impactSoundLeadTime = 0.3f;
    [SerializeField] private LayerMask groundDetectionMask = ~0;
    [SerializeField, Min(0.1f)] private float groundDetectionDistance = 5f;
    [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.6f;
    [SerializeField, Range(-1f, 1f)] private float minimumGroundNormalY = 0.25f;

    [Header("Tilt And Permanent Fall")]
    [SerializeField] private Rigidbody paintingRigidbody;
    [SerializeField] private float zTiltDegrees = 5f;
    [SerializeField, Min(0.05f)] private float tiltDuration = 0.5f;
    [SerializeField, Min(0f)] private float delayBeforeFall = 5f;

    [Header("Fall Physics")]
    [SerializeField, Min(0.01f)] private float massOnFall = 40f;
    [SerializeField, Min(0f)] private float linearDampingOnFall = 4f;
    [SerializeField, Min(0f)] private float angularDampingOnFall = 5f;
    [SerializeField, Min(0f)] private float fallTorque = 0f;

    [Header("Gentle Topple After Ground Impact")]
    [SerializeField] private bool enableGentleTopple = true;
    [SerializeField, Min(0f)] private float toppleDelayAfterImpact = 0.08f;

    [Tooltip("مدت اعمال نیرو به سمت محور محلی Z منفی")]
    [SerializeField, Min(0.05f)] private float toppleForceDuration = 0.7f;

    [Tooltip("قدرت نیرو به سمت محور محلی Z منفی")]
    [SerializeField, Min(0f)] private float toppleForceStrength = 8f;

    [Tooltip("ارتفاع نقطه اعمال نیرو نسبت به مرکز تابلو")]
    [SerializeField, Min(0f)] private float toppleForceHeight = 0.35f;

    [SerializeField, Min(0f)] private float toppleAngularDamping = 1f;

    [Tooltip("اگر تشخیص ایستاده‌بودن اشتباه بود، این گزینه را تغییر بده")]
    [SerializeField] private bool pictureFacesNegativeForward;

    private float currentLookTime;
    private float pulseElapsedTime;
    private float currentOverlayAlpha;

    private bool eventTriggered;
    private bool hasDropped;
    private bool impactSoundPlayed;
    private bool toppleStarted;

    private Material sourceMaterial;
    private string textureProperty;

    private GameObject overlayObject;
    private Material overlayMaterial;
    private string overlayColorProperty;
    private Color overlayBaseColor = Color.white;

    private Quaternion originalLocalRotation;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (paintingCollider == null)
            paintingCollider = GetComponentInChildren<Collider>();

        PrepareAudioSource();
        PrepareRigidbody();
        PrepareSourceMaterial();

        originalLocalRotation = transform.localRotation;
    }

    private void Start()
    {
        StartCoroutine(PlayAmbientSoundsRoutine());
    }

    private void Update()
    {
        if (hasDropped && !impactSoundPlayed)
            TryPlayImpactSoundEarly();

        if (eventTriggered)
            return;

        bool isLooking = IsPlayerLookingDirectly();

        if (isLooking)
        {
            currentLookTime += Time.deltaTime;

            if (currentLookTime >= pulseStartLookTime)
                UpdateTexturePulse();

            if (currentLookTime >= finalTriggerLookTime)
            {
                eventTriggered = true;
                StartCoroutine(HauntingSequence());
            }
        }
        else
        {
            currentLookTime = 0f;
            pulseElapsedTime = 0f;
            FadeOverlayBackToZero();
        }
    }

    private void PrepareAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    private void PrepareRigidbody()
    {
        if (paintingRigidbody == null)
            paintingRigidbody = GetComponent<Rigidbody>();

        if (paintingRigidbody == null)
            paintingRigidbody = gameObject.AddComponent<Rigidbody>();

        paintingRigidbody.isKinematic = true;
        paintingRigidbody.useGravity = false;
        paintingRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void PrepareSourceMaterial()
    {
        if (pictureRenderer == null)
            return;

        sourceMaterial = pictureRenderer.material;

        if (sourceMaterial.HasProperty("_BaseMap"))
            textureProperty = "_BaseMap";
        else if (sourceMaterial.HasProperty("_MainTex"))
            textureProperty = "_MainTex";
    }

    private bool IsPlayerLookingDirectly()
    {
        if (playerCamera == null || paintingCollider == null)
            return false;

        Vector3 closestPoint =
            paintingCollider.ClosestPoint(playerCamera.transform.position);

        if (Vector3.Distance(
                playerCamera.transform.position,
                closestPoint) > activationDistance)
        {
            return false;
        }

        Ray centerRay = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (!Physics.Raycast(
                centerRay,
                out RaycastHit hit,
                activationDistance,
                lookRayMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return hit.collider == paintingCollider ||
               hit.transform == transform ||
               hit.transform.IsChildOf(transform);
    }

    private void UpdateTexturePulse()
    {
        if (!EnsureHauntedOverlay())
            return;

        pulseElapsedTime += Time.deltaTime;

        float wave =
            (Mathf.Sin(
                pulseElapsedTime *
                pulseCyclesPerSecond *
                Mathf.PI *
                2f
            ) + 1f) * 0.5f;

        float targetAlpha = Mathf.Lerp(
            pulseMinimumAlpha,
            pulseMaximumAlpha,
            wave
        );

        SetOverlayAlpha(targetAlpha);
    }

    private void FadeOverlayBackToZero()
    {
        if (overlayMaterial == null)
            return;

        float newAlpha = Mathf.MoveTowards(
            currentOverlayAlpha,
            0f,
            alphaReturnSpeed * Time.deltaTime
        );

        SetOverlayAlpha(newAlpha);
    }

    private IEnumerator PlayAmbientSoundsRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(ambientSoundInterval);

            if (ambientHauntedSounds == null ||
                ambientHauntedSounds.Length == 0 ||
                audioSource == null)
            {
                continue;
            }

            AudioClip clip =
                ambientHauntedSounds[
                    Random.Range(0, ambientHauntedSounds.Length)
                ];

            if (clip != null)
                audioSource.PlayOneShot(clip, ambientVolume);
        }
    }

    private IEnumerator HauntingSequence()
    {
        if (audioSource != null && longStareSound != null)
            audioSource.PlayOneShot(longStareSound, longStareVolume);

        yield return StartCoroutine(
            FadeOverlayToOne(textureFadeDuration)
        );

        if (audioSource != null && tiltSound != null)
            audioSource.PlayOneShot(tiltSound, tiltSoundVolume);

        yield return StartCoroutine(TiltOnZAxis());
        yield return new WaitForSeconds(delayBeforeFall);

        DropPaintingPermanently();
    }

    private IEnumerator FadeOverlayToOne(float duration)
    {
        if (!EnsureHauntedOverlay())
            yield break;

        float startAlpha = currentOverlayAlpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            SetOverlayAlpha(
                Mathf.Lerp(startAlpha, 1f, t)
            );

            yield return null;
        }

        SetOverlayAlpha(1f);
    }

    private bool EnsureHauntedOverlay()
    {
        if (overlayObject != null && overlayMaterial != null)
            return true;

        if (pictureRenderer == null ||
            sourceMaterial == null ||
            hauntedTexture == null ||
            string.IsNullOrEmpty(textureProperty))
        {
            return false;
        }

        MeshRenderer sourceMeshRenderer =
            pictureRenderer as MeshRenderer;

        MeshFilter sourceMeshFilter =
            pictureRenderer.GetComponent<MeshFilter>();

        if (sourceMeshRenderer == null ||
            sourceMeshFilter == null ||
            sourceMeshFilter.sharedMesh == null)
        {
            Debug.LogWarning(
                "HauntedPaintingController: Picture Renderer باید MeshRenderer و MeshFilter داشته باشد.",
                this
            );
            return false;
        }

        overlayObject = new GameObject("Haunted Texture Overlay");
        overlayObject.transform.SetParent(
            pictureRenderer.transform,
            false
        );
        overlayObject.transform.localPosition = overlayLocalOffset;
        overlayObject.transform.localRotation = Quaternion.identity;
        overlayObject.transform.localScale = Vector3.one;

        MeshFilter overlayFilter =
            overlayObject.AddComponent<MeshFilter>();

        overlayFilter.sharedMesh = sourceMeshFilter.sharedMesh;

        MeshRenderer overlayRenderer =
            overlayObject.AddComponent<MeshRenderer>();

        overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        overlayRenderer.receiveShadows = false;
        overlayRenderer.lightProbeUsage = LightProbeUsage.Off;
        overlayRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;

        overlayRenderer.sortingOrder =
            sourceMeshRenderer.sortingOrder + 1;

        overlayMaterial = new Material(sourceMaterial);
        overlayMaterial.name =
            sourceMaterial.name + " Haunted Overlay";

        overlayMaterial.SetTexture(
            textureProperty,
            hauntedTexture
        );

        ConfigureAsTransparent(overlayMaterial);

        if (overlayMaterial.HasProperty("_BaseColor"))
            overlayColorProperty = "_BaseColor";
        else if (overlayMaterial.HasProperty("_Color"))
            overlayColorProperty = "_Color";
        else
            return false;

        overlayBaseColor =
            overlayMaterial.GetColor(overlayColorProperty);

        overlayRenderer.material = overlayMaterial;
        SetOverlayAlpha(0f);

        return true;
    }

    private static void ConfigureAsTransparent(Material material)
    {
        material.SetOverrideTag("RenderType", "Transparent");

        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat(
                "_SrcBlend",
                (float)BlendMode.SrcAlpha
            );
            material.SetFloat(
                "_DstBlend",
                (float)BlendMode.OneMinusSrcAlpha
            );
            material.SetFloat("_ZWrite", 0f);

            material.EnableKeyword(
                "_SURFACE_TYPE_TRANSPARENT"
            );
            material.DisableKeyword(
                "_ALPHAPREMULTIPLY_ON"
            );

            material.renderQueue =
                (int)RenderQueue.Transparent;
        }
        else if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 2f);
            material.SetInt(
                "_SrcBlend",
                (int)BlendMode.SrcAlpha
            );
            material.SetInt(
                "_DstBlend",
                (int)BlendMode.OneMinusSrcAlpha
            );
            material.SetInt("_ZWrite", 0);

            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword(
                "_ALPHAPREMULTIPLY_ON"
            );

            material.renderQueue =
                (int)RenderQueue.Transparent;
        }
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (overlayMaterial == null ||
            string.IsNullOrEmpty(overlayColorProperty))
        {
            return;
        }

        currentOverlayAlpha = Mathf.Clamp01(alpha);

        Color color = overlayBaseColor;
        color.a = currentOverlayAlpha;

        overlayMaterial.SetColor(
            overlayColorProperty,
            color
        );
    }

    private IEnumerator TiltOnZAxis()
    {
        Quaternion targetRotation =
            originalLocalRotation *
            Quaternion.Euler(0f, 0f, zTiltDegrees);

        float elapsed = 0f;

        while (elapsed < tiltDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / tiltDuration)
            );

            transform.localRotation = Quaternion.Slerp(
                originalLocalRotation,
                targetRotation,
                t
            );

            yield return null;
        }

        transform.localRotation = targetRotation;
    }

    private void DropPaintingPermanently()
    {
        if (paintingRigidbody == null)
            return;

        transform.SetParent(null, true);

        paintingRigidbody.mass = massOnFall;
        paintingRigidbody.linearDamping =
            linearDampingOnFall;
        paintingRigidbody.angularDamping =
            angularDampingOnFall;

        paintingRigidbody.isKinematic = false;
        paintingRigidbody.useGravity = true;
        paintingRigidbody.linearVelocity = Vector3.zero;
        paintingRigidbody.angularVelocity = Vector3.zero;
        paintingRigidbody.WakeUp();

        hasDropped = true;

        if (fallTorque > 0f)
        {
            paintingRigidbody.AddTorque(
                transform.forward * fallTorque,
                ForceMode.Impulse
            );
        }
    }

    private void TryPlayImpactSoundEarly()
    {
        if (paintingRigidbody == null ||
            paintingCollider == null ||
            groundImpactSound == null ||
            audioSource == null)
        {
            return;
        }

        float downwardSpeed =
            -paintingRigidbody.linearVelocity.y;

        if (downwardSpeed < minimumImpactSpeed)
            return;

        Bounds bounds = paintingCollider.bounds;

        float castRadius = Mathf.Max(
            0.02f,
            Mathf.Min(
                bounds.extents.x,
                bounds.extents.z
            ) * 0.25f
        );

        if (!Physics.SphereCast(
                bounds.center,
                castRadius,
                Vector3.down,
                out RaycastHit hit,
                groundDetectionDistance,
                groundDetectionMask,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

        if (hit.collider == paintingCollider ||
            hit.transform == transform ||
            hit.transform.IsChildOf(transform))
        {
            return;
        }

        float distanceToGround = Mathf.Max(
            0f,
            hit.distance - bounds.extents.y
        );

        float gravity = Mathf.Abs(Physics.gravity.y);
        float timeToImpact;

        if (gravity > 0.001f)
        {
            float discriminant =
                downwardSpeed * downwardSpeed +
                2f * gravity * distanceToGround;

            timeToImpact =
                (-downwardSpeed +
                 Mathf.Sqrt(discriminant)) /
                gravity;
        }
        else
        {
            timeToImpact =
                distanceToGround / downwardSpeed;
        }

        if (timeToImpact <= impactSoundLeadTime)
            PlayGroundImpactSound();
    }

    private void PlayGroundImpactSound()
    {
        if (impactSoundPlayed ||
            groundImpactSound == null ||
            audioSource == null)
        {
            return;
        }

        impactSoundPlayed = true;

        audioSource.PlayOneShot(
            groundImpactSound,
            groundImpactVolume
        );
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!hasDropped)
            return;

        if (collision.relativeVelocity.magnitude <
            minimumImpactSpeed)
        {
            return;
        }

        bool groundLikeContact = false;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y >= minimumGroundNormalY)
            {
                groundLikeContact = true;
                break;
            }
        }

        if (!groundLikeContact)
            return;

        PlayGroundImpactSound();

        if (enableGentleTopple &&
            !toppleStarted &&
            IsPaintingStillStanding())
        {
            toppleStarted = true;
            StartCoroutine(ApplyGentleToppleForce());
        }
    }

    private bool IsPaintingStillStanding()
    {
        if (pictureRenderer == null)
            return true;

        Vector3 pictureNormal =
            pictureFacesNegativeForward
                ? -pictureRenderer.transform.forward
                : pictureRenderer.transform.forward;

        float facingUpOrDown = Mathf.Abs(
            Vector3.Dot(
                pictureNormal,
                Vector3.up
            )
        );

        return facingUpOrDown < 0.65f;
    }

    private IEnumerator ApplyGentleToppleForce()
    {
        yield return new WaitForSeconds(
            toppleDelayAfterImpact
        );

        if (paintingRigidbody == null ||
            paintingRigidbody.isKinematic)
        {
            yield break;
        }

        float previousAngularDamping =
            paintingRigidbody.angularDamping;

        paintingRigidbody.angularDamping =
            toppleAngularDamping;

        float elapsed = 0f;

        while (elapsed < toppleForceDuration &&
               paintingRigidbody != null &&
               !paintingRigidbody.isKinematic)
        {
            Vector3 negativeLocalZ =
                -transform.forward;

            Vector3 forcePosition =
                paintingRigidbody.worldCenterOfMass +
                transform.up * toppleForceHeight;

            paintingRigidbody.AddForceAtPosition(
                negativeLocalZ *
                toppleForceStrength,
                forcePosition,
                ForceMode.Acceleration
            );

            if (Vector3.Dot(
                    negativeLocalZ,
                    Vector3.down) >= 0.96f)
            {
                break;
            }

            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (paintingRigidbody != null &&
            !paintingRigidbody.isKinematic)
        {
            paintingRigidbody.angularDamping =
                previousAngularDamping;
        }
    }

    private void OnDestroy()
    {
        if (overlayMaterial != null)
            Destroy(overlayMaterial);
    }
}
