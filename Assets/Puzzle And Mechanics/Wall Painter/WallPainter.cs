using System.Collections.Generic;
using UnityEngine;

public class WallPainter : MonoBehaviour
{
    [Header("Settings")]
    public Camera cam;
    public float brushSize = 8f;
    public Color brushColor = Color.red;

    // هر Renderer یک تکسچر مخصوص خودش دارد
    private Dictionary<Renderer, Texture2D> textureMap = new Dictionary<Renderer, Texture2D>();

    void Start()
    {
        if (cam == null)
            cam = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButton(0))
        {
            PaintOnWall();
        }
    }

    void PaintOnWall()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Renderer rend = hit.collider.GetComponent<Renderer>();
            MeshCollider meshCollider = hit.collider as MeshCollider;
            if (rend == null || meshCollider == null)
                return;

            // اگر اولین بار است که روی این دیوار نقاشی می‌کنیم، تکسچر جدید بساز
            if (!textureMap.ContainsKey(rend))
            {
                Texture2D originalTex = rend.material.mainTexture as Texture2D;
                if (originalTex == null)
                    return;

                // ساخت یک کپی قابل ویرایش از تکسچر اصلی
                Texture2D newTex = new Texture2D(originalTex.width, originalTex.height, TextureFormat.RGBA32, false);
                newTex.SetPixels(originalTex.GetPixels());
                newTex.Apply();

                // اعمال تکسچر جدید به متریال (کپی شخصی)
                rend.material = new Material(rend.material);
                rend.material.mainTexture = newTex;

                // ذخیره در دیکشنری
                textureMap[rend] = newTex;
            }

            // دریافت UV و رسم روی تکسچر
            Texture2D tex = textureMap[rend];
            Vector2 pixelUV = hit.textureCoord;
            int x = Mathf.FloorToInt(pixelUV.x * tex.width);
            int y = Mathf.FloorToInt(pixelUV.y * tex.height);

            DrawCircle(tex, x, y, brushSize, brushColor);
            tex.Apply();
        }
    }

    void DrawCircle(Texture2D tex, int cx, int cy, float radius, Color col)
    {
        int r = Mathf.RoundToInt(radius);
        for (int x = -r; x <= r; x++)
        {
            for (int y = -r; y <= r; y++)
            {
                if (x * x + y * y <= r * r)
                {
                    int px = cx + x;
                    int py = cy + y;

                    if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                    {
                        tex.SetPixel(px, py, col);
                    }
                }
            }
        }
    }
}
