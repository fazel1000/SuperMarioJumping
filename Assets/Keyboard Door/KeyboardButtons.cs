using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class KeyboardButtons : MonoBehaviour
{
    [Header("Event & Audio")]
    public UnityEvent unityEvent = new UnityEvent();
    public AudioClip PressButton;
    public AudioSource audio;

    [Header("Button Animation")]
    public Camera cam;
    private float pressDepth = 0.015f;
    private float pressDuration = 0.55f;

    private bool isLocked = false;
    private Vector3 originalPosition;
    private Vector3 pressedPosition;

    void Start()
    {
        originalPosition = transform.localPosition;
        pressedPosition = originalPosition + Vector3.down * (pressDepth / 2f);
    }

    void Update()
    {
        if (isLocked) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector3 mousePos = Mouse.current.position.ReadValue();

            // بررسی معتبر بودن موقعیت موس
            if (!float.IsNaN(mousePos.x) && !float.IsNaN(mousePos.y))
            {
                Ray ray = cam.ScreenPointToRay(mousePos);
                if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
                {
                    StartCoroutine(PressAnimation());
                }
            }
        }
    }

    public void select(InputAction.CallbackContext context)
    {
        if (!context.performed || isLocked) return;

        Vector3 mousePos = Mouse.current.position.ReadValue();

        if (!float.IsNaN(mousePos.x) && !float.IsNaN(mousePos.y))
        {
            Ray ray = cam.ScreenPointToRay(mousePos);
            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
            {
                StartCoroutine(PressAnimation());
            }
        }
    }

    private IEnumerator PressAnimation()
    {
        isLocked = true;

        // اجرای Event و صدا
        unityEvent.Invoke();
        if (audio != null && PressButton != null)
            audio.PlayOneShot(PressButton);

        yield return StartCoroutine(MoveButton(originalPosition, pressedPosition, pressDuration / 2f));
        yield return StartCoroutine(MoveButton(pressedPosition, originalPosition, pressDuration / 2f));

        isLocked = false;
    }

    private IEnumerator MoveButton(Vector3 start, Vector3 end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t); // Smoothstep
            transform.localPosition = Vector3.Lerp(start, end, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = end;
    }
}
