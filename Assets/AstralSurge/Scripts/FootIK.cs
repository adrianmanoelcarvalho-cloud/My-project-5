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
    public LayerMask groundLayer;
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
    private Transform hips;
    private Vector3 leftFootOriginalPos;
    private Vector3 rightFootOriginalPos;
    private bool isGroundedLastFrame = false;
    
    void Awake()
    {
        charController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        
        // Find hips if not assigned
        if (hips == null)
        {
            var hipsObj = transform.Find("Hips");
            if (hipsObj != null) hips = hipsObj;
        }
        
        // Cache original foot positions
        if (leftFoot != null) { leftFootOriginalPos = leftFoot.localPosition; }
        if (rightFoot != null) { rightFootOriginalPos = rightFoot.localPosition; }
    }
    
    void OnAnimatorIK(int layerIndex)
    {
        if (animator == null || charController == null) return;
        
        // Get animator foot positions
        if (leftFoot != null || rightFoot != null)
        {
            ApplyFootIK();
        }
    }
    
    void ApplyFootIK()
    {
        // Get the current animator foot positions
        float leftFootWeight = 1f;
        float rightFootWeight = 1f;
        
        // Calculate ground hits for each foot
        Vector3 leftGroundPos = Vector3.zero;
        Vector3 rightGroundPos = Vector3.zero;
        bool leftHit = RaycastFoot(leftFoot?.position ?? transform.position, -transform.up, out leftGroundPos);
        bool rightHit = RaycastFoot(rightFoot?.position ?? transform.position, -transform.up, out rightGroundPos);
        
        // Apply position offset if foot hit ground
        if (leftHit && leftFoot != null)
        {
            float penetration = Vector3.Distance(leftFoot.position, leftGroundPos);
            if (penetration > maxPenetration)
            {
                // Offset foot downward
                Vector3 offset = -transform.up * (penetration - maxPenetration);
                leftFoot.localPosition = leftFootOriginalPos + offset;
            }
            
            // Apply rotation if enabled
            if (useFootRotation)
            {
                // Calculate lean based on movement
                float lean = Mathf.Clamp01(charController.velocity.magnitude / 5f) * bodyLean;
                Quaternion leanRot = Quaternion.Euler(0, 0, lean * footOffsetXCurve.Evaluate(Time.time));
                leftFoot.localRotation = leftFootOriginalRot * leanRot;
            }
            
            leftFootWeight = 1f;
        }
        
        if (rightHit && rightFoot != null)
        {
            float penetration = Vector3.Distance(rightFoot.position, rightGroundPos);
            if (penetration > maxPenetration)
            {
                Vector3 offset = -transform.up * (penetration - maxPenetration);
                rightFoot.localPosition = rightFootOriginalPos + offset;
            }
            
            if (useFootRotation)
            {
                float lean = Mathf.Clamp01(charController.velocity.magnitude / 5f) * bodyLean;
                Quaternion leanRot = Quaternion.Euler(0, 0, -lean * footOffsetZCurve.Evaluate(Time.time));
                rightFoot.localRotation = rightFootOriginalRot * leanRot;
            }
            
            rightFootWeight = 1f;
        }
        
        // Set IK weights
        if (animator != null)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, leftFootWeight);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, leftFootWeight);
            animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, rightFootWeight);
            animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, rightFootWeight);
        }
    }
    
    /// <summary>
    /// Raycast downward from foot position to check ground
    /// </summary>
    bool RaycastFoot(Vector3 footPos, Vector3 direction, out Vector3 hitPoint)
    {
        hitPoint = footPos;
        
        if (Physics.Raycast(footPos, direction, out RaycastHit hit, raycastDistance, groundLayer))
        {
            hitPoint = hit.point;
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Set the original foot rotation for reference
    /// </summary>
    private Quaternion leftFootOriginalRot
    {
        get
        {
            if (leftFoot != null)
            {
                return leftFoot.localRotation;
            }
            return Quaternion.identity;
        }
    }
    
    private Quaternion rightFootOriginalRot
    {
        get
        {
            if (rightFoot != null)
            {
                return rightFoot.localRotation;
            }
            return Quaternion.identity;
        }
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
