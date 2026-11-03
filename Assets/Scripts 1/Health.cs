using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Vida genérica. Usa-se no jogador E nos inimigos.
/// </summary>
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [Tooltip("Segundos de invencibilidade depois de levar dano (0 = sem invencibilidade).")]
    [SerializeField] private float invincibilityTime = 0f;

    public UnityEvent<int, int> OnHealthChanged; // (vida atual, vida máxima)
    public UnityEvent OnDamaged;
    public UnityEvent OnDied;

    public int Current { get; private set; }
    public int Max => maxHealth;
    public bool IsDead { get; private set; }

    private float lastHitTime = -999f;

    private void Awake()
    {
        Current = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (Time.time - lastHitTime < invincibilityTime) return;

        lastHitTime = Time.time;
        Current = Mathf.Max(0, Current - amount);
        OnHealthChanged?.Invoke(Current, maxHealth);
        OnDamaged?.Invoke();

        if (Current == 0)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }
}
