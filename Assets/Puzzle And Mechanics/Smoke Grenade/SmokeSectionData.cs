using UnityEngine;

public class SmokeSectionData : MonoBehaviour
{
    public BoxCollider leftWall;
    public BoxCollider rightWall;
    public BoxCollider ceiling;

    public Vector3 LeftWallPosition => leftWall.bounds.center;
    public Vector3 RightWallPosition => rightWall.bounds.center;
    public Vector3 CeilingPosition => ceiling.bounds.center;

    public Vector3 LeftWallNormal => leftWall.transform.right;
    public Vector3 RightWallNormal => -rightWall.transform.right;
    public Vector3 CeilingNormal => -ceiling.transform.up;
}