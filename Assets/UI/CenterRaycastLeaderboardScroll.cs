using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CenterRaycastLeaderboardScroll : MonoBehaviour
{
    [Header("References")]
    [Tooltip("دوربین واقعی پلیر؛ Main Camera را قرار بده، نه Camera Shot")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("Scroll Rect لیدربورد")]
    [SerializeField] private ScrollRect leaderboardScrollRect;

    [Tooltip("Box Collider روی LeaderboardPanel")]
    [SerializeField] private Collider leaderboardHitbox;

    [Header("Raycast")]
    [Min(0.1f)]
    [SerializeField] private float maxRayDistance = 8f;

    [Header("Mouse Wheel")]
    [Min(0.001f)]
    [SerializeField] private float scrollSpeed = 0.12f;

    [Header("Left Mouse Drag")]
    [Tooltip("وقتی مرکز دوربین روی لیدربورد است، با نگه‌داشتن کلیک چپ و حرکت عمودی ماوس اسکرول می‌کند")]
    [SerializeField] private bool enableCenterDrag = true;

    [Min(0.01f)]
    [SerializeField] private float dragSensitivity = 1f;

    [Header("Auto Fit Box Collider")]
    [Tooltip("اندازه Box Collider را خودکار با RectTransform پنل برابر می‌کند")]
    [SerializeField] private bool autoFitBoxCollider = true;

    [Min(0.01f)]
    [SerializeField] private float hitboxDepth = 20f;

    private bool isDragging;

    private void Awake()
    {
        ResolveReferences();
        ConfigureScrollRect();
        FitHitboxToPanel();
    }

    private void Start()
    {
        ResolveReferences();
        ConfigureScrollRect();
        FitHitboxToPanel();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (Application.isPlaying)
        {
            FitHitboxToPanel();
        }
    }

    private void Update()
    {
        if (playerCamera == null ||
            leaderboardScrollRect == null ||
            leaderboardHitbox == null)
        {
            return;
        }

        bool isLookingAtBoard =
            IsLookingAtLeaderboard();

        HandleMouseWheel(isLookingAtBoard);
        HandleLeftMouseDrag(isLookingAtBoard);
    }

    private void ResolveReferences()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (leaderboardScrollRect == null)
        {
            leaderboardScrollRect =
                GetComponentInChildren<ScrollRect>(true);
        }

        if (leaderboardHitbox == null)
        {
            leaderboardHitbox =
                GetComponent<Collider>();
        }
    }

    private void ConfigureScrollRect()
    {
        if (leaderboardScrollRect == null)
        {
            return;
        }

        leaderboardScrollRect.horizontal = false;
        leaderboardScrollRect.vertical = true;
    }

    private void HandleMouseWheel(
        bool isLookingAtBoard)
    {
        if (!isLookingAtBoard)
        {
            return;
        }

        float wheelDelta =
            ReadMouseWheelDelta();

        if (Mathf.Approximately(
                wheelDelta,
                0f))
        {
            return;
        }

        float newPosition =
            leaderboardScrollRect
                .verticalNormalizedPosition +
            wheelDelta *
            scrollSpeed;

        leaderboardScrollRect
            .verticalNormalizedPosition =
            Mathf.Clamp01(newPosition);
    }

    private void HandleLeftMouseDrag(
        bool isLookingAtBoard)
    {
        if (!enableCenterDrag)
        {
            return;
        }

        if (WasLeftMousePressedThisFrame() &&
            isLookingAtBoard)
        {
            isDragging = true;
        }

        if (WasLeftMouseReleasedThisFrame())
        {
            isDragging = false;
        }

        if (!isDragging ||
            !IsLeftMousePressed())
        {
            return;
        }

        float pointerDeltaY =
            ReadPointerDeltaY();

        if (Mathf.Approximately(
                pointerDeltaY,
                0f))
        {
            return;
        }

        RectTransform content =
            leaderboardScrollRect.content;

        RectTransform viewport =
            leaderboardScrollRect.viewport;

        if (content == null ||
            viewport == null)
        {
            return;
        }

        float scrollableHeight =
            Mathf.Max(
                1f,
                content.rect.height -
                viewport.rect.height
            );

        float normalizedDelta =
            pointerDeltaY *
            dragSensitivity /
            scrollableHeight;

        leaderboardScrollRect
            .verticalNormalizedPosition =
            Mathf.Clamp01(
                leaderboardScrollRect
                    .verticalNormalizedPosition +
                normalizedDelta
            );
    }

    private bool IsLookingAtLeaderboard()
    {
        Ray centerRay =
            playerCamera.ViewportPointToRay(
                new Vector3(
                    0.5f,
                    0.5f,
                    0f
                )
            );

        return leaderboardHitbox.Raycast(
            centerRay,
            out _,
            maxRayDistance
        );
    }

    private void FitHitboxToPanel()
    {
        if (!autoFitBoxCollider ||
            leaderboardHitbox == null)
        {
            return;
        }

        BoxCollider boxCollider =
            leaderboardHitbox as BoxCollider;

        RectTransform panelRect =
            leaderboardHitbox.GetComponent<
                RectTransform
            >();

        if (boxCollider == null ||
            panelRect == null)
        {
            return;
        }

        Rect rect = panelRect.rect;

        boxCollider.center =
            new Vector3(
                rect.center.x,
                rect.center.y,
                0f
            );

        boxCollider.size =
            new Vector3(
                Mathf.Max(1f, rect.width),
                Mathf.Max(1f, rect.height),
                hitboxDepth
            );
    }

    private float ReadMouseWheelDelta()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            float rawDelta =
                Mouse.current.scroll
                    .ReadValue().y;

            if (Mathf.Abs(rawDelta) > 1f)
            {
                rawDelta /= 120f;
            }

            return rawDelta;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mouseScrollDelta.y;
#else
        return 0f;
#endif
    }

    private bool WasLeftMousePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton
                .wasPressedThisFrame;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    private bool WasLeftMouseReleasedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton
                .wasReleasedThisFrame;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonUp(0);
#else
        return false;
#endif
    }

    private bool IsLeftMousePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton
                .isPressed;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#else
        return false;
#endif
    }

    private float ReadPointerDeltaY()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.delta
                .ReadValue().y;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxisRaw("Mouse Y");
#else
        return 0f;
#endif
    }
}