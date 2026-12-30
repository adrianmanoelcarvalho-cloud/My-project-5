using UnityEngine;

// Serialized anchor for the opponent model in versa 1 and generated test scenes.
// Fighter owns the shared combat simulation and the lifetime of opponents.
[RequireComponent(typeof(CharacterController))]
public sealed class Target : MonoBehaviour
{
    public float maxHealth=100;
}
