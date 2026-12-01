using Game.Levels;
using UnityEngine;

/// <summary>Oro y EXP que suelta un enemigo al morir.</summary>
[RequireComponent(typeof(Health))]
public class EnemyLoot : MonoBehaviour
{
    [Header("Oro")]
    [SerializeField] private GameObject goldPrefab;
    [Tooltip("Mínimo y máximo de oro que suelta")]
    [SerializeField] private Vector2Int gold = new Vector2Int(4, 8);

    [Header("Experiencia")]
    [SerializeField] private GameObject experiencePrefab;
    [Tooltip("Mínimo y máximo de EXP que suelta")]
    [SerializeField] private Vector2Int experience = new Vector2Int(4, 6);

    [SerializeField] private int piecesPerType = 2;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        health.Died += Drop;
    }

    private void OnDestroy()
    {
        if (health != null) health.Died -= Drop;
    }

    private void Drop()
    {
        LootSpawner.Spawn(goldPrefab, transform.position, LevelContext.ScaleLoot(Random.Range(gold.x, gold.y + 1)), piecesPerType);
        LootSpawner.Spawn(experiencePrefab, transform.position,
                          LevelContext.ScaleLoot(Random.Range(experience.x, experience.y + 1)), piecesPerType);
    }
}
