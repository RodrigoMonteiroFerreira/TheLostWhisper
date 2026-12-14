using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SonsJogador : MonoBehaviour
{
    [Header("Audio Source")]
    [SerializeField] private AudioSource fonte;

    [Header("Passos")]
    [SerializeField] private AudioClip[] passosTerra;
    [SerializeField] private AudioClip[] passosPedra;
    [SerializeField] private float intervaloPassos = 0.4f;

    [Header("Salto")]
    [SerializeField] private AudioClip somSalto;

    [Header("Aterragem")]
    [SerializeField] private AudioClip aterragemTerra;
    [SerializeField] private AudioClip aterragemPedra;

    [Header("Deteção de chão")]
    [SerializeField] private float distanciaChao = 1f;
    [SerializeField] private LayerMask camadaChao;

    private Rigidbody2D rb;
    private bool estavaNoChao = true;
    private float temporizadorPassos;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    void Update()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, distanciaChao, camadaChao);
        bool noChao = hit.collider != null;

        // Salto: estava no chão, já não está, e está a subir
        if (estavaNoChao && !noChao && rb.linearVelocity.y > 0.1f)
        {
            Tocar(somSalto);
        }

        // Aterragem: acabou de tocar no chão
        if (!estavaNoChao && noChao)
        {
            Tocar(Escolher(hit.collider.tag, aterragemTerra, aterragemPedra));
            temporizadorPassos = intervaloPassos;
        }

        // Passos: no chão e a andar
        if (noChao && Mathf.Abs(rb.linearVelocity.x) > 0.1f)
        {
            temporizadorPassos -= Time.deltaTime;
            if (temporizadorPassos <= 0f)
            {
                AudioClip[] lista = Escolher(hit.collider.tag, passosTerra, passosPedra);
                if (lista != null && lista.Length > 0)
                    Tocar(lista[Random.Range(0, lista.Length)], true);
                temporizadorPassos = intervaloPassos;
            }
        }
        else
        {
            temporizadorPassos = 0f;
        }

        estavaNoChao = noChao;
    }

    private T Escolher<T>(string tag, T terra, T pedra)
    {
        return tag switch
        {
            "Terra" => terra,
            "Pedra" => pedra,
            _ => default
        };
    }

    private void Tocar(AudioClip clip, bool variarPitch = false)
    {
        if (clip == null) return;
        fonte.pitch = variarPitch ? Random.Range(0.95f, 1.05f) : 1f;
        fonte.PlayOneShot(clip);
    }
}