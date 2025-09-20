using UnityEngine;
using System.Collections.Generic;

public class TapAwayCubeGenerator : MonoBehaviour
{
    public GameObject cellPrefab;
    public int cubeSize = 5;
    public float spacing = 1.1f;

    void Start()
    {
        GenerateCube();
    }

    void GenerateCube()
    {
        int half = cubeSize / 2;

        for (int x = -half; x <= half; x++)
        {
            for (int y = -half; y <= half; y++)
            {
                for (int z = -half; z <= half; z++)
                {
                    Vector3 pos = new Vector3(x, y, z) * spacing;
                    GameObject cell = Instantiate(cellPrefab, pos, Quaternion.identity, transform);

                    Cell cellScript = cell.GetComponent<Cell>();
                    if (cellScript != null)
                    {
                        Vector3 exitDir = CalculateExitDirection(x, y, z, half);
                        cellScript.exitDirection = exitDir;

                        // روتیشن سلول در هنگام اسپاون
                        cell.transform.rotation = Quaternion.FromToRotation(Vector3.up, exitDir);
                    }
                }
            }
        }
    }

    Vector3 CalculateExitDirection(int x, int y, int z, int half)
    {
        int distLeft    = Mathf.Abs(x + half);
        int distRight   = Mathf.Abs(half - x);
        int distDown    = Mathf.Abs(y + half);
        int distUp      = Mathf.Abs(half - y);
        int distBack    = Mathf.Abs(z + half);
        int distForward = Mathf.Abs(half - z);

        int minDist = Mathf.Min(distLeft, distRight, distDown, distUp, distBack, distForward);

        List<Vector3> candidates = new List<Vector3>();
        if (minDist == distLeft) candidates.Add(Vector3.left);
        if (minDist == distRight) candidates.Add(Vector3.right);
        if (minDist == distDown) candidates.Add(Vector3.down);
        if (minDist == distUp) candidates.Add(Vector3.up);
        if (minDist == distBack) candidates.Add(Vector3.back);
        if (minDist == distForward) candidates.Add(Vector3.forward);

        return candidates[0]; // deterministic
    }
}
