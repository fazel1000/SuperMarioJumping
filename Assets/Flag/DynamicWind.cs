using UnityEngine;

public class DynamicWind_Extreme : MonoBehaviour
{
    public Cloth cloth;                 // Cloth Component پرچم
    public Vector3 windDirection = new Vector3(0, 0, 1); // جهت باد اصلی
    public float windStrength = 2f;     // قدرت پایه باد
    public float turbulence = 200f;      // نوسان 10 برابر شدیدتر (نسخه قبل 2 بود)
    public float frequency = 2f;        // سرعت تغییر باد

    void Update()
    {
        if (cloth == null) return;

        // نوسان شدید با Perlin Noise
        float dynamicStrength = windStrength + Mathf.PerlinNoise(Time.time * frequency, 0f) * turbulence;

        // اعمال External Acceleration روی Cloth
        cloth.externalAcceleration = windDirection.normalized * dynamicStrength;
    }
}
