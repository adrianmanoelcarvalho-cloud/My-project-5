using UnityEngine;

/// <summary>
/// Foot IK system for character foot placement on uneven terrain.
/// Ensures feet stay grounded and prevent sliding on slopes.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FootIK : MonoBehaviour
{
    [Header("Foot Settings")]
    public Transform leftFoot;
    public Transform rightFoot;
    public LayerMask groundLayer = Physics.DefaultRaycastLayers;
    public float footRadius = 0.2f;
    public float maxPenetration = 0.1f;
    public float raycastDistance = 1.5f;
    
    [Header("Offset Settings")]
    public AnimationCurve footOffsetXCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve footOffsetZCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Header("Rotation Settings")]
    public bool useFootRotation = true;
    public float bodyLean = 0.5f;
    
    [Header("Debug")]
    public bool drawGizmos = true;
    
    private CharacterController charController;
    private Animator animator;
    void Awake()
    {
        charController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (!animator || !animator.isHuman || !charController) return;
        ApplyFoot(AvatarIKGoal.LeftFoot, leftFoot, animator.leftFeetBottomHeight, footOffsetXCurve, 1f);
        ApplyFoot(AvatarIKGoal.RightFoot, rightFoot, animator.rightFeetBottomHeight, footOffsetZCurve, -1f);
    }

    void ApplyFoot(AvatarIKGoal goal, Transform foot, float sole, AnimationCurve leanCurve, float side)
    {
        // IK goals and ray hits are world positions. Leave the authored pose alone in the air.
        animator.SetIKPositionWeight(goal, 0f);
        animator.SetIKRotationWeight(goal, 0f);
        if (!foot || !charController.isGrounded || raycastDistance <= 0f) return;

        var up = transform.up;
        float lift = Mathf.Max(0f, footRadius);
        if (!Physics.Raycast(foot.position + up * lift, -up, out var hit, raycastDistance + lift,
                groundLayer, QueryTriggerInteraction.Ignore) || hit.collider == charController) return;

        float gap = Vector3.Dot(foot.position - hit.point, up) - sole;
        float weight = 1f - Mathf.InverseLerp(Mathf.Max(0f, maxPenetration),
            Mathf.Max(0f, maxPenetration) + Mathf.Max(lift, .001f), gap);
        if (weight <= 0f) return;
        animator.SetIKPosition(goal, hit.point + up * sole);
        animator.SetIKPositionWeight(goal, weight);
        if (!useFootRotation) return;
        float lean = Mathf.Clamp01(charController.velocity.magnitude / 5f) * bodyLean;
        float roll = leanCurve == null ? 0f : side * lean * leanCurve.Evaluate(Time.time);
        animator.SetIKRotation(goal, Quaternion.FromToRotation(up, hit.normal) *
            animator.GetIKRotation(goal) * Quaternion.Euler(0f, 0f, roll));
        animator.SetIKRotationWeight(goal, weight);
    }

    /// <summary>
    /// Draw gizmos for visualization
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;
        
        Gizmos.color = Color.green;
        
        // Draw foot raycast directions
        if (leftFoot != null)
        {
            Gizmos.DrawLine(leftFoot.position, leftFoot.position + Vector3.down * raycastDistance);
        }
        if (rightFoot != null)
        {
            Gizmos.DrawLine(rightFoot.position, rightFoot.position + Vector3.down * raycastDistance);
        }
        
        // Draw ground contact points
        Gizmos.color = Color.yellow;
        if (leftFoot != null) Gizmos.DrawWireSphere(leftFoot.position, footRadius);
        if (rightFoot != null) Gizmos.DrawWireSphere(rightFoot.position, footRadius);
    }
}
