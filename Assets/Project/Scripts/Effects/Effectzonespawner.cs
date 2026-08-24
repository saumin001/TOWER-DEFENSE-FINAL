using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EffectZoneSpawner : MonoBehaviour
{
    [Header("Checkpoint")]
    [SerializeField] private Transform[] checkpoints = new Transform[4];

    [Header("Prefab")]
    [SerializeField] private StatModifierZone effectZonePrefab;

    [Header("Spawn")]
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private int maxActiveZones = 2;

    [Header("Effect")]
    [SerializeField] private int maxAffectedEnemies = 4;

    [Header("Speed")]
    [Range(0f, 1f)][SerializeField] private float slowPercent = 0.3f;
    [Range(0f, 2f)][SerializeField] private float speedPercent = 0.3f;

    [Header("HP")]
    [Range(0f, 1f)][SerializeField] private float damagePercent = 0.3f;
    [Range(0f, 1f)][SerializeField] private float healPercent = 0.3f;

    private readonly List<StatModifierZone> activeZones = new();
    private readonly Dictionary<int, StatModifierZone> occupied = new();
    private readonly List<int> available = new();

    private enum ZoneType { Slow, Speed, Damage, Heal }

    private void Start()
    {
        if (!ValidateSetup()) { enabled = false; return; }
        StartCoroutine(SpawnLoop());
    }

    private bool ValidateSetup()
    {
        if (effectZonePrefab == null)
        {
            Debug.LogError("[EffectZoneSpawner] Chưa gán Stat Modifier Zone Prefab.", this);
            return false;
        }

        if (checkpoints == null || checkpoints.Length != 4)
        {
            Debug.LogError("[EffectZoneSpawner] Cần đúng 4 Checkpoint.", this);
            return false;
        }

        foreach (Transform checkpoint in checkpoints)
        {
            if (checkpoint == null)
            {
                Debug.LogError("[EffectZoneSpawner] Có Checkpoint chưa được gán.", this);
                return false;
            }
        }

        return maxActiveZones > 0 && maxAffectedEnemies > 0;
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            Cleanup();

            if (activeZones.Count < maxActiveZones)
                SpawnRandomZone();
        }
    }

    private void Cleanup()
    {
        for (int i = activeZones.Count - 1; i >= 0; i--)
            if (activeZones[i] == null)
                activeZones.RemoveAt(i);

        available.Clear();

        foreach (var pair in occupied)
            if (pair.Value == null)
                available.Add(pair.Key);

        foreach (int index in available)
            occupied.Remove(index);
    }

    private void SpawnRandomZone()
    {
        available.Clear();

        for (int i = 0; i < checkpoints.Length; i++)
            if (!occupied.ContainsKey(i))
                available.Add(i);

        if (available.Count == 0)
            return;

        int checkpointIndex = available[Random.Range(0, available.Count)];
        ZoneType type = (ZoneType)Random.Range(0, 4);

        float speed = 0f;
        float hp = 0f;

        switch (type)
        {
            case ZoneType.Slow: speed = -slowPercent; break;
            case ZoneType.Speed: speed = speedPercent; break;
            case ZoneType.Damage: hp = -damagePercent; break;
            case ZoneType.Heal: hp = healPercent; break;
        }

        StatModifierZone zone = Instantiate(
            effectZonePrefab,
            checkpoints[checkpointIndex].position,
            Quaternion.identity
        );

        zone.Init(speed, hp, maxAffectedEnemies);

        activeZones.Add(zone);
        occupied[checkpointIndex] = zone;
    }
}