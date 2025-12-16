using UnityEngine;

public class NoBouncePhysics : MonoBehaviour
{
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnCollisionStay(Collision collision)
    {
        // Reducir rebotes
        if (rb.velocity.magnitude > 2f)
        {
            rb.velocity *= 0.9f;
        }
    }
}