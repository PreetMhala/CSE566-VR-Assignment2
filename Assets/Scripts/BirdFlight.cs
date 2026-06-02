using UnityEngine;

public class BirdFlight : MonoBehaviour
{
    [Header("Flight Settings")]
    public float speed = 12f;
    public float rotationSpeed = 2.5f;
    public float bankAngle = 35f;

    [Header("Waypoints - Set in Inspector")]
    public Vector3[] waypoints;

    private int currentWaypoint = 0;
    private bool isPaused = false;

    void Start()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogWarning(gameObject.name + ": No waypoints assigned!");
            return;
        }

        // Start at first waypoint
        transform.position = waypoints[0];

        // Look toward second waypoint initially
        if (waypoints.Length > 1)
        {
            Vector3 dir = (waypoints[1] - waypoints[0]).normalized;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    void Update()
    {
        // Skip waypoint movement when paused (BirdFeeding takes over)
        if (isPaused) return;

        if (waypoints == null || waypoints.Length < 2) return;

        Vector3 target = waypoints[currentWaypoint];
        Vector3 direction = target - transform.position;
        float distance = direction.magnitude;

        if (distance < 3f)
        {
            // Move to next waypoint, loop back to start
            currentWaypoint = (currentWaypoint + 1) % waypoints.Length;
            return;
        }

        direction.Normalize();

        // Move toward waypoint
        transform.position += direction * speed * Time.deltaTime;

        // === QUATERNION ROTATIONS ===

        // 1. Base rotation: YAW + PITCH
        Quaternion targetRotation = Quaternion.LookRotation(direction);

        // 2. Calculate ROLL (banking into turns)
        Vector3 localTarget = transform.InverseTransformPoint(target);
        float turnAngle = Mathf.Atan2(localTarget.x, localTarget.z) * Mathf.Rad2Deg;

        // Bank rotation (roll around forward axis)
        float roll = Mathf.Clamp(-turnAngle * 0.5f, -bankAngle, bankAngle);
        Quaternion bankRotation = Quaternion.Euler(0f, 0f, roll);

        // 3. Combine using quaternion multiplication
        Quaternion finalRotation = targetRotation * bankRotation;

        // 4. Smooth interpolation using SLERP
        transform.rotation = Quaternion.Slerp(transform.rotation, finalRotation, rotationSpeed * Time.deltaTime);
    }

    // ── Public API for BirdFeeding ──

    /// <summary>Pause waypoint flight (BirdFeeding will control movement).</summary>
    public void PauseFlight()
    {
        isPaused = true;
    }

    /// <summary>Resume waypoint flight from current waypoint.</summary>
    public void ResumeFlight()
    {
        isPaused = false;
    }

    /// <summary>Set the current waypoint index (used when resuming after feeding).</summary>
    public void SetCurrentWaypoint(int index)
    {
        if (waypoints != null && index >= 0 && index < waypoints.Length)
            currentWaypoint = index;
    }

    /// <summary>Get the current waypoint index.</summary>
    public int GetCurrentWaypoint()
    {
        return currentWaypoint;
    }
}
