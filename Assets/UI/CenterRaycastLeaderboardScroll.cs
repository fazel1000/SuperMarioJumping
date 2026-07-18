using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CenterRaycastLeaderboardScroll : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;
    [SerializeField] private ScrollRect leaderboardScrollRect;
    [SerializeField] private Scrollbar verticalScrollbar;

    [Header("Scroll Settings")]
    [Range(0.01f, 0.5f)]
    [SerializeField] private float wheelScrollSpeed = 0.12f;

    [Range(0.001f, 0.1f)]
    [SerializeField] private float dragSpeed = 0.02f;

    public static bool IsDraggingScrollbar { get; private set; }

    private readonly List<RaycastResult> raycastResults =
        new List<RaycastResult>();

    private bool isDragging;

    private void Awake()
    {
        if (graphicRaycaster == null)
        {
            graphicRaycaster =
                GetComponent<GraphicRaycaster>();
        }

        if (leaderboardScrollRect == null)
        {
            leaderboardScrollRect =
                GetComponentInChildren<ScrollRect>(true);
        }

        if (
            verticalScrollbar == null &&
            leaderboardScrollRect != null
        )
        {
            verticalScrollbar =
                leaderboardScrollRect.verticalScrollbar;
        }
    }

    private void Update()
    {
        if (
            graphicRaycaster == null ||
            leaderboardScrollRect == null ||
            EventSystem.current == null
        )
        {
            return;
        }

        HandleMouseWheel();
        HandleScrollbarDrag();
    }

    private void HandleMouseWheel()
    {
        float mouseWheel = Input.mouseScrollDelta.y;

        if (Mathf.Approximately(mouseWheel, 0f))
        {
            return;
        }

        if (!IsCenterOverLeaderboard())
        {
            return;
        }

        leaderboardScrollRect.verticalNormalizedPosition =
            Mathf.Clamp01(
                leaderboardScrollRect
                    .verticalNormalizedPosition +
                mouseWheel * wheelScrollSpeed
            );
    }

    private void HandleScrollbarDrag()
    {
        if (verticalScrollbar == null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            isDragging =
                IsCenterOverVerticalScrollbar();

            IsDraggingScrollbar = isDragging;
        }

        if (
            isDragging &&
            Input.GetMouseButton(0)
        )
        {
            float mouseMovementY =
                Input.GetAxisRaw("Mouse Y");

            float direction = 1f;

            if (
                verticalScrollbar.direction ==
                Scrollbar.Direction.TopToBottom
            )
            {
                direction = -1f;
            }

            verticalScrollbar.value =
                Mathf.Clamp01(
                    verticalScrollbar.value +
                    mouseMovementY *
                    dragSpeed *
                    direction
                );
        }

        if (Input.GetMouseButtonUp(0))
        {
            StopDragging();
        }
    }

    private bool IsCenterOverLeaderboard()
    {
        RaycastFromScreenCenter();

        foreach (RaycastResult result in raycastResults)
        {
            Transform hitTransform =
                result.gameObject.transform;

            if (
                hitTransform ==
                leaderboardScrollRect.transform ||
                hitTransform.IsChildOf(
                    leaderboardScrollRect.transform
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    private bool IsCenterOverVerticalScrollbar()
    {
        RaycastFromScreenCenter();

        foreach (RaycastResult result in raycastResults)
        {
            Transform hitTransform =
                result.gameObject.transform;

            if (
                hitTransform ==
                verticalScrollbar.transform ||
                hitTransform.IsChildOf(
                    verticalScrollbar.transform
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    private void RaycastFromScreenCenter()
    {
        PointerEventData pointerData =
            new PointerEventData(EventSystem.current);

        pointerData.position =
            new Vector2(
                Screen.width * 0.5f,
                Screen.height * 0.5f
            );

        raycastResults.Clear();

        graphicRaycaster.Raycast(
            pointerData,
            raycastResults
        );
    }

    private void StopDragging()
    {
        isDragging = false;
        IsDraggingScrollbar = false;
    }

    private void OnDisable()
    {
        StopDragging();
    }
}