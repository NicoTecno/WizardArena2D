using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dónde está la punta del báculo en cada cuadro del mago (en unidades del sprite, desde su pivote).
/// Se calcula con Tools > WizardArena > Calcular punta del báculo, que busca el orbe celeste en cada cuadro.
/// </summary>
[CreateAssetMenu(fileName = "SO_StaffTip", menuName = "Wizard/Staff Tip Map")]
public class StaffTipMap : ScriptableObject
{
    public Sprite[] sprites = new Sprite[0];
    public Vector2[] offsets = new Vector2[0];

    private Dictionary<Sprite, Vector2> lookup;

    public bool TryGet(Sprite sprite, out Vector2 offset)
    {
        if (lookup == null || lookup.Count != sprites.Length)
        {
            lookup = new Dictionary<Sprite, Vector2>();
            for (int i = 0; i < sprites.Length && i < offsets.Length; i++)
            {
                if (sprites[i] != null) lookup[sprites[i]] = offsets[i];
            }
        }

        offset = Vector2.zero;
        return sprite != null && lookup.TryGetValue(sprite, out offset);
    }
}
