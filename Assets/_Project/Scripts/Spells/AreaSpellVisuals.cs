using UnityEngine;

/// <summary>Cuadros de animación de un hechizo de área (los usa MagmaZone).</summary>
[CreateAssetMenu(fileName = "AreaSpellVisuals", menuName = "Wizard/Area Spell Visuals")]
public class AreaSpellVisuals : ScriptableObject
{
    [Tooltip("Mira que sigue al mouse mientras el hechizo está elegido")]
    public Sprite[] aim;
    [Tooltip("Círculo de aviso antes de la erupción (su tamaño marca el radio)")]
    public Sprite[] telegraph;
    public Sprite[] eruption;
    [Tooltip("El charco aparece, se mantiene en bucle y se enfría")]
    public Sprite[] poolStart;
    public Sprite[] poolLoop;
    public Sprite[] poolCooling;
    [Tooltip("Chispas que suben del charco")]
    public Sprite[] ember;
}
