using System.Collections;
using UnityEngine;

/// <summary>
/// IA simples de inimigo: patrulha, persegue o jogador e ataca.
/// Também causa dano por proximidade (contacto).
/// Requer Rigidbody2D (Freeze Rotation Z), Collider2D e Health (no inimigo).
/// O jogador tem de ter a Tag "Player" e o script PlayerController.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    private enum State { Patrol, Chase, Dead }

    [Header("Movimento")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private float patrolDistance = 3f;

    [Header("Deteção")]
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float loseSightRange = 9f;
    [SerializeField] private float maxHeightDifference = 2f;

    [Header("Ataque")]
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float attackWindup = 0.35f;
    [SerializeField] private float attackRecovery = 0.3f;

    [Header("Dano por proximidade")]
    [SerializeField] private float contactRange = 1f;
    [SerializeField] private int contactDamage = 5;
    [SerializeField] private float contactInterval = 0.8f;

    [Header("Morte")]
    [SerializeField] private float destroyDelay = 2f;

    private Rigidbody2D rb;
    private Animator anim;
    private Health health;
    private Collider2D col;
    private Transform player;
    private PlayerController playerCtrl;

    private State state = State.Patrol;
    private float startX;
    private int dir = 1;
    private bool isAttacking;
    private float nextAttackTime;
    private float nextContactTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<Health>();
        col = GetComponent<Collider2D>();
        health.OnDied.AddListener(Die);
        health.OnDamaged.AddListener(OnHurt);
    }

    private void Start()
    {
        startX = transform.position.x;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCtrl = p.GetComponent<PlayerController>();
            if (playerCtrl == null) playerCtrl = p.GetComponentInParent<PlayerController>();
        }

        if (playerCtrl == null)
            Debug.LogWarning("EnemyAI: não encontrei o PlayerController no objeto com a Tag 'Player'.", this);
    }

    private bool PlayerValid()
    {
        return player != null && playerCtrl != null && !playerCtrl.IsDead;
    }

    private void Update()
    {
        if (state == State.Dead) return;

        TryContactDamage();

        if (isAttacking) return;

        if (!PlayerValid())
        {
            state = State.Patrol;
            return;
        }

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool sameLevel = dy <= maxHeightDifference;

        if (sameLevel && dx <= attackRange && Time.time >= nextAttackTime)
        {
            StartCoroutine(Attack());
        }
        else if (sameLevel && dx <= (state == State.Chase ? loseSightRange : detectionRange))
        {
            state = State.Chase;
        }
        else
        {
            state = State.Patrol;
        }

        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(DesiredVelocityX()));
    }

    private void FixedUpdate()
    {
        if (state == State.Dead || isAttacking)
        {
            SetVelocityX(0f);
            return;
        }

        float vx = DesiredVelocityX();
        if (Mathf.Abs(vx) > 0.01f) Face(vx > 0 ? 1 : -1);
        SetVelocityX(vx);
    }

    private float DesiredVelocityX()
    {
        if (state == State.Chase && player != null)
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) <= attackRange * 0.9f) return 0f; // já está perto, espera pelo cooldown
            return Mathf.Sign(dx) * chaseSpeed;
        }

        if (state == State.Patrol)
        {
            float x = transform.position.x;
            if (x >= startX + patrolDistance) dir = -1;
            else if (x <= startX - patrolDistance) dir = 1;
            return dir * patrolSpeed;
        }

        return 0f;
    }

    private void TryContactDamage()
    {
        if (!PlayerValid()) return;
        if (Time.time < nextContactTime) return;

        if (Vector2.Distance(transform.position, player.position) <= contactRange)
        {
            playerCtrl.TakeDamage(contactDamage);
            nextContactTime = Time.time + contactInterval;
        }
    }

    private IEnumerator Attack()
    {
        isAttacking = true;
        if (player != null) Face(player.position.x > transform.position.x ? 1 : -1);
        if (anim != null) anim.SetTrigger("Attack");

        yield return new WaitForSeconds(attackWindup);

        if (state != State.Dead && PlayerValid())
        {
            float dx = Mathf.Abs(player.position.x - transform.position.x);
            if (dx <= attackRange * 1.2f)
            {
                playerCtrl.TakeDamage(damage);
            }
        }

        nextAttackTime = Time.time + attackCooldown;
        yield return new WaitForSeconds(attackRecovery);
        isAttacking = false;
    }

    private void OnHurt()
    {
        if (anim != null && !health.IsDead) anim.SetTrigger("Hurt");
    }

    private void Die()
    {
        state = State.Dead;
        StopAllCoroutines();
        isAttacking = false;
        SetVelocityX(0f);
        if (anim != null) anim.SetTrigger("Die");
        if (col != null) col.enabled = false;
        rb.bodyType = RigidbodyType2D.Static;
        Destroy(gameObject, destroyDelay);
    }

    private void Face(int d)
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * d;
        transform.localScale = s;
    }

    private void SetVelocityX(float x)
    {
        if (rb.bodyType == RigidbodyType2D.Static) return;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
#else
        rb.velocity = new Vector2(x, rb.velocity.y);
#endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, contactRange);
    }
}