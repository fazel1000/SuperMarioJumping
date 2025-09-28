using UnityEngine;
using System.IO;
using System.Collections;

public class Screenshot : MonoBehaviour
{
    [Tooltip("اگه اینجا خالی بذاری، به صورت خودکار MainCamera انتخاب میشه")]
    public Camera cameraToCapture; 
    private string folderPath = @"E:\unity\SuperMario\Jumping\Assets\Scenes\MainMenuShrek";

    public int width = 3840;
    public int height = 2160;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            // اگه کاربر چیزی انتخاب نکرده باشه
            if (cameraToCapture == null)
            {
                cameraToCapture = Camera.main; // اولویت با MainCamera
            }

            // اگه بازم خالی باشه، دنبال اولین دوربین فعال می‌گردیم
            if (cameraToCapture == null || !cameraToCapture.enabled)
            {
                Camera[] cams = Camera.allCameras;
                foreach (Camera cam in cams)
                {
                    if (cam.enabled)
                    {
                        cameraToCapture = cam;
                        break;
                    }
                }
            }

            if (cameraToCapture != null && cameraToCapture.enabled)
            {
                StartCoroutine(TakeScreenshotAsync());
            }
            else
            {
                Debug.LogWarning("⛔ هیچ دوربین فعالی پیدا نشد!");
            }
        }
    }

    IEnumerator TakeScreenshotAsync()
    {
        yield return new WaitForEndOfFrame();
        TakeScreenshot();
    }

    void TakeScreenshot()
    {
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        string fileName = "Screenshot_4K_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        string fullPath = Path.Combine(folderPath, fileName);

        RenderTexture rt = new RenderTexture(width, height, 24);
        cameraToCapture.targetTexture = rt;
        Texture2D screenShot = new Texture2D(width, height, TextureFormat.RGBA32, false);

        cameraToCapture.Render();
        RenderTexture.active = rt;
        screenShot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenShot.Apply();

        cameraToCapture.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);

        byte[] bytes = screenShot.EncodeToPNG();
        File.WriteAllBytes(fullPath, bytes);

        Destroy(screenShot);

        Debug.Log("📸 4K Screenshot saved to: " + fullPath + " (from " + cameraToCapture.name + ")");
    }
}
