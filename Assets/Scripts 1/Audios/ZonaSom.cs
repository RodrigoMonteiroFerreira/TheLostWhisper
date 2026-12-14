using UnityEngine;

public class ZonaDeSom : MonoBehaviour
{
    private AudioSource som;

    void Awake() => som = GetComponent<AudioSource>();

    void OnTriggerEnter2D(Collider2D outro)
    {
        if (outro.CompareTag("Player")) som.Play();
    }

    void OnTriggerExit2D(Collider2D outro)
    {
        if (outro.CompareTag("Player")) som.Stop();
    }
}