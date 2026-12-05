using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveZombieSpawner : MonoBehaviour
{
    [SerializeField] private WaveProgression player;
    [SerializeField] private WaveOneZombie[] startingZombies;
    [SerializeField] private WaveOneZombie[] spawnVariants;
    [SerializeField, Min(1)] private int startingPopulation = 18;
    [SerializeField, Min(0)] private int nearbyAtStart = 2;
    [SerializeField, Min(1)] private int zombiesPerSample = 1;
    [SerializeField, Min(1f)] private float respawnDelay = 18f;

    private const float SpawnInterval = 2.75f;
    private const float PlayerClearance = 14f;
    private const float NearbyLimit = 22f;
    private const float NearbyPathLimit = 32f;
    private const float ZombieClearance = 5f;
    private const float RespawnSeparation = 9f;
    private const int NearbyDirections = 12;

    private sealed class SpawnSite
    {
        public GameObject Sample;
        public readonly List<Vector3> Points = new List<Vector3>();
    }

    private sealed class ZombieSlot
    {
        public WaveOneZombie Zombie;
        public Vector3? LastSpawn;
        public float? ReadyAt;
        public bool OpenNearPlayer;
    }

    private readonly List<SpawnSite> sites = new List<SpawnSite>();
    private readonly List<ZombieSlot> slots = new List<ZombieSlot>();
    private WaveOneZombie[] templates;
    private NavMeshQueryFilter navFilter;
    private NavMeshPath spawnPath;
    private int nextSite;
    private int nextNearbyDirection;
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

        NavMeshAgent agent = spawnVariants[0].GetComponent<NavMeshAgent>();
        navFilter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        spawnPath = new NavMeshPath();
        nextNearbyDirection = Random.Range(0, NearbyDirections);
        nextSpawnAt = Time.time + SpawnInterval;
        FindSpawnSites();
        foreach (WaveOneZombie zombie in startingZombies)
        {
            slots.Add(new ZombieSlot { Zombie = zombie, LastSpawn = zombie.transform.position });
        }
    }

    private void Update()
    {
        if (!player.CollectingSamples || WavePause.BlocksGameplayInput)
        {
            return;
        }

        int openingPopulation = Mathf.Max(startingPopulation, startingZombies.Length);
        int population = openingPopulation + player.SamplesCollected * zombiesPerSample;
        while (slots.Count < population)
        {
            slots.Add(new ZombieSlot
            {
                ReadyAt = Time.time,
                OpenNearPlayer = slots.Count < startingZombies.Length + nearbyAtStart || slots.Count >= openingPopulation
            });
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
            if (slot.ReadyAt is float readyAt && readyAt <= Time.time && TrySpawn(slot))
            {
                break;
            }
        }
    }

    private void FindSpawnSites()
    {
        foreach (GameObject sample in GameObject.FindGameObjectsWithTag("vessel"))
        {
            if (sample.scene != gameObject.scene ||
                !NavMesh.SamplePosition(sample.transform.position, out NavMeshHit center, 3f, navFilter))
            {
                continue;
            }

            var site = new SpawnSite { Sample = sample };
            AddRing(site, center.position, 8f);
            AddRing(site, center.position, 15f);
            if (site.Points.Count > 0)
            {
                sites.Add(site);
            }
        }
    }

    private void AddRing(SpawnSite site, Vector3 center, float radius)
    {
        const int directions = 8;
        for (int i = 0; i < directions; i++)
        {
            float angle = i * (360f / directions);
            Vector3 candidate = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit ground, 2f, navFilter) && HasPath(ground.position, center))
            {
                site.Points.Add(ground.position);
            }
        }
    }

    private bool TrySpawn(ZombieSlot slot)
    {
        bool nearPlayer = slot.OpenNearPlayer || slot.LastSpawn.HasValue;
        if (!TryFindSpawnPoint(slot, nearPlayer, out Vector3 point))
        {
            return false;
        }

        WaveOneZombie template = templates[Random.Range(0, templates.Length)];
        slot.Zombie = Instantiate(template, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
        slot.LastSpawn = point;
        slot.ReadyAt = null;
        return true;
    }

    private bool TryFindSpawnPoint(ZombieSlot slot, bool nearPlayer, out Vector3 point)
    {
        return (!nearPlayer && TryFindObjectivePoint(slot, out point)) || TryFindNearbyPoint(slot, out point);
    }

    private bool TryFindObjectivePoint(ZombieSlot slot, out Vector3 point)
    {
        for (int offset = 0; offset < sites.Count; offset++)
        {
            int index = (nextSite + offset) % sites.Count;
            SpawnSite site = sites[index];
            if (site.Sample == null || !site.Sample.activeInHierarchy)
            {
                continue;
            }

            int firstPoint = Random.Range(0, site.Points.Count);
            for (int i = 0; i < site.Points.Count; i++)
            {
                Vector3 candidate = site.Points[(firstPoint + i) % site.Points.Count];
                if (!CanSpawnAt(slot, candidate))
                {
                    continue;
                }

                point = candidate;
                nextSite = (index + 1) % sites.Count;
                return true;
            }
        }
        point = default;
        return false;
    }

    private bool TryFindNearbyPoint(ZombieSlot slot, out Vector3 point)
    {
        point = default;
        Vector3 playerPosition = player.transform.position;
        if (!NavMesh.SamplePosition(playerPosition, out NavMeshHit center, 3f, navFilter))
        {
            return false;
        }

        for (int offset = 0; offset < NearbyDirections; offset++)
        {
            int direction = (nextNearbyDirection + offset) % NearbyDirections;
            float angle = direction * (360f / NearbyDirections);
            Vector3 side = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            if (TryNearbyRadius(slot, center.position, center.position + side * 18f, out point) ||
                TryNearbyRadius(slot, center.position, center.position + side * 20f, out point))
            {
                nextNearbyDirection = (direction + NearbyDirections / 3) % NearbyDirections;
                return true;
            }
        }
        return false;
    }

    private bool TryNearbyRadius(ZombieSlot slot, Vector3 center, Vector3 candidate, out Vector3 point)
    {
        point = default;
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, navFilter) ||
            (hit.position - player.transform.position).sqrMagnitude > NearbyLimit * NearbyLimit ||
            !CanSpawnAt(slot, hit.position) || !HasPath(hit.position, center))
        {
            return false;
        }

        Vector3[] corners = spawnPath.corners;
        float length = 0f;
        for (int i = 1; i < corners.Length; i++)
        {
            length += Vector3.Distance(corners[i - 1], corners[i]);
        }
        if (length > NearbyPathLimit)
        {
            return false;
        }

        point = hit.position;
        return true;
    }

    private bool HasPath(Vector3 from, Vector3 to)
    {
        return NavMesh.CalculatePath(from, to, navFilter, spawnPath) && spawnPath.status == NavMeshPathStatus.PathComplete;
    }

    private bool CanSpawnAt(ZombieSlot slot, Vector3 point)
    {
        if ((point - player.transform.position).sqrMagnitude < PlayerClearance * PlayerClearance ||
            (slot.LastSpawn is Vector3 last && (point - last).sqrMagnitude < RespawnSeparation * RespawnSeparation))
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
