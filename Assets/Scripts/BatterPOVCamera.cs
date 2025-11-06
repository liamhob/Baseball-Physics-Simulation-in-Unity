using UnityEngine;

/// <summary>
/// Batter's point of view camera - follows the baseball from the batter's perspective
/// Attach this to a camera and assign the baseball launcher
/// </summary>
public class BatterPOVCamera : MonoBehaviour
{
    [Header("Strike Zone Reference")]
    [Tooltip("Center of strike zone position")]
    public Vector3 strikeZoneCenter = new Vector3(0f, 0.75f, 18.4f);
    
    [Header("Batter Position")]
    [Tooltip("Distance behind home plate (batter's box position)")]
    public float distanceBehindPlate = 0.6f; // ~2 feet behind plate
    
    [Tooltip("Height of batter's eyes")]
    public float batterHeight = 1.7f; // ~5'7" eye level
    
    [Tooltip("Horizontal offset (negative = left-handed batter box, positive = right-handed)")]
    public float horizontalOffset = -0.2f;

    [Header("Camera Behavior")]
    [Tooltip("The baseball launcher to determine pitcher's mound location")]
    public BaseballLauncher launcher;
    
    [Tooltip("Auto-find and track the most recent baseball")]
    public bool autoTrackBall = true;
    
    [Tooltip("Smooth camera rotation speed")]
    [Range(1f, 20f)]
    public float rotationSpeed = 8f;
    
    [Tooltip("Maximum angle the batter's head can turn (degrees)")]
    [Range(30f, 120f)]
    public float maxLookAngle = 90f;

    [Header("Field of View")]
    [Tooltip("Camera field of view")]
    [Range(40f, 90f)]
    public float fieldOfView = 60f;

    private Transform currentBall;
    private Camera cam;
    private Vector3 batterPosition;
    private Quaternion initialRotation;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
        }

        // Calculate batter position based on launcher
        if (launcher != null)
        {
            CalculateBatterPosition();
        }
        else
        {
            Debug.LogWarning("BatterPOVCamera: No launcher assigned. Using current camera position.");
            batterPosition = transform.position;
        }

        // Store initial rotation (looking toward pitcher)
        initialRotation = transform.rotation;
    }

    void CalculateBatterPosition()
    {
        // Position camera directly behind strike zone, centered and at strike zone height
        batterPosition = new Vector3(strikeZoneCenter.x, strikeZoneCenter.y, strikeZoneCenter.z + 1.5f);
        
        // Set camera position
        transform.position = batterPosition;
        
        // Calculate direction to pitcher for initial look direction
        if (launcher != null)
        {
            Vector3 toPitcher = (launcher.transform.position - batterPosition);
            toPitcher.y = 0; // Keep on horizontal plane
            
            if (toPitcher.sqrMagnitude > 0.01f)
            {
                Vector3 forward = toPitcher.normalized;
                
                // Look straight toward pitcher
                transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
                initialRotation = transform.rotation;
            }
        }
        else
        {
            // Default: look forward toward negative Z
            transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            initialRotation = transform.rotation;
        }
    }

    void LateUpdate()
    {
        // Auto-track the most recent baseball
        if (autoTrackBall && launcher != null)
        {
            // Always check for the launcher's most recent ball
            GameObject latestBall = launcher.LastSpawnedBall;
            
            // If there's a new ball, switch to tracking it
            if (latestBall != null && latestBall != currentBall?.gameObject)
            {
                currentBall = latestBall.transform;
                Debug.Log($"BatterPOVCamera: Now tracking new ball at {latestBall.name}");
            }
            
            // If current ball was destroyed, clear the reference
            if (currentBall != null && currentBall.gameObject == null)
            {
                currentBall = null;
            }
            
            // Check if ball has passed the strike zone (beyond batter's Z position)
            if (currentBall != null && currentBall.position.z >= batterPosition.z)
            {
                Debug.Log("BatterPOVCamera: Ball passed strike zone, returning to pitcher view");
                currentBall = null;
            }
        }

        // Track the baseball with head movement
        if (currentBall != null)
        {
            TrackBall();
        }
        else
        {
            // Return to initial position if no ball
            transform.rotation = Quaternion.Slerp(transform.rotation, initialRotation, Time.deltaTime * rotationSpeed * 0.5f);
        }

        // Ensure camera stays at batter position
        transform.position = batterPosition;
    }

    void TrackBall()
    {
        // Check if ball still exists
        if (currentBall == null)
        {
            return;
        }

        Vector3 directionToBall = currentBall.position - transform.position;
        
        // Calculate desired rotation
        Quaternion targetRotation = Quaternion.LookRotation(directionToBall, Vector3.up);
        
        // Clamp rotation to realistic head movement
        Quaternion clampedRotation = ClampRotation(targetRotation);
        
        // Smoothly rotate camera
        transform.rotation = Quaternion.Slerp(transform.rotation, clampedRotation, Time.deltaTime * rotationSpeed);
    }

    /// <summary>
    /// Manually set the ball to track
    /// </summary>
    public void SetBallToTrack(GameObject ball)
    {
        if (ball != null)
        {
            currentBall = ball.transform;
            Debug.Log($"BatterPOVCamera: Manually set to track {ball.name}");
        }
    }

    /// <summary>
    /// Clear the current tracked ball
    /// </summary>
    public void ClearTrackedBall()
    {
        currentBall = null;
    }

    Quaternion ClampRotation(Quaternion target)
    {
        // Get angle between initial (pitcher) direction and target (ball) direction
        float angle = Quaternion.Angle(initialRotation, target);
        
        // If angle exceeds max, limit it
        if (angle > maxLookAngle)
        {
            return Quaternion.Slerp(initialRotation, target, maxLookAngle / angle);
        }
        
        return target;
    }

    // Gizmo to visualize batter position
    void OnDrawGizmos()
    {
        if (launcher != null)
        {
            // Draw line from launcher to camera
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(launcher.transform.position, transform.position);
            
            // Draw batter box
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            
            // Draw view direction
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, transform.forward * 2f);
        }

        // Draw current look target
        if (currentBall != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, currentBall.position);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Draw maximum look angle cone
        if (launcher != null)
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            
            Vector3 forward = (launcher.transform.position - transform.position).normalized;
            Vector3 leftLimit = Quaternion.Euler(0, -maxLookAngle, 0) * forward;
            Vector3 rightLimit = Quaternion.Euler(0, maxLookAngle, 0) * forward;
            
            Gizmos.DrawRay(transform.position, leftLimit * 3f);
            Gizmos.DrawRay(transform.position, rightLimit * 3f);
        }
    }
}
