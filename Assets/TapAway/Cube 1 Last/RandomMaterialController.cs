using UnityEngine;

public class RandomMaterialController : MonoBehaviour
{
    [Header("🎨 متریال‌های موجود")]
    [SerializeField]
    private Material[] materials;

    [Header("🎯 رندرر سلول")]
    [SerializeField]
    private Renderer targetRenderer;

    private static Material selectedMaterial;
    private static Material previousMaterial;
    private static bool chooseDifferentMaterial;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticValues()
    {
        selectedMaterial = null;
        previousMaterial = null;
        chooseDifferentMaterial = false;
    }

    private void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }

        SelectMaterialIfNeeded();
        ApplySelectedMaterial();
    }

    private void SelectMaterialIfNeeded()
    {
        if (selectedMaterial != null)
        {
            return;
        }

        if (materials == null || materials.Length == 0)
        {
            Debug.LogWarning(
                "RandomMaterialController: No materials assigned."
            );

            return;
        }

        if (
            chooseDifferentMaterial &&
            previousMaterial != null &&
            materials.Length > 1)
        {
            selectedMaterial =
                SelectMaterialDifferentFromPrevious();
        }
        else
        {
            int randomIndex = Random.Range(
                0,
                materials.Length
            );

            selectedMaterial =
                materials[randomIndex];
        }

        chooseDifferentMaterial = false;

        if (selectedMaterial != null)
        {
            Debug.Log(
                "🎲 TapAway material selected: " +
                selectedMaterial.name
            );
        }
    }

    private Material SelectMaterialDifferentFromPrevious()
    {
        int validMaterialCount = 0;

        foreach (Material material in materials)
        {
            if (
                material != null &&
                material != previousMaterial)
            {
                validMaterialCount++;
            }
        }

        if (validMaterialCount == 0)
        {
            return previousMaterial;
        }

        int randomChoice = Random.Range(
            0,
            validMaterialCount
        );

        foreach (Material material in materials)
        {
            if (
                material == null ||
                material == previousMaterial)
            {
                continue;
            }

            if (randomChoice == 0)
            {
                return material;
            }

            randomChoice--;
        }

        return previousMaterial;
    }

    private void ApplySelectedMaterial()
    {
        if (
            targetRenderer == null ||
            selectedMaterial == null)
        {
            return;
        }

        targetRenderer.sharedMaterial =
            selectedMaterial;
    }

    public static void SelectNewMaterialForNextPuzzle()
    {
        previousMaterial = selectedMaterial;
        selectedMaterial = null;
        chooseDifferentMaterial = true;
    }
}