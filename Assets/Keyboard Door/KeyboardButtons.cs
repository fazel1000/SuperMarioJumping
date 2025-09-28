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
    private float pressDepth = 0.037f;    // عمق فشار دکمه
    private float pressDuration = 0.55f;  // زمان رفت و برگشت کل انیمیشن

    private bool isLocked = false;       // قفل دکمه برای جلوگیری از فشار همزمان
    private Vector3 originalPosition;    // موقعیت اولیه دکمه
    private Vector3 pressedPosition;     // موقعیت بعد از فشار

    void Start()
    {
        originalPosition = transform.localPosition;
        pressedPosition = originalPosition + Vector3.down * (pressDepth / 2f); // نصف عمق
    }

    void Update()
    {
        if (isLocked) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
            {
                StartCoroutine(PressAnimation());
            }
        }
    }

    public void select(InputAction.CallbackContext context)
    {
        if (!context.performed || isLocked) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
        {
            StartCoroutine(PressAnimation());
        }
    }

    private IEnumerator PressAnimation()
    {
        isLocked = true;

        // اجرای Event و صدا
        unityEvent.Invoke();
        if (audio != null && PressButton != null)
            audio.PlayOneShot(PressButton);

        // حرکت به سمت داخل با Ease In/Out
        yield return StartCoroutine(MoveButton(originalPosition, pressedPosition, pressDuration / 2f));

        // حرکت به سمت بیرون با Ease In/Out
        yield return StartCoroutine(MoveButton(pressedPosition, originalPosition, pressDuration / 2f));

        isLocked = false;
    }

    // کوروتین برای حرکت با Ease In/Out
    private IEnumerator MoveButton(Vector3 start, Vector3 end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t); // فرمول Smoothstep برای Ease In/Out
            transform.localPosition = Vector3.Lerp(start, end, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = end;
    }
}
