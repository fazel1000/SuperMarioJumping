using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class ClothLikeMoverFinal : MonoBehaviour
{
    [Header("تنظیمات حرکت پارچه")]
    public float moveSpeed = 1f;    // سرعت حرکت
    public float noiseScale = 1f;   // کشیدگی نویز
    public float height = 0.2f;     // دامنه حرکت
    [Range(0f, 1f)]
    public float topFix = 0.8f;     // نسبت ارتفاع که ثابت بمونه (0 = پایین، 1 = بالا)

    private Mesh mesh;
    private Vector3[] originalVertices;
    private Vector3[] vertices;
    private float[] seeds;
    private float minY;
    private float meshHeight;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        mesh.MarkDynamic(); // اطلاع دادن به یونیتی که mesh تغییر می‌کند

        originalVertices = mesh.vertices;
        vertices = new Vector3[originalVertices.Length];

        seeds = new float[vertices.Length];
        for (int i = 0; i < seeds.Length; i++)
            seeds[i] = Random.Range(0f, 1000f);

        // محاسبه ارتفاع کل پلین
        minY = originalVertices[0].y;
        float maxY = originalVertices[0].y;
        foreach (var v in originalVertices)
        {
            if (v.y < minY) minY = v.y;
            if (v.y > maxY) maxY = v.y;
        }
        meshHeight = maxY - minY;
    }

    void Update()
    {
        float t = Time.time * moveSpeed;

        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = originalVertices[i]; // بازگرداندن ورتکس به موقعیت اولیه هر فریم

            // ارتفاع نسبی ورتکس (0 پایین، 1 بالا)
            float heightFactor = (vertices[i].y - minY) / meshHeight;

            // ورتکس‌های بالایی ثابت بمونند
            if (heightFactor > topFix) continue;

            // محاسبه حرکت نرم با Perlin Noise
            float offsetX = (Mathf.PerlinNoise(seeds[i], t * noiseScale) - 0.5f) * 2f * height * (1 - heightFactor);
            float offsetZ = (Mathf.PerlinNoise(seeds[i] + 500f, t * noiseScale) - 0.5f) * 2f * height * (1 - heightFactor);

            vertices[i] += new Vector3(offsetX, 0f, offsetZ);
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
    }
}
