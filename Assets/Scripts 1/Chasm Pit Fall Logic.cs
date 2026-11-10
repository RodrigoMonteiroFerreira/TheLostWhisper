using UnityEngine;

public class PlayerChasmDetector : MonoBehaviour
{
    private Vector2 lastSafePosition;
    private bool isInChasm = false;
    private bool isSwinging = false; // Set this true from your pendulum script when swinging

    void Update()
    {
        // Remember last safe grounded position while not in a chasm and not swinging
        if (!isInChasm && !isSwinging)
        {
            lastSafePosition = transform.position;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Chasm"))
        {
            isInChasm = true;
            if (!isSwinging)
            {
                FallIntoChasm();
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Chasm"))
        {
            isInChasm = false;
        }
    }

    public void FallIntoChasm()
    {
        // Reset player back to safety (add flash/respawn animation here)
        transform.position = lastSafePosition;
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        Debug.Log("Fell into chasm! Resetting position...");
    }
}