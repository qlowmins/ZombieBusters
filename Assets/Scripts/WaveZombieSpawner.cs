using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveZombieSpawner : MonoBehaviour
{
    [SerializeField] private WaveProgression player;
    [SerializeField] private WaveOneZombie[] startingZombies;
    [SerializeField] private WaveOneZombie[] spawnVariants;
    [SerializeField, Min(1)] private int startingPopulation = 18;
    [SerializeField, Min(1f)] private float respawnDelay = 10f;

    private const float SpawnInterval = 0.65f;
    private const float PlayerClearance = 14f;
    private const float ZombieClearance = 5f;
    private const float RespawnSeparation = 9f;

    private sealed class SpawnSite
    {
        public GameObject Sample;
        public readonly List<Vector3> Points = new List<Vector3>();
    }

    private sealed class ZombieSlot
    {
        public WaveOneZombie Zombie;
        public SpawnSite LastSite;
        public Vector3 LastSpawn;
        public float? ReadyAt;
    }

    private readonly List<SpawnSite> sites = new List<SpawnSite>();
    private readonly List<ZombieSlot> slots = new List<ZombieSlot>();
    private WaveOneZombie[] templates;
    private int nextSite;
    private float nextSpawnAt;

    private void Start()
    {
        // Keep fresh copies of the local enemy variants available after the originals die.
        var templateRoot = new GameObject("Inactive zombie templates");
        templateRoot.SetActive(false);
        templateRoot.transform.SetParent(transform, false);
        templates = new WaveOneZombie[spawnVariants.Length];
        for (int i = 0; i < spawnVariants.Length; i++)
        {
            templates[i] = Instantiate(spawnVariants[i], templateRoot.transform);
        }

        FindSpawnSites();
        foreach (WaveOneZombie zombie in startingZombies)
        {
            Vector3 position = zombie.transform.position;
            slots.Add(new ZombieSlot { Zombie = zombie, LastSpawn = position, LastSite = NearestSite(position) });
        }
    }

    private void Update()
    {
        if (!player.CollectingSamples || WavePause.BlocksGameplayInput)
        {
            return;
        }

        int population = Mathf.Max(startingPopulation, startingZombies.Length) + player.SamplesCollected;
        while (slots.Count < population)
        {
            slots.Add(new ZombieSlot { ReadyAt = Time.time });
        }

        foreach (ZombieSlot slot in slots)
        {
            if (slot.Zombie == null && !slot.ReadyAt.HasValue)
            {
                slot.ReadyAt = Time.time + respawnDelay;
            }
        }

        if (Time.time < nextSpawnAt)
        {
            return;
        }

        nextSpawnAt = Time.time + SpawnInterval;
        foreach (ZombieSlot slot in slots)
        {
            if (slot.ReadyAt is float readyAt && readyAt <= Time.time &&
                (TrySpawn(slot, true) || (slot.LastSite != null && TrySpawn(slot, false))))
            {
                break;
            }
        }
    }

    private void FindSpawnSites()
    {
        NavMeshAgent agent = spawnVariants[0].GetComponent<NavMeshAgent>();
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        var path = new NavMeshPath();
        foreach (GameObject sample in GameObject.FindGameObjectsWithTag("vessel"))
        {
            if (sample.scene != gameObject.scene ||
                !NavMesh.SamplePosition(sample.transform.position, out NavMeshHit center, 3f, filter))
            {
                continue;
            }

            var site = new SpawnSite { Sample = sample };
            AddRing(site, center.position, 8f, filter, path);
            AddRing(site, center.position, 15f, filter, path);
            if (site.Points.Count > 0)
            {
                sites.Add(site);
            }
        }
    }

    private static void AddRing(SpawnSite site, Vector3 center, float radius, NavMeshQueryFilter filter, NavMeshPath path)
    {
        const int directions = 8;
        for (int i = 0; i < directions; i++)
        {
            float angle = i * (360f / directions);
            Vector3 candidate = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit ground, 2f, filter) &&
                NavMesh.CalculatePath(ground.position, center, filter, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                site.Points.Add(ground.position);
            }
        }
    }

    private SpawnSite NearestSite(Vector3 position)
    {
        SpawnSite nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (SpawnSite site in sites)
        {
            float distance = (site.Sample.transform.position - position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = site;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private bool TrySpawn(ZombieSlot slot, bool avoidLastSite)
    {
        for (int offset = 0; offset < sites.Count; offset++)
        {
            int index = (nextSite + offset) % sites.Count;
            SpawnSite site = sites[index];
            if (site.Sample == null || !site.Sample.activeInHierarchy || (avoidLastSite && site == slot.LastSite))
            {
                continue;
            }

            int firstPoint = Random.Range(0, site.Points.Count);
            for (int i = 0; i < site.Points.Count; i++)
            {
                Vector3 point = site.Points[(firstPoint + i) % site.Points.Count];
                if (!CanSpawnAt(slot, point))
                {
                    continue;
                }

                WaveOneZombie template = templates[Random.Range(0, templates.Length)];
                slot.Zombie = Instantiate(template, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                slot.LastSite = site;
                slot.LastSpawn = point;
                slot.ReadyAt = null;
                nextSite = (index + 1) % sites.Count;
                return true;
            }
        }
        return false;
    }

    private bool CanSpawnAt(ZombieSlot slot, Vector3 point)
    {
        if ((point - player.transform.position).sqrMagnitude < PlayerClearance * PlayerClearance ||
            (slot.LastSite != null && (point - slot.LastSpawn).sqrMagnitude < RespawnSeparation * RespawnSeparation))
        {
            return false;
        }

        foreach (ZombieSlot other in slots)
        {
            if (other.Zombie != null &&
                (point - other.Zombie.transform.position).sqrMagnitude < ZombieClearance * ZombieClearance)
            {
                return false;
            }
        }
        return true;
    }
}
