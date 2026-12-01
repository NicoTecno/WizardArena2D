using UnityEngine;

/// <summary>
/// Único camino para que un ataque (balas, láseres, pinchos, misiles, enemigos) dañe al jugador.
/// </summary>
public static class PlayerDamage
{
    /// <summary>
    /// Si el collider es del jugador le aplica el daño y devuelve true (aunque esté invulnerable),
    /// así los proyectiles saben que lo tocaron. Si es otra cosa, devuelve false.
    /// </summary>
    public static bool TryDamage(Collider2D collider, float amount)
    {
        if (collider == null) return false;

        PlayerHealth player = collider.GetComponentInParent<PlayerHealth>();
        if (player == null) return false;

        player.TakeDamage(amount);
        return true;
    }
}
