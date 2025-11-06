using UnityEngine;

// Baseball aerodynamics: applies drag and Magnus (lift from spin) forces manually
// Attach to a GameObject with a Rigidbody. The script will set Rigidbody.mass = 0.145kg
// and zero out Rigidbody.drag and Rigidbody.angularDrag so aerodynamic effects
// are computed here instead of via the built-in Rigidbody drag.
[RequireComponent(typeof(Rigidbody))]
public class BaseballAerodynamics : MonoBehaviour
{
    [Header("Baseball properties")]
    [Tooltip("Mass in kg (will be applied to the Rigidbody on Awake)")]
    public float mass = 0.145f; // official baseball mass ~0.145 kg

    [Tooltip("Radius in meters. If <= 0 and a SphereCollider exists, radius will be auto-detected.")]
    public float radius = 0f;

    [Tooltip("If true, attempt to read radius from a SphereCollider on the same GameObject (scaled by lossyScale)")]
    public bool autoFindRadiusFromSphereCollider = true;

    [Header("Aerodynamics parameters")]
    [Tooltip("Air density in kg/m^3 (default sea-level)")]
    public float airDensity = 1.225f;

    [Tooltip("Drag coefficient (typical baseball ~0.3-0.5). Used for the quadratic drag model.")]
    public float dragCoefficient = 0.35f;

    [Tooltip("Multiplier used to convert spin parameter into an effective lift coefficient (Cl = liftCoefficientFactor * S).")]
    public float liftCoefficientFactor = 1.0f;

    [Tooltip("Maximum absolute lift coefficient to avoid excessive lift numbers")]
    public float maxLiftCoefficient = 1.2f;

    [Header("Pitch-Specific Magnus Customization")]
    [Tooltip("Override Magnus direction for pitch-specific behavior")]
    public bool useCustomMagnusDirection = false;

    [Tooltip("Custom Magnus force direction (world space, will be normalized)")]
    public Vector3 customMagnusDirection = Vector3.up;

    [Tooltip("Magnus force multiplier for pitch-specific tuning (1.0 = normal)")]
    [Range(0f, 3f)]
    public float magnusForceMultiplier = 1.0f;

    [Header("Debug / Visuals")]
    [Tooltip("Draw debug rays for drag (red) and lift (green) in the Scene view")]
    public bool debugForces = false;

    Rigidbody rb;
    float crossSectionalArea = 0.001f;

    // Small thresholds to avoid division by zero
    const float kMinSpeed = 0.01f;
    const float kMinOmega = 0.01f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Apply requested rigidbody properties
        rb.mass = mass;
        rb.drag = 0f; // user requested no built-in drag
        rb.angularDrag = 0f; // user requested no built-in angular drag

        UpdateRadiusAndArea();

        if (radius <= 0f)
        {
            Debug.LogWarningFormat(this, "BaseballAerodynamics: radius not set and no SphereCollider found. Using small fallback radius {0} m. Set radius in the component or add a SphereCollider.", radius);
        }
    }

    void OnValidate()
    {
        // Try to keep values valid while editing
        if (airDensity < 0f) airDensity = 1.225f;
        if (dragCoefficient < 0f) dragCoefficient = 0f;
        if (liftCoefficientFactor < 0f) liftCoefficientFactor = Mathf.Abs(liftCoefficientFactor);
        UpdateRadiusAndArea();
    }

    void UpdateRadiusAndArea()
    {
        if ((radius <= 0f) && autoFindRadiusFromSphereCollider)
        {
            SphereCollider sc = GetComponent<SphereCollider>();
            if (sc != null)
            {
                // SphereCollider.radius is in local space; scale by the largest lossyScale component
                float maxScale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
                radius = Mathf.Abs(sc.radius) * maxScale;
            }
        }

        if (radius > 0f)
        {
            crossSectionalArea = Mathf.PI * radius * radius;
        }
        else
        {
            // fallback tiny area to avoid zero division and zero forces
            crossSectionalArea = 0.001f;
        }
    }

    void FixedUpdate()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();

        Vector3 v = rb.velocity;
        float speed = v.magnitude;
        if (speed <= kMinSpeed) return;

        Vector3 vHat = v / speed;

        // Quadratic drag: Fd = -1/2 * rho * Cd * A * v^2 * v_hat
        Vector3 dragForce = -0.5f * airDensity * dragCoefficient * crossSectionalArea * speed * speed * vHat;

        // Magnus (lift from spin): approximate using spin parameter S = (omega * r) / v
        Vector3 omega = rb.angularVelocity; // Unity's angularVelocity is in radians/sec
        float omegaMag = omega.magnitude;
        Vector3 liftForce = Vector3.zero;

        if (omegaMag > kMinOmega && speed > kMinSpeed)
        {
            // Direction of Magnus force
            Vector3 liftDir;
            
            if (useCustomMagnusDirection && customMagnusDirection.sqrMagnitude > 1e-6f)
            {
                // Use custom direction for pitch-specific behavior
                liftDir = customMagnusDirection.normalized;
            }
            else
            {
                // Standard Magnus: (omega x v)
                liftDir = Vector3.Cross(omega, v);
            }
            
            float liftDirMag = liftDir.magnitude;
            if (liftDirMag > 1e-6f || useCustomMagnusDirection)
            {
                if (!useCustomMagnusDirection)
                {
                    liftDir /= liftDirMag;
                }

                float spinParameter = omegaMag * radius / speed; // dimensionless

                // Simple linear model for Cl vs spin parameter (common approximation for small S)
                float Cl = liftCoefficientFactor * spinParameter;
                Cl = Mathf.Clamp(Cl, -maxLiftCoefficient, maxLiftCoefficient);

                // Lift magnitude with pitch-specific multiplier: Fl = 1/2 * rho * Cl * A * v^2 * multiplier
                liftForce = 0.5f * airDensity * Cl * crossSectionalArea * speed * speed * liftDir * magnusForceMultiplier;
            }
        }

        // Apply both forces manually
        rb.AddForce(dragForce + liftForce);

        if (debugForces)
        {
            // Scale down the drawn rays so they are visible in the Scene view
            float debugScale = 0.01f;
            Debug.DrawRay(transform.position, dragForce * debugScale, Color.red);
            Debug.DrawRay(transform.position, liftForce * debugScale, Color.green);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Draw the cross-section of the ball if radius is known
        if (radius > 0f)
        {
            Gizmos.color = new Color(0f, 0.5f, 1f, 0.2f);
            Gizmos.DrawSphere(transform.position, radius);
        }
    }

    /// <summary>
    /// Public helper: returns the radius the script is currently using (m).
    /// </summary>
    public float GetRadius()
    {
        return radius;
    }

    /// <summary>
    /// Static method to simulate baseball trajectory with aerodynamics
    /// Returns the predicted impact point on a plane at targetDistance
    /// </summary>
    public static Vector3 SimulateTrajectory(
        Vector3 startPos, 
        Vector3 velocity, 
        Vector3 angularVelocity,
        float ballMass,
        float ballRadius,
        float targetDistance,
        float airDensity = 1.225f,
        float dragCoef = 0.35f,
        float liftFactor = 1.0f,
        float maxLiftCoef = 1.2f,
        float timeStep = 0.01f,
        float maxTime = 5f)
    {
        Vector3 pos = startPos;
        Vector3 vel = velocity;
        Vector3 omega = angularVelocity;
        
        float area = Mathf.PI * ballRadius * ballRadius;
        float time = 0f;
        
        Vector3 forwardDir = velocity.normalized;
        
        // Simulate until we cross the target distance or timeout
        while (time < maxTime)
        {
            // Check if we've reached target distance
            Vector3 toPos = pos - startPos;
            float distTraveled = Vector3.Dot(toPos, forwardDir);
            
            if (distTraveled >= targetDistance)
            {
                return pos;
            }
            
            // Calculate aerodynamic forces (same physics as FixedUpdate)
            float speed = vel.magnitude;
            
            if (speed > 0.01f)
            {
                // Drag force: Fd = -0.5 * ρ * Cd * A * v² * v̂
                Vector3 dragForce = -0.5f * airDensity * dragCoef * area * speed * speed * vel.normalized;
                
                // Magnus lift force
                Vector3 liftForce = Vector3.zero;
                float omegaMag = omega.magnitude;
                
                if (omegaMag > 0.01f)
                {
                    float spinParameter = (omegaMag * ballRadius) / speed;
                    float Cl = Mathf.Clamp(liftFactor * spinParameter, -maxLiftCoef, maxLiftCoef);
                    
                    Vector3 liftDir = Vector3.Cross(omega, vel).normalized;
                    liftForce = 0.5f * airDensity * Cl * area * speed * speed * liftDir;
                }
                
                // Total force
                Vector3 totalForce = dragForce + liftForce + (Vector3.down * 9.81f * ballMass);
                Vector3 accel = totalForce / ballMass;
                
                // Euler integration
                vel += accel * timeStep;
                pos += vel * timeStep;
            }
            else
            {
                // Gravity only
                vel += Vector3.down * 9.81f * timeStep;
                pos += vel * timeStep;
            }
            
            time += timeStep;
        }
        
        // Timeout - return last position
        return pos;
    }
}
