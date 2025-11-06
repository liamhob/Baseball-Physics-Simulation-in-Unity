using UnityEngine;

/// <summary>
/// Makes the strike zone transparent or semi-transparent
/// Attach this to the strike zone GameObject
/// </summary>
public class TransparentStrikeZone : MonoBehaviour
{
    [Header("Transparency Settings")]
    [Tooltip("Alpha transparency (0 = fully transparent, 1 = fully opaque)")]
    [Range(0f, 1f)]
    public float alpha = 0.3f;

    [Tooltip("Apply transparency on start")]
    public bool applyOnStart = true;

    [Tooltip("Keep wireframe outline visible")]
    public bool showWireframeOutline = true;

    [Tooltip("Wireframe color")]
    public Color wireframeColor = new Color(0f, 1f, 0f, 0.5f);

    void Start()
    {
        if (applyOnStart)
        {
            ApplyTransparency();
        }
    }

    /// <summary>
    /// Apply transparency to all renderers on this object and its children
    /// </summary>
    public void ApplyTransparency()
    {
        // Get all renderers including children
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            // Process each material
            foreach (Material mat in renderer.materials)
            {
                // Enable transparency
                SetMaterialTransparent(mat);
                
                // Set alpha value
                Color color = mat.color;
                color.a = alpha;
                mat.color = color;
            }
        }

        Debug.Log($"TransparentStrikeZone: Applied transparency (alpha={alpha}) to {renderers.Length} renderers");
    }

    /// <summary>
    /// Set material to transparent rendering mode
    /// </summary>
    void SetMaterialTransparent(Material material)
    {
        // Set to transparent rendering mode
        material.SetFloat("_Mode", 3);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
    }

    /// <summary>
    /// Change alpha value at runtime
    /// </summary>
    public void SetAlpha(float newAlpha)
    {
        alpha = Mathf.Clamp01(newAlpha);
        ApplyTransparency();
    }

    /// <summary>
    /// Make completely invisible
    /// </summary>
    public void MakeInvisible()
    {
        SetAlpha(0f);
    }

    /// <summary>
    /// Make fully opaque
    /// </summary>
    public void MakeOpaque()
    {
        SetAlpha(1f);
    }

    void OnDrawGizmos()
    {
        if (showWireframeOutline)
        {
            // Draw wireframe outline in Scene view
            Gizmos.color = wireframeColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
