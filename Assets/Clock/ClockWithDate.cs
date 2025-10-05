using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;

public class ClockWithDateAndWeather_LocalIcons : MonoBehaviour
{
    [Header("Clock Hands")]
    public Transform hourHand;
    public Transform minuteHand;
    public Transform secondHand;

    [Header("Date & Weather Display")]
    public TMP_Text dateText;
    public TMP_Text temperatureText;

    [Header("Weather Icon (UI Image)")]
    public Image weatherIcon;

    [Header("Assign Sprites (drag & drop)")]
    public Sprite sunnySprite;
    public Sprite cloudySprite;
    public Sprite rainySprite;
    public Sprite snowySprite;

    [Header("Settings")]
    public float weatherUpdateInterval = 300f; // هر 5 دقیقه یکبار آپدیت

    private string lastTemperature = null;
    private bool haveFetchedOnce = false;

    private void Start()
    {
        StartCoroutine(InitialGeoAndWeatherRoutine());
    }

    void Update()
    {
        System.DateTime now = System.DateTime.Now;

        float hours = now.Hour % 12;
        float minutes = now.Minute;
        float seconds = now.Second;
        float milliseconds = now.Millisecond;

        float secondAngle = (seconds + milliseconds / 1000f) * 6f;
        float minuteAngle = (minutes + seconds / 60f + milliseconds / 60000f) * 6f;
        float hourAngle = (hours + minutes / 60f + seconds / 3600f) * 30f;

        if (hourHand != null)
            hourHand.localRotation = Quaternion.Euler(-hourAngle, 0f, 0f);

        if (minuteHand != null)
            minuteHand.localRotation = Quaternion.Euler(-minuteAngle, 0f, 0f);

        if (secondHand != null)
            secondHand.localRotation = Quaternion.Euler(-secondAngle, 0f, 0f);

        if (dateText != null)
            dateText.text = now.ToString("yyyy/MM/dd");
    }

    IEnumerator InitialGeoAndWeatherRoutine()
    {
        string geoUrl = "https://ipinfo.io/json";

        float lat = 0f;
        float lon = 0f;
        bool gotGeo = false;

        using (UnityWebRequest uwr = UnityWebRequest.Get(geoUrl))
        {
            uwr.timeout = 8;
            yield return uwr.SendWebRequest();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("IP geolocation failed: " + uwr.error);
            }
            else
            {
                try
                {
                    string geoJson = uwr.downloadHandler.text;
                    IPInfoResponse ipResp = JsonUtility.FromJson<IPInfoResponse>(geoJson);

                    if (ipResp != null && !string.IsNullOrEmpty(ipResp.loc))
                    {
                        string[] parts = ipResp.loc.Split(',');
                        if (parts.Length == 2)
                        {
                            float.TryParse(parts[0], out lat);
                            float.TryParse(parts[1], out lon);
                            gotGeo = true;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Failed parse IP info JSON: " + ex.Message);
                }
            }
        }

        if (gotGeo)
        {
            yield return StartCoroutine(GetWeatherByLatLon(lat, lon));
            while (true)
            {
                yield return new WaitForSeconds(weatherUpdateInterval);
                yield return StartCoroutine(GetWeatherByLatLon(lat, lon));
            }
        }
        else
        {
            if (temperatureText != null && !haveFetchedOnce)
                temperatureText.text = "";

            if (weatherIcon != null)
                weatherIcon.enabled = false; // ❌ آیکون غیرفعال
        }
    }

    IEnumerator GetWeatherByLatLon(float latitude, float longitude)
    {
        string url = $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current_weather=true";

        using (UnityWebRequest uwr = UnityWebRequest.Get(url))
        {
            uwr.timeout = 10;
            yield return uwr.SendWebRequest();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Weather request failed: " + uwr.error);

                if (!haveFetchedOnce && temperatureText != null)
                    temperatureText.text = "";

                if (weatherIcon != null)
                    weatherIcon.enabled = false; // ❌ آیکون غیرفعال
            }
            else
            {
                string json = uwr.downloadHandler.text;
                ProcessWeatherJson(json);
            }
        }
    }

    void ProcessWeatherJson(string json)
    {
        try
        {
            WeatherResponse resp = JsonUtility.FromJson<WeatherResponse>(json);
            if (resp != null && resp.current_weather != null)
            {
                float temp = resp.current_weather.temperature;
                lastTemperature = $"{temp:0.0} °C";
                haveFetchedOnce = true;

                if (temperatureText != null)
                    temperatureText.text = lastTemperature;

                Sprite toUse = null;
                int wc = resp.current_weather.weathercode;

                if (wc == 0) toUse = sunnySprite;
                else if (wc == 1 || wc == 2 || wc == 3 || wc == 45 || wc == 48) toUse = cloudySprite;
                else if (wc == 51 || wc == 53 || wc == 55 || wc == 61 || wc == 63 || wc == 65 || wc == 80 || wc == 81 || wc == 82) toUse = rainySprite;
                else if (wc == 71 || wc == 73 || wc == 75 || wc == 85 || wc == 86) toUse = snowySprite;
                else toUse = cloudySprite;

                if (weatherIcon != null)
                {
                    if (toUse != null)
                    {
                        weatherIcon.sprite = toUse;
                        weatherIcon.enabled = true; // ✅ نمایش آیکون
                    }
                    else
                    {
                        weatherIcon.enabled = false; // ❌ مخفی‌کردن آیکون
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Failed to parse weather JSON: " + ex.Message);
            if (weatherIcon != null)
                weatherIcon.enabled = false;
        }
    }

    [System.Serializable]
    class IPInfoResponse
    {
        public string ip;
        public string city;
        public string region;
        public string country;
        public string loc; // "lat,lon"
    }

    [System.Serializable]
    class WeatherResponse
    {
        public CurrentWeather current_weather;
    }

    [System.Serializable]
    class CurrentWeather
    {
        public float temperature;
        public int weathercode;
    }
}
