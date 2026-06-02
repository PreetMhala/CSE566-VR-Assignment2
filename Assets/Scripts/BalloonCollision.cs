using UnityEngine;

public class BalloonCollision : MonoBehaviour
{
    // This script goes on the HotAirBalloon parent object
    // It requires a Rigidbody (Is Kinematic) and colliders on children
    
    // Add a large Box Collider to the HotAirBalloon parent that encompasses the whole balloon
    // Or rely on the individual child colliders
    
    private Vector3 lastValidPosition;

    void Start()
    {
        lastValidPosition = transform.position;
    }

    void LateUpdate()
    {
        // Store position each frame if no collision
        lastValidPosition = transform.position;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Stop balloon movement on collision
        // The kinematic rigidbody + colliders on buildings/trees handle this
    }

    // Use trigger-based collision for kinematic rigidbody
    void OnTriggerEnter(Collider other)
    {
        // If we hit something, revert to last valid position
        if (other.gameObject.name != "Terrain" && 
            !other.transform.IsChildOf(transform))
        {
            // Push balloon back slightly
            Vector3 pushDirection = (transform.position - other.transform.position).normalized;
            pushDirection.y = 0;
            transform.position += pushDirection * 0.5f;
        }
    }
}
