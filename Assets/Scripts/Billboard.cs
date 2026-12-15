using UnityEngine;

/// <summary>
/// Rotates the object to face the camera (2.5D billboard).
/// lockYAxis = true  -> rotates only around the Y axis, stays upright (recommended for grounded objects)
/// lockYAxis = false -> fully faces the camera, including tilting up/down
/// </summary>

[ExecuteAlways]
public class Billboard : MonoBehaviour
{
    [SerializeField] private bool lockYAxis = true;
    [SerializeField] private Camera targetCamera; // Falls back to Camera.main if not assigned

    private void LateUpdate()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;

        if (lockYAxis)
        {
            // Flatten direction so the object doesn't tilt
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return; // Camera looking straight down/up
        }

        transform.rotation = Quaternion.LookRotation(forward.normalized);
    }
}