using System.Collections.Generic;
using UnityEngine;
using Game.Spells.Effects;

public enum ElementType { Fire, Ice, Lightning, Earth }

[CreateAssetMenu(fileName = "NewElementData", menuName = "Wizard/Element Data")]
public class ElementData : ScriptableObject
{
    [Header("Configuración Básica")]
    public ElementType elementType;
    public string elementName;
    public Color elementColor = Color.red;

    [Header("Visuales y Animaciones")]
    public RuntimeAnimatorController animatorController;

    [Header("Efectos Sonoros")]
    public AudioClip spellSFX;

    [Header("Parámetros del Proyectil")]
    public float damage = 10f;
    public float projectileSpeed = 15f;
    public float lifetime = 3f;
    public float projectileScale = 1f;

    [Header("Ajustes de Tamaño y Colisión")]
    public float visualScale = 2f;         // Qué tan GRANDE se ve el dibujo (ej: 2.5 para Fireball)
    public float realColliderRadius = 0.2f; // El radio REAL de choque en el mundo (ej: 0.2)
    public Vector2 colliderOffset = Vector2.zero; // Para centrar el choque en la cabeza

    [Header("Efectos de Impacto (Strategy Pattern)")]
    public List<EffectStrategy> effects = new List<EffectStrategy>();
}