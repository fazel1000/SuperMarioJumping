using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class LeaderboardUICanvasSetter : MonoBehaviour
{
    [Header("Canvas مورد نظر برای نمایش UI")]
    [SerializeField] private Canvas targetCanvas;

    private UIDocument uiDocument;

    void Awake()
    {
        uiDocument = GetComponent<UIDocument>();

        if (targetCanvas == null)
        {
            Debug.LogWarning("Target Canvas مشخص نشده، UIDocument روی Canvas پیش‌فرض نمایش داده می‌شود.");
            return;
        }

        // انتقال UIDocument به Canvas دلخواه
        uiDocument.gameObject.transform.SetParent(targetCanvas.transform, false);

        // اطمینان از تنظیمات صحیح Canvas برای World Space یا Screen Space
        if (targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            // اگر Canvas World Space باشد، تنظیمات Scale و Position مناسب لازم است
            RectTransform rt = uiDocument.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localPosition = Vector3.zero;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
            }
        }
    }
}
