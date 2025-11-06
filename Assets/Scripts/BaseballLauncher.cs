using UnityEngine;

// Pitch types with realistic velocity and spin characteristics
public enum PitchType
{
    FourSeamFastball,
    TwoSeamFastball,
    Cutter,
    Slider,
    Curveball,
    Changeup,
    Knuckleball
}

// Baseball Launcher: spawns and launches a baseball prefab with configurable speed, RPM, and spin axis angle
// Attach to an empty GameObject at the desired launch point
public class BaseballLauncher : MonoBehaviour
{
    [Header("Baseball Prefab")]
    [Tooltip("The baseball prefab to spawn (should have Rigidbody and BaseballAerodynamics components)")]
    public GameObject baseballPrefab;

    [Header("Pitch Type Selection")]
    [Tooltip("Select the type of pitch to throw")]
    public PitchType pitchType = PitchType.FourSeamFastball;

    [Header("Launch Parameters (Auto-set by Pitch Type)")]
    [Tooltip("Launch speed in meters per second")]
    public float launchSpeed = 40f; // ~90 mph

    [Tooltip("Launch direction relative to the launcher's forward axis. Use (0,0,1) for straight forward.")]
    public Vector3 launchDirection = Vector3.forward;

    [Header("Spin Parameters (Auto-set by Pitch Type)")]
    [Tooltip("Spin rate in RPM (revolutions per minute)")]
    public float spinRPM = 2200f;

    [Tooltip("Spin axis rotation around launch direction (degrees). 0 = pure backspin, 180 = pure topspin")]
    [Range(-180f, 180f)]
    public float spinAxisAngleDegrees = 0f;

    [Header("Launch Options")]
    [Tooltip("Automatically launch on Start (useful for quick testing)")]
    public bool launchOnStart = false;

    [Tooltip("Key to press to launch the ball manually")]
    public KeyCode launchKey = KeyCode.Space;

    [Tooltip("If true, destroy previous baseball instances before launching a new one")]
    public bool destroyPreviousBalls = true;

    [Header("Debug")]
    [Tooltip("Show debug info in console when launching")]
    public bool debugLaunch = true;

    // Internal state
    private GameObject lastSpawnedBall;
    private PitchType lastPitchType;
    
    // Calibrated values (set per pitch type, not exposed in inspector)
    private float manualMagnusMultiplier = 1.0f;
    private float horizontalCompensation = 0f;
    private float verticalCompensation = 0f;

    // Public accessor for the last spawned ball
    public GameObject LastSpawnedBall { get { return lastSpawnedBall; } }

    void Start()
    {
        if (!baseballPrefab)
        {
            Debug.LogError("BaseballLauncher: No baseball prefab assigned!");
        }

        lastPitchType = pitchType;
        ApplyPitchTypePreset();
        
        if (launchOnStart)
        {
            LaunchBaseball();
        }
    }

    void Update()
    {
        // Check if pitch type changed - apply new preset
        if (pitchType != lastPitchType)
        {
            ApplyPitchTypePreset();
            lastPitchType = pitchType;
        }

        // Launch key for manual triggering
        if (Input.GetKeyDown(launchKey))
        {
            LaunchBaseball();
        }
    }

    void OnValidate()
    {
        // Auto-apply pitch type settings when changed in inspector
        ApplyPitchTypePreset();
    }

    /// <summary>
    /// Apply realistic velocity and spin values based on selected pitch type
    /// </summary>
    void ApplyPitchTypePreset()
    {
        switch (pitchType)
        {
            case PitchType.FourSeamFastball:
                launchSpeed = Random.Range(40f, 45f); // 90-101 mph
                spinRPM = Random.Range(2200f, 2600f);
                spinAxisAngleDegrees = Random.Range(-5f, 5f); // mostly pure backspin
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = 0.003f;
                verticalCompensation = -0.03f;
                break;

            case PitchType.TwoSeamFastball:
                launchSpeed = Random.Range(37f, 43f); // 83-96 mph
                spinRPM = Random.Range(1900f, 2300f);
                spinAxisAngleDegrees = Random.Range(20f, 40f); // adds arm-side run
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = -0.02f;
                verticalCompensation = 0.08f;
                break;

            case PitchType.Cutter:
                launchSpeed = Random.Range(36f, 41f); // 80-92 mph
                spinRPM = Random.Range(2100f, 2500f);
                spinAxisAngleDegrees = Random.Range(-25f, -45f); // late glove-side movement
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = 0.0525f;
                verticalCompensation = 0.068f;
                break;

            case PitchType.Slider:
                launchSpeed = Random.Range(34f, 39f); // 76-87 mph
                spinRPM = Random.Range(2000f, 2400f);
                spinAxisAngleDegrees = Random.Range(-100f, -140f); // mix of glove-side + drop
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = 0.035f;
                verticalCompensation = 0.086f;
                break;

            case PitchType.Curveball:
                launchSpeed = Random.Range(30f, 35f); // 67-78 mph
                spinRPM = Random.Range(2400f, 3200f);
                spinAxisAngleDegrees = Random.Range(170f, 190f); // heavy topspin (12-6)
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = 0.0f;
                verticalCompensation = 0.143f;
                break;

            case PitchType.Changeup:
                launchSpeed = Random.Range(32f, 37f); // 72-83 mph
                spinRPM = Random.Range(1600f, 1900f);
                spinAxisAngleDegrees = Random.Range(10f, 30f); // subtle arm-side fade
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = -0.018f;
                verticalCompensation = 0.102f;
                break;

            case PitchType.Knuckleball:
                launchSpeed = Random.Range(28f, 32f); // 63-72 mph
                spinRPM = Random.Range(0f, 100f); // minimal spin
                spinAxisAngleDegrees = Random.Range(-180f, 180f); // unpredictable axis
                // Apply calibrated manual adjustments
                manualMagnusMultiplier = 2.0f;
                horizontalCompensation = 0.005f;
                verticalCompensation = 0.07f;
                break;
        }
    }

    /// <summary>
    /// Spawns and launches a baseball with the configured parameters
    /// </summary>
    public void LaunchBaseball()
    {
        if (baseballPrefab == null)
        {
            Debug.LogError("BaseballLauncher: No baseball prefab assigned!", this);
            return;
        }

        // Destroy previous ball if requested
        if (destroyPreviousBalls && lastSpawnedBall != null)
        {
            Destroy(lastSpawnedBall);
        }

        // Spawn the baseball at the launcher position and rotation
        GameObject ball = Instantiate(baseballPrefab, transform.position, transform.rotation);
        lastSpawnedBall = ball;

        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("BaseballLauncher: Spawned baseball prefab does not have a Rigidbody component!", ball);
            return;
        }

        // Set collision detection to Continuous Dynamic to prevent fast-moving ball from passing through triggers
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // Apply manual aim compensation to launch direction
        Vector3 adjustedLaunchDir = launchDirection.normalized;
        adjustedLaunchDir += transform.right * horizontalCompensation;
        adjustedLaunchDir += transform.up * verticalCompensation;
        adjustedLaunchDir.Normalize();

        // Calculate launch velocity in world space
        Vector3 launchDir = transform.TransformDirection(adjustedLaunchDir).normalized;
        Vector3 launchVelocity = launchDir * launchSpeed;
        rb.velocity = launchVelocity;

        // Ensure aerodynamics component is active and configure Magnus
        BaseballAerodynamics aerodynamics = ball.GetComponent<BaseballAerodynamics>();
        if (aerodynamics != null)
        {
            aerodynamics.enabled = true;

            // Configure pitch-specific Magnus behavior
            ConfigureMagnusForPitch(aerodynamics, launchDir);
            
            // Apply manual Magnus multiplier override
            aerodynamics.magnusForceMultiplier = manualMagnusMultiplier;
        }
        else
        {
            Debug.LogWarning("BaseballLauncher: Baseball prefab is missing BaseballAerodynamics. Drag/lift forces will not be applied.", ball);
        }

        // Apply realistic spin (converted from RPM to radians per second)
        Vector3 angularVelocity = CalculateAngularVelocity(launchDir);
        rb.angularVelocity = angularVelocity;

        if (debugLaunch)
        {
            Vector3 spinAxis = angularVelocity.sqrMagnitude > 1e-6f ? angularVelocity.normalized : Vector3.zero;
            float omegaMagnitude = angularVelocity.magnitude;
            float reportedRPM = omegaMagnitude * 60f / (Mathf.PI * 2f);

            Debug.LogFormat(ball,
                "Baseball launched! ({0})\n" +
                "Position: {1}\n" +
                "Velocity: {2} m/s (speed: {3:F1} m/s)\n" +
                "Spin: {4:F0} RPM ({5:F1} rad/s)\n" +
                "Spin Axis (world): {6}",
                pitchType,
                transform.position,
                rb.velocity,
                rb.velocity.magnitude,
                reportedRPM,
                omegaMagnitude,
                spinAxis);
        }
    }

    /// <summary>
    /// Configure pitch-specific Magnus force behavior
    /// </summary>
    void ConfigureMagnusForPitch(BaseballAerodynamics aero, Vector3 launchDir)
    {
        switch (pitchType)
        {
            case PitchType.FourSeamFastball:
                // Natural backspin rise (calibrated values)
                aero.useCustomMagnusDirection = false;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.TwoSeamFastball:
                // Enhanced arm-side run + sink (calibrated values)
                aero.useCustomMagnusDirection = true;
                aero.customMagnusDirection = (transform.right * 0.3f + Vector3.down * 0.7f).normalized;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.Cutter:
                // Sharp late glove-side break (calibrated values)
                aero.useCustomMagnusDirection = true;
                aero.customMagnusDirection = (-transform.right * 0.7f + Vector3.down * 0.3f).normalized;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.Slider:
                // Diagonal glove-side + drop (calibrated values)
                aero.useCustomMagnusDirection = true;
                aero.customMagnusDirection = (-transform.right * 0.6f + Vector3.down * 0.8f).normalized;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.Curveball:
                // Heavy 12-6 drop (calibrated values)
                aero.useCustomMagnusDirection = true;
                aero.customMagnusDirection = Vector3.down;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.Changeup:
                // Subtle arm-side fade + drop (calibrated values)
                aero.useCustomMagnusDirection = true;
                aero.customMagnusDirection = (transform.right * 0.25f + Vector3.down * 0.75f).normalized;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;

            case PitchType.Knuckleball:
                // Erratic/minimal Magnus effect (calibrated values)
                aero.useCustomMagnusDirection = false;
                aero.magnusForceMultiplier = 2.0f; // Calibrated from manual testing
                break;
        }
    }

    /// <summary>
    /// Compute the angular velocity vector (rad/s) for the current spin settings
    /// relative to the provided launch direction.
    /// </summary>
    Vector3 CalculateAngularVelocity(Vector3 launchDir)
    {
        Vector3 dir = launchDir.sqrMagnitude > 1e-6f ? launchDir.normalized : transform.forward;

        // Default axis approximates pure backspin (perpendicular to velocity and up)
        Vector3 baseAxis = Vector3.Cross(dir, transform.up);
        if (baseAxis.sqrMagnitude < 1e-6f)
        {
            baseAxis = Vector3.Cross(dir, transform.right);
        }
        if (baseAxis.sqrMagnitude < 1e-6f)
        {
            baseAxis = Vector3.Cross(dir, Vector3.up);
        }
        baseAxis.Normalize();

        Quaternion axisRotation = Quaternion.AngleAxis(spinAxisAngleDegrees, dir);
        Vector3 spinAxis = axisRotation * baseAxis;

        float omegaMagnitude = Mathf.Max(0f, spinRPM) * Mathf.PI * 2f / 60f;
        if (omegaMagnitude <= 1e-6f || spinAxis.sqrMagnitude < 1e-6f)
        {
            return Vector3.zero;
        }

        spinAxis.Normalize();
        return spinAxis * omegaMagnitude;
    }

    // Visualize the launch direction in the Scene view
    void OnDrawGizmos()
    {
        // Draw launch direction
        Gizmos.color = Color.yellow;
        Vector3 launchDir = transform.TransformDirection(launchDirection.normalized);
        Gizmos.DrawRay(transform.position, launchDir * 2f);

        // Draw a small sphere at launch point
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
    }

    void OnDrawGizmosSelected()
    {
        // Draw more detailed gizmos when selected
        Vector3 launchDir = transform.TransformDirection(launchDirection.normalized);
        
        // Draw velocity cone
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Quaternion rot = Quaternion.AngleAxis(angle, launchDir);
            Vector3 perpendicular = Vector3.Cross(launchDir, Vector3.up);
            if (perpendicular.magnitude < 0.01f)
            {
                perpendicular = Vector3.right;
            }
            perpendicular.Normalize();
            Vector3 circlePoint = rot * perpendicular * 0.2f;
            Gizmos.DrawLine(transform.position, transform.position + launchDir * 2f + circlePoint);
        }
    }
}
