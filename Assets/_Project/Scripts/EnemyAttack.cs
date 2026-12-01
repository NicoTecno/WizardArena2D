using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Parámetros de Ataque")]
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackInterval = 1.0f; // Tiempo en segundos entre cada ataque

    private static readonly int AttackTrigger = Animator.StringToHash("Attack");

    private float nextAttackTime = 0f;
    private Animator animator;
    private bool hasAttackAnimation;

    private void Awake()
    {
        // Solo los enemigos con animación de ataque (los slimes de lava) la reproducen
        animator = GetComponent<Animator>();
        if (animator == null) return;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == AttackTrigger) hasAttackAnimation = true;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (Time.time >= nextAttackTime && PlayerDamage.TryDamage(collision.collider, attackDamage))
        {
            nextAttackTime = Time.time + attackInterval;
            if (hasAttackAnimation) animator.SetTrigger(AttackTrigger);
            Game.Core.GameAudio.Play("enemy_attack", 0.7f);
        }
    }
}