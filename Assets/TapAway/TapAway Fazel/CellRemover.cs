using UnityEngine;

public class CellRemover : MonoBehaviour
{
    public Camera mainCamera;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                Cell cell = hit.collider.GetComponent<Cell>();
                if (cell != null)
                {
                    if (CanRemove(cell))
                        Destroy(cell.gameObject);
                }
            }
        }
    }

    bool CanRemove(Cell cell)
    {
        Vector3 origin = cell.transform.position;
        Vector3 dir = cell.transform.rotation * cell.exitDirection.normalized;
        float checkDistance = 1f;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, checkDistance))
        {
            if (hit.collider.GetComponent<Cell>() != null) return false;
        }
        return true;
    }
}
