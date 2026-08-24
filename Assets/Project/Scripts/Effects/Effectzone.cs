using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public abstract class EffectZone : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] protected int maxAffectedEnemies = 4;

    [SerializeField] private GameObject despawnVfxPrefab;

    private readonly HashSet<Enemy> processedEnemies = new();
    private readonly List<Enemy> affectedEnemies = new();

    private int affectedCount;
    private bool isDestroying;

    public int AffectedCount => affectedCount;

    protected virtual bool EffectPersistsAfterExit => false;

    protected virtual void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;
    }

    public void SetMaxAffectedEnemies(int value)
    {
        maxAffectedEnemies = Mathf.Max(1, value);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDestroying)
            return;

        Enemy enemy = other.GetComponent<Enemy>();

        if (enemy == null || !enemy.IsAlive)
            return;

        if (processedEnemies.Contains(enemy))
            return;

        if (affectedCount >= maxAffectedEnemies)
            return;

        processedEnemies.Add(enemy);
        affectedEnemies.Add(enemy);

        affectedCount++;

        ApplyEffect(enemy);

        if (affectedCount >= maxAffectedEnemies)
        {
            DestroyZone();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Enemy enemy = other.GetComponent<Enemy>();

        if (enemy == null)
            return;

        if (!affectedEnemies.Remove(enemy))
            return;

        if (!EffectPersistsAfterExit)
        {
            RemoveEffect(enemy);
        }
    }

    private void Update()
    {
        for (int i = affectedEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = affectedEnemies[i];

            if (enemy == null ||
                !enemy.gameObject.activeInHierarchy ||
                !enemy.IsAlive)
            {
                affectedEnemies.RemoveAt(i);
            }
        }
    }

    private void DestroyZone()
    {
        if (isDestroying)
            return;

        isDestroying = true;

        if (!EffectPersistsAfterExit)
        {
            foreach (Enemy enemy in affectedEnemies)
            {
                if (enemy != null)
                {
                    RemoveEffect(enemy);
                }
            }
        }

        affectedEnemies.Clear();

        if (despawnVfxPrefab != null)
        {
            Instantiate(
                despawnVfxPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (isDestroying)
            return;

        if (EffectPersistsAfterExit)
            return;

        foreach (Enemy enemy in affectedEnemies)
        {
            if (enemy != null)
            {
                RemoveEffect(enemy);
            }
        }
    }

    protected abstract void ApplyEffect(Enemy enemy);

    protected abstract void RemoveEffect(Enemy enemy);
}