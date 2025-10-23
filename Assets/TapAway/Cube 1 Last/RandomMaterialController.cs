using UnityEngine;

public class RandomMaterialController : MonoBehaviour
{
    [Header("🎨 متریال‌های موجود")]
    public Material[] materials; // لیست متریال‌ها (مثلاً 3 عدد)

    [Header("🎯 رندرر سلول (اختیاری)")]
    public Renderer targetRenderer; // رندرری که متریال روش اعمال میشه

    // متغیر استاتیک برای نگه‌داری متریال انتخاب‌شده در کل بازی
    private static Material selectedMaterial;

    void Awake()
    {
        // اگر هنوز متریال انتخاب نشده، یکی رو انتخاب کن
        if (selectedMaterial == null && materials.Length > 0)
        {
            int randomIndex = Random.Range(0, materials.Length);
            selectedMaterial = materials[randomIndex];
            Debug.Log("🎲 متریال انتخاب‌شده: " + selectedMaterial.name);
        }
    }

    void Start()
    {
        // اگر سلول خودش Renderer داره، بگیرش
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        // اعمال متریال انتخاب‌شده به این سلول
        if (selectedMaterial != null && targetRenderer != null)
        {
            targetRenderer.material = selectedMaterial;
        }
    }
}
