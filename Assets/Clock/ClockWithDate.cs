using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ClockWithDateAndWeather_LocalIcons : MonoBehaviour
{
    [Header("Clock Hands")]
    public Transform hourHand;
    public Transform minuteHand;
    public Transform secondHand;

    [Header("Second Hand Tick Sound")]
    [Tooltip("Audio Source مخصوص صدای تیک ساعت")]
    public AudioSource tickAudioSource;

    [Tooltip("صدایی که با هر حرکت یک‌ثانیه‌ای عقربه پخش می‌شود")]
    public AudioClip tickSound;

    [Range(0f, 1f)]
    public float tickSoundVolume = 1f;

    [Header("Date & Weather Display")]
    public TMP_Text dateText;
    public TMP_Text temperatureText;
    public TMP_Text cityText;

    [Header("Weather Icon")]
    public Image weatherIcon;

    [Header("Assign Sprites")]
    public Sprite sunnySprite;
    public Sprite cloudySprite;
    public Sprite rainySprite;
    public Sprite snowySprite;

    [Header("Settings")]
    public float weatherUpdateInterval = 300f;

    [Min(1)]
    public int geoCacheDays = 7;

    private bool haveFetchedOnce;
    private int lastDisplayedSecond = -1;

    private const string CachedLatitudeKey =
        "Weather_CachedLatitude";

    private const string CachedLongitudeKey =
        "Weather_CachedLongitude";

    private const string CachedCityKey =
        "Weather_CachedCity";

    private const string CachedTimeKey =
        "Weather_CachedTime";

    private void Start()
    {
        lastDisplayedSecond =
            System.DateTime.Now.Second;

        if (cityText != null)
        {
            cityText.text = "";
        }

        if (temperatureText != null)
        {
            temperatureText.text = "";
            temperatureText.richText = true;
            temperatureText.alignment =
                TextAlignmentOptions.Center;
        }

        StartCoroutine(InitialGeoAndWeatherRoutine());
    }

    private void Update()
    {
        System.DateTime now =
            System.DateTime.Now;

        float hours = now.Hour % 12;
        float minutes = now.Minute;
        float seconds = now.Second;
        float milliseconds = now.Millisecond;

        // ثانیه‌شمار به‌صورت پله‌ای و هر ثانیه ۶ درجه حرکت می‌کند.
        float secondAngle =
            seconds * 6f;

        float minuteAngle =
            (
                minutes +
                seconds / 60f +
                milliseconds / 60000f
            ) * 6f;

        float hourAngle =
            (
                hours +
                minutes / 60f +
                seconds / 3600f
            ) * 30f;

        if (hourHand != null)
        {
            hourHand.localRotation =
                Quaternion.Euler(
                    -hourAngle,
                    0f,
                    0f
                );
        }

        if (minuteHand != null)
        {
            minuteHand.localRotation =
                Quaternion.Euler(
                    -minuteAngle,
                    0f,
                    0f
                );
        }

        if (secondHand != null)
        {
            secondHand.localRotation =
                Quaternion.Euler(
                    -secondAngle,
                    0f,
                    0f
                );
        }

        if (now.Second != lastDisplayedSecond)
        {
            lastDisplayedSecond = now.Second;
            PlayTickSound();
        }

        if (dateText != null)
        {
            dateText.text =
                now.ToString("yyyy/MM/dd");
        }
    }

    private void PlayTickSound()
    {
        if (tickAudioSource == null ||
            tickSound == null)
        {
            return;
        }

        tickAudioSource.PlayOneShot(
            tickSound,
            tickSoundVolume
        );
    }

    private IEnumerator InitialGeoAndWeatherRoutine()
    {
        float latitude;
        float longitude;
        string cityName;

        bool gotGeoLocation =
            TryLoadCachedLocation(
                true,
                out latitude,
                out longitude,
                out cityName
            );

        if (gotGeoLocation)
        {
            ShowCity(cityName);
        }
        else
        {
            yield return StartCoroutine(
                RequestLocationFromInternet(
                    result =>
                    {
                        gotGeoLocation =
                            result.success;

                        latitude =
                            result.latitude;

                        longitude =
                            result.longitude;

                        cityName =
                            result.city;
                    }
                )
            );

            if (gotGeoLocation)
            {
                ShowCity(cityName);

                SaveLocationCache(
                    latitude,
                    longitude,
                    cityName
                );
            }
            else
            {
                // اگر درخواست اینترنتی شکست خورد،
                // حتی از کش قدیمی هم استفاده کن
                gotGeoLocation =
                    TryLoadCachedLocation(
                        false,
                        out latitude,
                        out longitude,
                        out cityName
                    );

                if (gotGeoLocation)
                {
                    ShowCity(cityName);
                }
            }
        }

        if (!gotGeoLocation)
        {
            ClearWeatherDisplay();
            yield break;
        }

        yield return StartCoroutine(
            GetWeatherByLatLon(
                latitude,
                longitude
            )
        );

        while (true)
        {
            yield return new WaitForSeconds(
                weatherUpdateInterval
            );

            yield return StartCoroutine(
                GetWeatherByLatLon(
                    latitude,
                    longitude
                )
            );
        }
    }

    private IEnumerator RequestLocationFromInternet(
        System.Action<GeoResult> callback
    )
    {
        const string geoUrl =
            "https://ipinfo.io/json";

        GeoResult result =
            new GeoResult();

        using (UnityWebRequest request =
               UnityWebRequest.Get(geoUrl))
        {
            request.timeout = 8;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "IP geolocation failed: " +
                    request.error
                );

                callback?.Invoke(result);
                yield break;
            }

            try
            {
                IPInfoResponse response =
                    JsonUtility.FromJson<
                        IPInfoResponse
                    >(
                        request.downloadHandler.text
                    );

                if (
                    response == null ||
                    string.IsNullOrWhiteSpace(
                        response.loc
                    )
                )
                {
                    callback?.Invoke(result);
                    yield break;
                }

                string[] coordinates =
                    response.loc.Split(',');

                if (coordinates.Length != 2)
                {
                    callback?.Invoke(result);
                    yield break;
                }

                bool latitudeParsed =
                    float.TryParse(
                        coordinates[0],
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out result.latitude
                    );

                bool longitudeParsed =
                    float.TryParse(
                        coordinates[1],
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out result.longitude
                    );

                result.city =
                    string.IsNullOrWhiteSpace(
                        response.city
                    )
                        ? ""
                        : response.city.Trim();

                result.success =
                    latitudeParsed &&
                    longitudeParsed;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "Failed to parse IP info JSON: " +
                    exception.Message
                );
            }
        }

        callback?.Invoke(result);
    }

    private bool TryLoadCachedLocation(
        bool requireFreshCache,
        out float latitude,
        out float longitude,
        out string cityName
    )
    {
        latitude = 0f;
        longitude = 0f;
        cityName = "";

        bool hasCache =
            PlayerPrefs.HasKey(
                CachedLatitudeKey
            ) &&
            PlayerPrefs.HasKey(
                CachedLongitudeKey
            ) &&
            PlayerPrefs.HasKey(
                CachedTimeKey
            );

        if (!hasCache)
        {
            return false;
        }

        if (requireFreshCache)
        {
            string cachedTimeText =
                PlayerPrefs.GetString(
                    CachedTimeKey,
                    "0"
                );

            if (
                !long.TryParse(
                    cachedTimeText,
                    out long cachedUnixTime
                )
            )
            {
                return false;
            }

            long currentUnixTime =
                System.DateTimeOffset
                    .UtcNow
                    .ToUnixTimeSeconds();

            long cacheLifetimeSeconds =
                geoCacheDays *
                24L *
                60L *
                60L;

            bool cacheExpired =
                currentUnixTime -
                cachedUnixTime >
                cacheLifetimeSeconds;

            if (cacheExpired)
            {
                return false;
            }
        }

        latitude =
            PlayerPrefs.GetFloat(
                CachedLatitudeKey
            );

        longitude =
            PlayerPrefs.GetFloat(
                CachedLongitudeKey
            );

        cityName =
            PlayerPrefs.GetString(
                CachedCityKey,
                ""
            );

        return true;
    }

    private void SaveLocationCache(
        float latitude,
        float longitude,
        string cityName
    )
    {
        PlayerPrefs.SetFloat(
            CachedLatitudeKey,
            latitude
        );

        PlayerPrefs.SetFloat(
            CachedLongitudeKey,
            longitude
        );

        PlayerPrefs.SetString(
            CachedCityKey,
            cityName ?? ""
        );

        long currentUnixTime =
            System.DateTimeOffset
                .UtcNow
                .ToUnixTimeSeconds();

        PlayerPrefs.SetString(
            CachedTimeKey,
            currentUnixTime.ToString()
        );

        PlayerPrefs.Save();
    }

    private void ShowCity(string cityName)
    {
        if (cityText == null)
        {
            return;
        }

        cityText.text =
            string.IsNullOrWhiteSpace(cityName)
                ? ""
                : cityName.Trim();
    }

    private IEnumerator GetWeatherByLatLon(
        float latitude,
        float longitude
    )
    {
        string url =
            "https://api.open-meteo.com/v1/forecast" +
            $"?latitude={latitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&longitude={longitude.ToString(CultureInfo.InvariantCulture)}" +
            "&current_weather=true";

        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "Weather request failed: " +
                    request.error
                );

                if (
                    !haveFetchedOnce &&
                    temperatureText != null
                )
                {
                    temperatureText.text = "";
                }

                if (weatherIcon != null)
                {
                    weatherIcon.enabled = false;
                }
            }
            else
            {
                ProcessWeatherJson(
                    request.downloadHandler.text
                );
            }
        }
    }

    private void ProcessWeatherJson(string json)
    {
        try
        {
            WeatherResponse response =
                JsonUtility.FromJson<
                    WeatherResponse
                >(json);

            if (
                response == null ||
                response.current_weather == null
            )
            {
                return;
            }

            int roundedTemperature =
                Mathf.RoundToInt(
                    response
                        .current_weather
                        .temperature
                );

            haveFetchedOnce = true;

            if (temperatureText != null)
            {
                temperatureText.text =
                    $"{roundedTemperature}\n" +
                    "<size=65%>°C</size>";
            }

            Sprite selectedSprite =
                GetWeatherSprite(
                    response
                        .current_weather
                        .weathercode
                );

            if (weatherIcon == null)
            {
                return;
            }

            if (selectedSprite != null)
            {
                weatherIcon.sprite =
                    selectedSprite;

                weatherIcon.enabled = true;
            }
            else
            {
                weatherIcon.enabled = false;
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning(
                "Failed to parse weather JSON: " +
                exception.Message
            );

            if (weatherIcon != null)
            {
                weatherIcon.enabled = false;
            }
        }
    }

    private Sprite GetWeatherSprite(
        int weatherCode
    )
    {
        if (weatherCode == 0)
        {
            return sunnySprite;
        }

        if (
            weatherCode == 1 ||
            weatherCode == 2 ||
            weatherCode == 3 ||
            weatherCode == 45 ||
            weatherCode == 48
        )
        {
            return cloudySprite;
        }

        if (
            weatherCode == 51 ||
            weatherCode == 53 ||
            weatherCode == 55 ||
            weatherCode == 61 ||
            weatherCode == 63 ||
            weatherCode == 65 ||
            weatherCode == 80 ||
            weatherCode == 81 ||
            weatherCode == 82
        )
        {
            return rainySprite;
        }

        if (
            weatherCode == 71 ||
            weatherCode == 73 ||
            weatherCode == 75 ||
            weatherCode == 85 ||
            weatherCode == 86
        )
        {
            return snowySprite;
        }

        return cloudySprite;
    }

    private void ClearWeatherDisplay()
    {
        if (
            temperatureText != null &&
            !haveFetchedOnce
        )
        {
            temperatureText.text = "";
        }

        if (cityText != null)
        {
            cityText.text = "";
        }

        if (weatherIcon != null)
        {
            weatherIcon.enabled = false;
        }
    }

    private struct GeoResult
    {
        public bool success;
        public float latitude;
        public float longitude;
        public string city;
    }

    [System.Serializable]
    private class IPInfoResponse
    {
        public string ip;
        public string city;
        public string region;
        public string country;
        public string loc;
    }

    [System.Serializable]
    private class WeatherResponse
    {
        public CurrentWeather current_weather;
    }

    [System.Serializable]
    private class CurrentWeather
    {
        public float temperature;
        public int weathercode;
    }
}
