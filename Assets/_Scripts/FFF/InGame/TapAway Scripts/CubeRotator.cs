using UnityEngine;

public class CubeRotator : MonoBehaviour
{
    public float rotationAngle = 90f;
    public float rotationSpeed = 200f;

    private bool isRotating = false;
    private Quaternion targetRotation;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E) && !isRotating)
        {
            targetRotation = transform.rotation * Quaternion.Euler(rotationAngle, 0, 0);
            isRotating = true;
        }

        if (isRotating)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, targetRotation) < 0.01f)
            {
                transform.rotation = targetRotation;
                isRotating = false;
            }
        }
    }
}
