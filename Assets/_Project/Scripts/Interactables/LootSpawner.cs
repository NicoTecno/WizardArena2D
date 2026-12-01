using UnityEngine;

/// <summary>Reparte un total de oro o EXP en varias piezas. Lo usan los enemigos y el cofre.</summary>
public static class LootSpawner
{
    public static void Spawn(GameObject prefab, Vector3 position, int total, int pieces)
    {
        if (prefab == null || total <= 0) return;

        pieces = Mathf.Clamp(pieces, 1, total);
        for (int i = 0; i < pieces; i++)
        {
            GameObject piece = Object.Instantiate(prefab, position, Quaternion.identity);
            if (piece.TryGetComponent(out LootItem item))
            {
                // El resto de la división se suma a las primeras piezas
                item.SetAmount(total / pieces + (i < total % pieces ? 1 : 0));
            }
        }
    }
}
