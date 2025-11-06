using UnityEngine;

/// <summary>
/// Detects when a baseball enters the strike zone trigger
/// Attach this to the strike zone GameObject (must have a trigger collider)
/// </summary>
[RequireComponent(typeof(Collider))]
public class StrikeZoneDetector : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The pitching session to notify of strikes/balls")]
    public PitchingSession pitchingSession;

    [Header("Detection Settings")]
    [Tooltip("Tag to identify baseballs")]
    public string baseballTag = "Baseball";

    [Tooltip("If tag not found, check by name containing this")]
    public string baseballNameContains = "Baseball";

    [Tooltip("Show debug messages")]
    public bool debugMode = true;

    private void Start()
    {
        // Ensure collider is set as trigger
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
            Debug.LogWarning("StrikeZoneDetector: Collider was not set as trigger. Fixed automatically.");
        }

        // Auto-find pitching session if not assigned
        if (pitchingSession == null)
        {
            pitchingSession = FindObjectOfType<PitchingSession>();
            if (pitchingSession != null && debugMode)
            {
                Debug.Log("StrikeZoneDetector: Auto-found PitchingSession");
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"<color=cyan>TRIGGER ENTER: {other.name} (Tag: {other.tag}, Layer: {LayerMask.LayerToName(other.gameObject.layer)})</color>");

        // Check if it's a baseball
        bool isBaseball = false;

        // Check by tag
        if (other.CompareTag(baseballTag))
        {
            isBaseball = true;
            Debug.Log($"<color=green>✓ Matched by TAG: {baseballTag}</color>");
        }
        // Check by name
        else if (other.name.Contains(baseballNameContains))
        {
            isBaseball = true;
            Debug.Log($"<color=green>✓ Matched by NAME contains: {baseballNameContains}</color>");
        }
        else
        {
            Debug.LogWarning($"<color=red>✗ NOT a baseball - Tag: '{other.tag}', Name: '{other.name}'</color>");
        }

        if (isBaseball)
        {
            Debug.Log($"<color=yellow>⚾ BASEBALL DETECTED in strike zone: {other.name}</color>");

            // Notify pitching session of strike
            if (pitchingSession != null)
            {
                Debug.Log("<color=lime>→ Notifying PitchingSession.OnStrike()</color>");
                pitchingSession.OnStrike(other.gameObject);
            }
            else
            {
                Debug.LogError("<color=red>✗ NO PitchingSession reference!</color>");
            }
        }
    }

    void OnDrawGizmos()
    {
        // Visualize strike zone boundaries
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (col is BoxCollider box)
            {
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        // More visible when selected
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (col is BoxCollider box)
            {
                Gizmos.DrawCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawSphere(sphere.center, sphere.radius);
            }
        }
    }
}
