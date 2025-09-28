using UnityEngine;
using GameCreator.Runtime.Characters;

public class JumpBoost : MonoBehaviour
{
    public float multiplier = 3f;
    private float originalJumpForce;

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponent<Character>();
        if (character != null && character.IsPlayer)
        {
            originalJumpForce = character.Motion.JumpForce;
            character.Motion.JumpForce *= multiplier;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Character character = other.GetComponent<Character>();
        if (character != null && character.IsPlayer)
        {
            character.Motion.JumpForce = originalJumpForce;
        }
    }
}
