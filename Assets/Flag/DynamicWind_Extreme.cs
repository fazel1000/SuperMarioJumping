using UnityEngine;

public class DynamicWind_Heavy : MonoBehaviour
{
    public Cloth cloth;                 // Cloth Component پرچم
    public Vector3 windDirection = new Vector3(0, 0, 1); // جهت باد اصلی
    public float windStrength = 2f;     // قدرت کلی باد (بیشتر از قبل)
    public float turbulence = 2f;       // نوسان تصادفی شدید
    public float frequency = 2f;        // سرعت تغییر باد سریع‌تر

    void Update()
    {
        if (cloth == null) return;

        // نوسان شدید با Perlin Noise
        float dynamicStrength = windStrength + Mathf.PerlinNoise(Time.time * frequency, 0f) * turbulence;

        // اعمال External Acceleration روی Cloth
        cloth.externalAcceleration = windDirection.normalized * dynamicStrength;
    }
}
