using UnityEngine;

public class StormyFlag : MonoBehaviour
{
    public WindZone windZone;
    public float windStrength = 120f; // باد قوی برای حرکت شدید

    void Start()
    {
        if (windZone == null)
            windZone = GetComponent<WindZone>();

        // اعمال باد قوی و کمی نوسان طبیعی
        windZone.windMain = windStrength;
        windZone.windTurbulence = 1f;
    }
}
