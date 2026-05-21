using UnityEngine;
using TMPro; // برای کار با TextMeshPro

[System.Serializable]
public class InteractionSetting
{
    public string layerName; // اسم لایه (مثلا "RadioOn" یا "AnotherObject")
    public TextMeshProUGUI textToDisplay; // متن مخصوص این لایه
    public float showDuration = 1f; // مدت زمان نمایش این متن
}

public class GazeInteraction : MonoBehaviour
{
    public float interactionDistance = 2f;
    public InteractionSetting[] interactionSettings; // لیست تنظیمات برای هر لایه/متن

    private float hideTime = -1f;
    private TextMeshProUGUI currentTextObject; // متن فعلی که نمایش داده شده
    private GameObject currentTargetObject; // آبجکتی که در حال حاضر به آن نگاه می‌کنیم
    private string currentTargetLayerName; // لایه‌ی آبجکت فعلی

    void Start()
    {
        // همه متن‌ها را در ابتدا غیرفعال کن
        foreach (var setting in interactionSettings)
        {
            if (setting.textToDisplay != null)
            {
                setting.textToDisplay.gameObject.SetActive(false);
            }
        }
    }

    void Update()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;

        // اگر به چیزی در فاصله‌ی مشخص نگاه کردیم
        if (Physics.Raycast(ray, out hit, interactionDistance))
        {
            GameObject hitObject = hit.collider.gameObject;
            string hitLayerName = LayerMask.LayerToName(hitObject.layer);

            // بررسی کن آیا این آبجکت در تنظیمات ما هست؟
            InteractionSetting matchedSetting = FindMatchingSetting(hitLayerName);

            if (matchedSetting != null)
            {
                // اگر این آبجکت با آبجکت قبلی فرق دارد
                if (currentTargetObject != hitObject)
                {
                    // اگر قبلا متنی فعال بود، آن را مخفی کن
                    HideCurrentText();

                    // متن جدید را نمایش بده
                    ShowSpecificText(matchedSetting);

                    // آبجکت و لایه فعلی را ذخیره کن
                    currentTargetObject = hitObject;
                    currentTargetLayerName = hitLayerName;
                }
            }
            else
            {
                // اگر به چیزی نگاه کردیم که در تنظیمات نیست (و قبلا به یک آبجکت تنظیم شده نگاه می‌کردیم)
                if (currentTargetObject != null)
                {
                    HideCurrentText(); // متن قبلی را مخفی کن
                    currentTargetObject = null; // هدف قبلی را پاک کن
                    currentTargetLayerName = "";
                }
            }
        }
        else // اگر به هیچ چیزی نگاه نکردیم
        {
            // اگر قبلا به چیزی نگاه می‌کردیم، متن را مخفی کن
            if (currentTargetObject != null)
            {
                HideCurrentText(); // متن قبلی را مخفی کن
                currentTargetObject = null; // هدف قبلی را پاک کن
                currentTargetLayerName = "";
            }
        }

        // اگر متنی در حال نمایش است و زمانش تمام شده، مخفی کن
        if (currentTextObject != null && currentTextObject.gameObject.activeSelf && Time.time >= hideTime)
        {
            HideCurrentText();
        }
    }

    InteractionSetting FindMatchingSetting(string layerName)
    {
        foreach (var setting in interactionSettings)
        {
            if (setting.layerName == layerName)
            {
                return setting;
            }
        }
        return null; // اگر هیچ لایه‌ای مطابق نبود
    }

    void ShowSpecificText(InteractionSetting setting)
    {
        if (setting.textToDisplay != null)
        {
            currentTextObject = setting.textToDisplay;
            currentTextObject.gameObject.SetActive(true);
            hideTime = Time.time + setting.showDuration;
        }
        else
        {
            Debug.LogError($"Text for layer '{setting.layerName}' is not assigned.");
        }
    }

    void HideCurrentText()
    {
        if (currentTextObject != null && currentTextObject.gameObject.activeSelf)
        {
            currentTextObject.gameObject.SetActive(false);
            currentTextObject = null;
        }
    }
}
