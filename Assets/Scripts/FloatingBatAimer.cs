using UnityEngine;

/// <summary>
/// FloatingBatAimer - Visualizes a floating baseball bat representing a right-handed batter's swing aim.
/// The bat rotates based on player input (yaw/pitch) while keeping the handle constrained
/// within a small radius sphere around the batter's shoulder pivot point.
/// </summary>
public class FloatingBatAimer : MonoBehaviour
{
    [Header("Bat Model")]
    [Tooltip("Reference to the bat model Transform (assign in inspector or will use this GameObject)")]
    public Transform batModel;

    [Header("Batter Geometry")]
    [Tooltip("Base pivot point (shoulder) - will move slowly like jelly")]
    public Vector3 basePivotPoint = new Vector3(-0.6f, 1.55f, 18.2f);
    
    [Tooltip("How far the pivot can move from base position (jelly movement radius)")]
    public float pivotMovementRadius = 0.5f;
    
    [Tooltip("Speed at which pivot follows the target (lower = more jelly-like)")]
    public float pivotFollowSpeed = 2f;
    
    [Tooltip("Total bat length in meters")]
    public float batLength = 0.85f;
    
    [Tooltip("Distance from pivot/handle to sweet spot along bat")]
    public float sweetSpotDistance = 0.7f; // Multiplier of bat length
    
    [Tooltip("Local direction from handle (0,0,0) to bat tip in bat's local space")]
    public Vector3 batLocalDirection = Vector3.up; // Usually Vector3.up if bat tip points upward in model
    
    [Tooltip("Additional rotation offset to correct bat model orientation (Euler angles)")]
    public Vector3 rotationOffset = new Vector3(90f, 0f, 0f); // 90 degrees around X-axis
    
    [Header("Rotation Constraints")]
    [Tooltip("Maximum rotation angle from center in degrees (left/right)")]
    public float maxRotationAngle = 60f;
    
    [Header("Sweet Spot Calibration")]
    [Tooltip("When pivot is at (0.6, 0.75, 18.4), sweet spot should be at strike zone center (0, 0.75, 18.4)")]
    public Vector3 strikeZoneCenter = new Vector3(0f, 0.75f, 18.4f);
    
    [Tooltip("Pivot position when bat is centered on strike zone")]
    public Vector3 centeredPivotPosition = new Vector3(0.6f, 0.75f, 18.4f);

    [Header("Input Settings")]
    [Tooltip("How much the bat can move left/right from strike zone center (in meters)")]
    public float horizontalRange = 0.5f;
    
    [Tooltip("How much the bat can move up/down from strike zone center (in meters)")]
    public float verticalRange = 0.5f;
    
    [Tooltip("Reference to the camera (if null, will use Camera.main)")]
    public Camera referenceCamera;
    
    [Tooltip("Use screen percentage instead of world space (recommended)")]
    public bool useScreenPercentage = true;
    
    [Header("Debug")]
    [Tooltip("Show debug logs for cursor and bat position")]
    public bool showDebugLogs = false;
    
    [Tooltip("Show barrel direction indicator")]
    public bool showBarrelIndicator = true;
    
    [Tooltip("Color for barrel direction indicator")]
    public Color barrelIndicatorColor = Color.blue;

    [Header("Visual Debugging")]
    [Tooltip("Show debug gizmos in scene view")]
    public bool showDebugGizmos = true;
    
    [Tooltip("Show ghost bat trail (semi-transparent bat positions)")]
    public bool showGhostTrail = false;
    
    [Tooltip("Color of the pivot sphere gizmo")]
    public Color pivotGizmoColor = Color.yellow;
    
    [Tooltip("Show aim point circle where mouse controls the bat")]
    public bool showAimCircle = true;
    
    [Tooltip("Radius of the aim point circle")]
    public float aimCircleRadius = 0.05f;
    
    [Tooltip("Color of the aim circle")]
    public Color aimCircleColor = Color.green;

    // Internal state
    private Vector3 currentPivotPoint;  // Current pivot position (moves like jelly)
    private Vector3 targetPoint;        // Where the cursor/aim is pointing in 3D space
    private Vector3 handlePosition;     // Current position of bat handle (hands)
    private Vector3 batTipPosition;     // Current position of bat tip (far end)
    private Vector3 sweetSpotPosition;  // Point on bat where cursor is glued (sweet spot)
    private LineRenderer circleRenderer; // LineRenderer for the aim circle
    private GameObject circleObject;    // GameObject holding the LineRenderer

    void Start()
    {
        // If no bat model assigned, use this GameObject
        if (batModel == null)
        {
            batModel = transform;
            Debug.Log("FloatingBatAimer: No bat model assigned, using this GameObject as bat.");
        }

        // Get camera reference
        if (referenceCamera == null)
        {
            referenceCamera = Camera.main;
        }

        // Create the aim circle with LineRenderer
        CreateAimCircle();

        // Initialize bat at neutral position
        InitializeBatPosition();
    }

    void OnDestroy()
    {
        // Clean up the circle object
        if (circleObject != null)
        {
            Destroy(circleObject);
        }
    }

    void Update()
    {
        // Get cursor position in world space
        UpdateCursorPosition();

        // Update pivot with jelly-like movement
        UpdatePivotPosition();

        // Update bat to aim so sweet spot matches cursor
        UpdateBatTransform();
        
        // Update circle position and orientation
        UpdateAimCircle();
    }

    /// <summary>
    /// Create a LineRenderer for the aim circle
    /// </summary>
    void CreateAimCircle()
    {
        // Create a child GameObject for the circle
        circleObject = new GameObject("AimCircle");
        circleObject.transform.SetParent(transform);
        
        // Add and configure LineRenderer
        circleRenderer = circleObject.AddComponent<LineRenderer>();
        circleRenderer.material = new Material(Shader.Find("Sprites/Default"));
        circleRenderer.startColor = aimCircleColor;
        circleRenderer.endColor = aimCircleColor;
        circleRenderer.startWidth = 0.01f;
        circleRenderer.endWidth = 0.01f;
        circleRenderer.useWorldSpace = true;
        circleRenderer.loop = true;
        
        // Create circle points
        int segments = 32;
        circleRenderer.positionCount = segments;
    }

    /// <summary>
    /// Update the aim circle position and orientation
    /// </summary>
    void UpdateAimCircle()
    {
        if (circleRenderer == null || !showAimCircle)
        {
            if (circleRenderer != null) circleRenderer.enabled = false;
            return;
        }
        
        circleRenderer.enabled = true;
        
        // Get bat direction (from handle to tip)
        Vector3 batDirection = (batTipPosition - handlePosition).normalized;
        
        // Create a plane perpendicular to the camera's view direction (facing the batter)
        // The circle should face toward the camera/batter
        Vector3 toCamera;
        if (referenceCamera != null)
        {
            toCamera = (referenceCamera.transform.position - sweetSpotPosition).normalized;
        }
        else
        {
            // Default to facing toward positive Z (toward pitcher/camera)
            toCamera = Vector3.forward;
        }
        
        // Find two perpendicular vectors for the circle plane
        // Make the circle face the camera
        Vector3 right = Vector3.Cross(toCamera, Vector3.up).normalized;
        if (right.magnitude < 0.01f)
        {
            right = Vector3.Cross(toCamera, Vector3.right).normalized;
        }
        Vector3 up = Vector3.Cross(right, toCamera).normalized;
        
        // Update circle points
        int segments = circleRenderer.positionCount;
        float angleStep = 360f / segments;
        
        for (int i = 0; i < segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 point = sweetSpotPosition + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * aimCircleRadius;
            circleRenderer.SetPosition(i, point);
        }
        
        // Update color
        circleRenderer.startColor = aimCircleColor;
        circleRenderer.endColor = aimCircleColor;
    }

    /// <summary>
    /// Initialize the bat at neutral position
    /// </summary>
    void InitializeBatPosition()
    {
        // Start with pivot at centered position and cursor at strike zone center
        currentPivotPoint = centeredPivotPosition;
        basePivotPoint = centeredPivotPosition;
        targetPoint = strikeZoneCenter;
        UpdateBatTransform();
        Debug.Log($"FloatingBatAimer initialized - Pivot: {currentPivotPoint}, Sweet spot should be at: {strikeZoneCenter}");
    }

    /// <summary>
    /// Update cursor position in 3D world space based on mouse position
    /// </summary>
    void UpdateCursorPosition()
    {
        if (referenceCamera == null) return;

        Vector3 worldPos;
        
        if (useScreenPercentage)
        {
            // Use normalized screen coordinates (0-1) for more reliable mapping
            float screenX = Input.mousePosition.x / Screen.width;
            float screenY = Input.mousePosition.y / Screen.height;
            
            // Map to strike zone area with ranges (invert X so left mouse = left bat)
            float worldX = Mathf.Lerp(strikeZoneCenter.x + horizontalRange, strikeZoneCenter.x - horizontalRange, screenX);
            float worldY = Mathf.Lerp(strikeZoneCenter.y - verticalRange, strikeZoneCenter.y + verticalRange, screenY);
            
            targetPoint = new Vector3(worldX, worldY, strikeZoneCenter.z);
        }
        else
        {
            // Get mouse position on screen
            Vector3 mousePos = Input.mousePosition;
            
            // Project to strike zone plane
            mousePos.z = Vector3.Distance(referenceCamera.transform.position, strikeZoneCenter);
            
            // Convert screen position to world position
            worldPos = referenceCamera.ScreenToWorldPoint(mousePos);
            
            // Constrain to strike zone area (X and Y movement)
            float clampedX = Mathf.Clamp(worldPos.x, strikeZoneCenter.x - horizontalRange, strikeZoneCenter.x + horizontalRange);
            float clampedY = Mathf.Clamp(worldPos.y, strikeZoneCenter.y - verticalRange, strikeZoneCenter.y + verticalRange);
            
            // Keep Z at strike zone depth for aiming
            targetPoint = new Vector3(clampedX, clampedY, strikeZoneCenter.z);
        }
        
        if (showDebugLogs)
        {
            Debug.Log($"Mouse: {Input.mousePosition}, Target: {targetPoint}, Sweet Spot: {sweetSpotPosition}");
        }
    }

    /// <summary>
    /// Update pivot position with jelly-like movement following the target
    /// </summary>
    void UpdatePivotPosition()
    {
        // Calculate where pivot needs to be so sweet spot reaches target
        // Work backwards: if sweet spot should be at targetPoint, where should pivot be?
        Vector3 desiredPivotOffset = CalculatePivotOffsetForTarget(targetPoint);
        Vector3 desiredPivot = basePivotPoint + desiredPivotOffset;
        
        // Constrain pivot movement to radius around base pivot
        Vector3 offsetFromBase = desiredPivot - basePivotPoint;
        if (offsetFromBase.magnitude > pivotMovementRadius)
        {
            offsetFromBase = offsetFromBase.normalized * pivotMovementRadius;
            desiredPivot = basePivotPoint + offsetFromBase;
        }
        
        // Smoothly move pivot toward desired position (jelly effect)
        currentPivotPoint = Vector3.Lerp(currentPivotPoint, desiredPivot, pivotFollowSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Calculate pivot offset needed to place sweet spot at target position
    /// </summary>
    Vector3 CalculatePivotOffsetForTarget(Vector3 target)
    {
        // When centered: pivot at (0.6, 0.75, 18.4), sweet spot at (0, 0.75, 18.4)
        // Offset = (0.6, 0, 0) - meaning pivot is 0.6m to the right of sweet spot
        Vector3 centeredOffset = centeredPivotPosition - strikeZoneCenter;
        
        // Current target offset from strike zone center
        Vector3 targetOffset = target - strikeZoneCenter;
        
        // Pivot should move opposite to target movement (when cursor moves left, pivot moves left too to keep bat angle reasonable)
        // But with a ratio to keep it within the movement radius
        return targetOffset * 0.5f; // Move pivot at half the rate of cursor for smooth feel
    }

    /// <summary>
    /// Update the bat's rotation and position so sweet spot matches cursor target
    /// </summary>
    void UpdateBatTransform()
    {
        // Step 1: Calculate direction from pivot to target (where sweet spot should be)
        Vector3 directionToTarget = (targetPoint - currentPivotPoint).normalized;
        
        // Step 2: Apply rotation constraints - limit horizontal rotation to maxRotationAngle
        // Get the forward direction (toward strike zone)
        Vector3 forwardDirection = (strikeZoneCenter - currentPivotPoint).normalized;
        
        // Calculate the angle between forward and target direction (in XZ plane)
        Vector3 forwardFlat = new Vector3(forwardDirection.x, 0, forwardDirection.z).normalized;
        Vector3 targetFlat = new Vector3(directionToTarget.x, 0, directionToTarget.z).normalized;
        float horizontalAngle = Vector3.SignedAngle(forwardFlat, targetFlat, Vector3.up);
        
        // Clamp the angle
        if (Mathf.Abs(horizontalAngle) > maxRotationAngle)
        {
            horizontalAngle = Mathf.Sign(horizontalAngle) * maxRotationAngle;
            
            // Reconstruct constrained direction
            Quaternion constrainedRotation = Quaternion.AngleAxis(horizontalAngle, Vector3.up);
            Vector3 constrainedFlat = constrainedRotation * forwardFlat;
            
            // Keep the vertical component from original target direction
            float verticalComponent = directionToTarget.y;
            directionToTarget = new Vector3(constrainedFlat.x, verticalComponent, constrainedFlat.z).normalized;
        }

        // Step 3: Calculate the distance from pivot to target
        float distanceToTarget = Vector3.Distance(currentPivotPoint, targetPoint);
        
        // Step 4: Calculate actual sweet spot distance (should reach the target)
        float actualSweetSpotDistance = distanceToTarget;
        
        // Step 5: Create rotation to point bat toward target
        Quaternion targetRotation = Quaternion.FromToRotation(batLocalDirection, directionToTarget);
        
        // Step 5b: Apply rotation offset to correct bat model orientation
        Quaternion offsetRotation = Quaternion.Euler(rotationOffset);
        Quaternion finalRotation = targetRotation * offsetRotation;

        // Step 6: Keep handle at pivot point (where bat pivots from)
        handlePosition = currentPivotPoint;
        
        // Step 7: Position the bat model at the handle (pivot point)
        batModel.position = handlePosition;
        
        // Step 8: Apply the rotation with offset
        batModel.rotation = finalRotation;
        
        // Step 9: Calculate bat direction in world space using FINAL rotation (with offset applied)
        Vector3 batDirection = finalRotation * batLocalDirection.normalized;
        
        // Step 10: Calculate actual sweet spot position along the bat
        // Sweet spot is at sweetSpotDistance% of bat length from handle
        float distanceFromHandleToSweetSpot = batLength * sweetSpotDistance;
        sweetSpotPosition = handlePosition + batDirection * distanceFromHandleToSweetSpot;
        
        // Step 11: Calculate tip position
        batTipPosition = handlePosition + batDirection * batLength;
        
        // Debug visualization
        Debug.DrawLine(handlePosition, batTipPosition, Color.cyan, 0.016f);
        Debug.DrawLine(currentPivotPoint, sweetSpotPosition, Color.yellow, 0.016f);
        Debug.DrawRay(targetPoint, Vector3.up * 0.1f, Color.red, 0.016f);
        Debug.DrawRay(sweetSpotPosition, Vector3.right * 0.1f, Color.green, 0.016f);
        
        // Draw barrel direction indicator (shows which way barrel is pointing)
        if (showBarrelIndicator)
        {
            Vector3 barrelDirection = batDirection;
            Debug.DrawRay(sweetSpotPosition, barrelDirection * 0.2f, barrelIndicatorColor, 0.016f);
            Debug.DrawRay(handlePosition, barrelDirection * 0.1f, barrelIndicatorColor, 0.016f);
        }
        
        if (showDebugLogs && Time.frameCount % 30 == 0) // Log every 30 frames
        {
            float distance = Vector3.Distance(targetPoint, sweetSpotPosition);
            Debug.Log($"Target: {targetPoint}, Sweet Spot: {sweetSpotPosition}, Distance: {distance:F3}m, Angle: {horizontalAngle:F1}°");
            Debug.Log($"Bat Direction: {batDirection}, Local Direction: {batLocalDirection}");
        }
    }
    
    /// <summary>
    /// Draw a circle using Debug.DrawLine (visible in game view)
    /// </summary>
    void DrawDebugCircle(Vector3 center, Vector3 normal, float radius, Color color, int segments = 32)
    {
        // Find two perpendicular vectors to the normal
        Vector3 right = Vector3.Cross(normal, Vector3.up).normalized;
        if (right.magnitude < 0.01f) // If normal is vertical, use forward instead
        {
            right = Vector3.Cross(normal, Vector3.forward).normalized;
        }
        Vector3 up = Vector3.Cross(normal, right).normalized;
        
        // Draw circle segments
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;
            
            Vector3 point1 = center + (right * Mathf.Cos(angle1) + up * Mathf.Sin(angle1)) * radius;
            Vector3 point2 = center + (right * Mathf.Cos(angle2) + up * Mathf.Sin(angle2)) * radius;
            
            Debug.DrawLine(point1, point2, color, 0.016f);
        }
    }

    /// <summary>
    /// Draw debug gizmos in the Scene view
    /// </summary>
    void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        // If playing, draw current bat visualization
        if (Application.isPlaying)
        {
            // Draw base pivot point sphere (yellow)
            Gizmos.color = pivotGizmoColor;
            Gizmos.DrawWireSphere(basePivotPoint, pivotMovementRadius);
            Gizmos.DrawSphere(basePivotPoint, 0.02f);
            
            // Draw current pivot (white)
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(currentPivotPoint, 0.03f);

            // Draw handle position (green)
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(handlePosition, 0.03f);

            // Draw bat line from handle to tip (cyan)
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(handlePosition, batTipPosition);

            // Draw bat tip (red)
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(batTipPosition, 0.04f);

            // Draw line from pivot to handle (magenta)
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(currentPivotPoint, handlePosition);

            // Draw sweet spot circle (where mouse is glued)
            if (showAimCircle)
            {
                DrawCircleGizmo(sweetSpotPosition, aimCircleRadius, aimCircleColor);
            }
            
            // Draw target point
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(targetPoint, 0.025f);
        }
        else
        {
            // In edit mode, show neutral position
            Gizmos.color = pivotGizmoColor;
            Gizmos.DrawWireSphere(centeredPivotPosition, pivotMovementRadius);
            
            Vector3 neutralHandle = centeredPivotPosition;
            Vector3 neutralTip = neutralHandle + batLocalDirection.normalized * batLength;

            Gizmos.color = Color.gray;
            Gizmos.DrawSphere(neutralHandle, 0.03f);
            Gizmos.DrawLine(neutralHandle, neutralTip);
            Gizmos.DrawSphere(neutralTip, 0.04f);
        }

        // Draw strike zone reference for context
        Vector3 strikeZoneCenter = new Vector3(0f, 0.75f, 18.4f);
        Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
        Gizmos.DrawWireCube(strikeZoneCenter, new Vector3(0.43f, 0.56f, 0.01f));
    }

    /// <summary>
    /// Draw a circle gizmo in 3D space
    /// </summary>
    void DrawCircleGizmo(Vector3 center, float radius, Color color, int segments = 32)
    {
        Gizmos.color = color;
        
        // Get the bat direction to orient the circle perpendicular to it
        Vector3 batDir = (batTipPosition - handlePosition).normalized;
        
        // Find two perpendicular vectors to the bat direction
        Vector3 right = Vector3.Cross(batDir, Vector3.up).normalized;
        if (right.magnitude < 0.01f) // If bat is vertical, use forward instead
        {
            right = Vector3.Cross(batDir, Vector3.forward).normalized;
        }
        Vector3 up = Vector3.Cross(batDir, right).normalized;
        
        // Draw circle segments
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float angle1 = i * angleStep * Mathf.Deg2Rad;
            float angle2 = (i + 1) * angleStep * Mathf.Deg2Rad;
            
            Vector3 point1 = center + (right * Mathf.Cos(angle1) + up * Mathf.Sin(angle1)) * radius;
            Vector3 point2 = center + (right * Mathf.Cos(angle2) + up * Mathf.Sin(angle2)) * radius;
            
            Gizmos.DrawLine(point1, point2);
        }
    }

    /// <summary>
    /// Get the current position of the bat tip (sweet spot for hitting)
    /// </summary>
    public Vector3 GetBatTipPosition()
    {
        return batTipPosition;
    }

    /// <summary>
    /// Get the current position of the bat handle (hands)
    /// </summary>
    public Vector3 GetHandlePosition()
    {
        return handlePosition;
    }

    /// <summary>
    /// Get the current bat direction vector (normalized, from handle to tip)
    /// </summary>
    public Vector3 GetBatDirection()
    {
        return (batTipPosition - handlePosition).normalized;
    }

    /// <summary>
    /// Reset bat to neutral position
    /// </summary>
    public void ResetToNeutral()
    {
        InitializeBatPosition();
    }

    /// <summary>
    /// Set bat aim to specific world position
    /// </summary>
    public void SetAimPosition(Vector3 position)
    {
        targetPoint = position;
        UpdateBatTransform();
    }

    /// <summary>
    /// Get current aim target point
    /// </summary>
    public Vector3 GetAimTarget()
    {
        return targetPoint;
    }

    /// <summary>
    /// Get the sweet spot position (where cursor is glued)
    /// </summary>
    public Vector3 GetSweetSpotPosition()
    {
        return sweetSpotPosition;
    }
    
    /// <summary>
    /// Get the current pivot position
    /// </summary>
    public Vector3 GetCurrentPivot()
    {
        return currentPivotPoint;
    }
}
