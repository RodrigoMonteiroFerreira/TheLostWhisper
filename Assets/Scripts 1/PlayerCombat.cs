using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ataque corpo a corpo do jogador. Tecla J ou botão esquerdo do rato.
/// O attackPoint deve ser um objeto filho do jogador, à frente dele.
/// </summary>
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(Health))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 0.8f;
    [SerializeField] private int damage = 25;
    [SerializeField] private float attackCooldown = 0.5f;
    [Tooltip("Tempo até o golpe acertar (sincronizar com a animação).")]
    [SerializeField] private float hitDelay = 0.15f;
    [Tooltip("Tempo total em que o jogador fica parado a atacar.")]
    [SerializeField] private float attackLock = 0.3f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private KeyCode attackKey = KeyCode.J;

    private PlayerController controller;
    private Health health;
    private Animator anim;
    private float nextAttackTime;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        anim = GetComponent<Animator>();
    }

    private void Update()
    {
        if (health.IsDead) return;

        bool pressed = Input.GetKeyDown(attackKey) || Input.GetMouseButtonDown(0);
        if (pressed && Time.time >= nextAttackTime)
        {
            StartCoroutine(Attack());
        }
    }

    private IEnumerator Attack()
    {
        nextAttackTime = Time.time + attackCooldown;
        controller.CanMove = false;
        if (anim != null) anim.SetTrigger("Attack");

        yield return new WaitForSeconds(hitDelay);

        if (!health.IsDead)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);
            HashSet<Health> alreadyHit = new HashSet<Health>();
            foreach (Collider2D c in hits)
            {
                Health h = c.GetComponentInParent<Health>();
                if (h != null && alreadyHit.Add(h))
                {
                    h.TakeDamage(damage);
                }
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, attackLock - hitDelay));
        if (!health.IsDead) controller.CanMove = true;
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}
