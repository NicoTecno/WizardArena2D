using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Spells.Effects;

// Los valores nuevos van siempre al final: el archivo de guardado guarda el número
public enum ElementType { Fire, Ice, Lightning, Earth, Magma }

/// <summary>Valores de un hechizo en un nivel concreto.</summary>
[Serializable]
public class SpellLevel
{
    [Tooltip("EXP para llegar a este nivel (activar o mejorar)")]
    public int experienceCost = 25;
    public float damage = 10f;
    [Tooltip("Segundos entre disparos")]
    public float fireInterval = 0.25f;
    [Tooltip("Enemigos que atraviesa antes de impactar")]
    public int pierce = 0;
    [Tooltip("Solo hechizos de área: radio del daño y del charco")]
    public float areaRadius = 2f;
    [Tooltip("Solo hechizos de área: segundos que dura el charco")]
    public float poolDuration = 3f;
}

[CreateAssetMenu(fileName = "NewElementData", menuName = "Wizard/Element Data")]
public class ElementData : ScriptableObject
{
    [Header("Configuración Básica")]
    public ElementType elementType;
    public string elementName;
    public Color elementColor = Color.red;
    [TextArea(1, 3)] public string description;

    [Header("Economía")]
    [Tooltip("Oro para comprarlo en el Grimorio (el Fuego ya viene incluido)")]
    public int goldCost = 100;

    [Tooltip("Hechizo que no se compra: se consigue en una sala secreta (mientras no se tenga, el Grimorio muestra la pista)")]
    public bool exclusive;
    [TextArea(1, 2)] public string unlockHint = "Se encuentra en algún lugar secreto.";

    [Header("Hechizo de área (en vez de proyectil)")]
    [Tooltip("Al hacer clic cae en el punto elegido en vez de salir disparado")]
    public bool areaSpell;
    [Tooltip("Distancia máxima a la que se puede lanzar")]
    public float castRange = 9f;
    public AreaSpellVisuals areaVisuals;

    [Header("Niveles (1, 2 y 3)")]
    public SpellLevel[] levels = { new SpellLevel(), new SpellLevel(), new SpellLevel() };

    [Header("Visuales y Animaciones")]
    public RuntimeAnimatorController animatorController;
    [Tooltip("Icono para la barra de hechizos")]
    public Sprite icon;
    [Tooltip("Cuadros del proyectil, si no usa un Animator")]
    public Sprite[] projectileFrames;
    public float projectileFrameRate = 10f;

    [Header("Efectos Sonoros")]
    public AudioClip spellSFX;

    [Header("Parámetros del Proyectil")]
    public float projectileSpeed = 15f;
    public float lifetime = 3f;

    [Header("Ajustes de Tamaño y Colisión")]
    public float visualScale = 2f;         // Qué tan GRANDE se ve el dibujo (ej: 2.5 para Fireball)
    public float realColliderRadius = 0.2f; // El radio REAL de choque en el mundo (ej: 0.2)
    public Vector2 colliderOffset = Vector2.zero; // Para centrar el choque en la cabeza

    [Header("Efectos de Impacto (Strategy Pattern)")]
    public List<EffectStrategy> effects = new List<EffectStrategy>();

    /// <summary>Valores del nivel pedido (1 a 3).</summary>
    public SpellLevel GetLevel(int level)
    {
        return levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)];
    }

    /// <summary>Resumen para mostrar en el Grimorio.</summary>
    public string Describe(int level)
    {
        SpellLevel stats = GetLevel(level);
        string text = $"Daño {stats.damage:0} · {1f / stats.fireInterval:0.0} disparos/s";
        if (areaSpell) text += $" · en área (radio {stats.areaRadius:0.#}) · charco {stats.poolDuration:0.#} s";
        else if (stats.pierce > 0) text += $" · atraviesa {stats.pierce}";

        foreach (EffectStrategy effect in effects)
        {
            if (effect != null) text += " · " + effect.Describe(level);
        }
        return text;
    }
}
