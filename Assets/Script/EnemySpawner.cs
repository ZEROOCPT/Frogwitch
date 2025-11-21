
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn Pool")]
    public List<EnemyEntry> enemyPool = new List<EnemyEntry>();

    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    [Header("Pattern Settings")]
    public string[] elements = { "Fire", "Water", "Air", "Wood", "Lightning" };
    public int minPattern = 1;
    public int maxPattern = 5;

    [Header("Boss Settings")]
    public int bossExtraLength = 5;
    public int bossHP = 3;

    [Header("Spawn Timing")]
    public float spawnInterval = 1.5f;
    public float startDelay = 2f;
    public float patternIncreaseInterval = 10f;



    [Header("Level Settings")]
    public int enemiesPerLevelStart = 20;
    public int enemiesIncrementPerLevel = 5;

    [Header("Background Settings")]
    public PauseManager pauseManager;

    [Header("Enemy Speed Settings")]
    public float enemySpeedDecreasePerLevel = 0.1f;

    private int currentLevel = 1;
    private int currentPatternLength;
    private int enemiesSpawnedThisLevel = 0;
    private int totalEnemiesThisLevel;
    private bool bossSpawned = false;
    private float nextPatternIncreaseTime;
    private Transform player;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        currentPatternLength = minPattern;
        totalEnemiesThisLevel = enemiesPerLevelStart;
        nextPatternIncreaseTime = Time.time + patternIncreaseInterval;
        StartCoroutine(StartLevelWithDelay(startDelay));
    }

    IEnumerator StartLevelWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(LevelSpawner());
    }

    IEnumerator LevelSpawner()
    {
        int healerSpawned = 0;
        bool maxPatternReached = false;
        float bossSpawnDelay = 10f;

        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (!maxPatternReached && Time.time >= nextPatternIncreaseTime && currentPatternLength < maxPattern)
            {
                currentPatternLength++;
                nextPatternIncreaseTime = Time.time + patternIncreaseInterval;
                Debug.Log($"Pattern length increased: {currentPatternLength}");
            }

            if (!maxPatternReached && currentPatternLength >= maxPattern)
            {
                maxPatternReached = true;
                Debug.Log("Max pattern reached! Waiting before boss...");
                StartCoroutine(SpawnBossAfterDelay(bossSpawnDelay));
            }

            if (!bossSpawned)
            {
                EnemyVariant variantToSpawn = EnemyVariant.Normal;

                if (healerSpawned < 3 && Random.value < 0.15f)
                {
                    variantToSpawn = EnemyVariant.Healer;
                    healerSpawned++;
                }

                SpawnEnemy(variantToSpawn);
                enemiesSpawnedThisLevel++;

                if (enemiesSpawnedThisLevel >= totalEnemiesThisLevel)
                    yield return null;
            }
        }
    }

    IEnumerator SpawnBossAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!bossSpawned)
        {
            SpawnEnemy(EnemyVariant.Boss);
            bossSpawned = true;
            Debug.Log("Boss Spawned!");
        }
    }

    EnemyEntry PickEnemyFromPool(EnemyVariant variant)
    {
        List<EnemyEntry> matching = new List<EnemyEntry>();

        foreach (var e in enemyPool)
        {
            if (e.variant == variant)
                matching.Add(e);
        }

        if (matching.Count == 0)
            return enemyPool[0];

        return matching[Random.Range(0, matching.Count)];
    }

    void SpawnEnemy(EnemyVariant variant)
    {
        if (spawnPoints.Length == 0) return;

        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        EnemyEntry entry = PickEnemyFromPool(variant);
        if (entry.prefab == null) return;

        GameObject obj = Instantiate(entry.prefab, point.position, Quaternion.identity);

        SpriteRenderer mainSr = obj.GetComponent<SpriteRenderer>();
        if (mainSr != null)
            mainSr.flipX = point.position.x < 0;

        SpriteRenderer[] allSrs = obj.GetComponentsInChildren<SpriteRenderer>();
        foreach (var s in allSrs)
        {
            Color col = s.color;
            col.a = 0f;
            s.color = col;
        }
        StartCoroutine(FadeIn(obj, 0.5f));

        CombinedEnemyController enemy = obj.GetComponent<CombinedEnemyController>();
        if (enemy == null) return;

        enemy.variant = variant;

        int len = Random.Range(minPattern, currentPatternLength + 1);
        string[] chosenPattern = new string[len];
        for (int i = 0; i < len; i++)
            chosenPattern[i] = elements[Random.Range(0, elements.Length)];
        enemy.pattern = chosenPattern;

        if (variant == EnemyVariant.Boss)
        {
            enemy.extraPatternLength = bossExtraLength;
            enemy.bossHP = bossHP;
        }

        enemy.SetVariant(variant);

        enemy.onEnemyReachedPlayer += HandleEnemyAttack;
        enemy.onEnemyDefeated += (e) =>
        {
            HandleEnemyDefeated(e);
            if (variant == EnemyVariant.Boss)
                StartNextLevel();
        };
    }

    void StartNextLevel()
    {
        currentLevel++;

        // Increase pattern length until max = 7
        minPattern = Mathf.Min(minPattern + 1, 7);
        currentPatternLength = minPattern;
        maxPattern = 7;

        // Reset enemy count and increase total enemies per level
        enemiesSpawnedThisLevel = 0;
        totalEnemiesThisLevel = enemiesPerLevelStart + (currentLevel - 1) * enemiesIncrementPerLevel;

        // Increase boss pattern length until max = 10
        bossExtraLength = Mathf.Min(bossExtraLength + 1, 10);

        bossSpawned = false;

        // Update background visuals
        if (pauseManager != null)
            pauseManager.UpdateBackgroundForLevel(currentLevel);

        // Apply movement speed scaling (difficulty up)
        foreach (var enemyEntry in enemyPool)
        {
            CombinedEnemyController enemyPrefab = enemyEntry.prefab?.GetComponent<CombinedEnemyController>();
            if (enemyPrefab != null)
            {
                enemyPrefab.moveSpeed = Mathf.Max(0.5f, enemyPrefab.moveSpeed - enemySpeedDecreasePerLevel);
                enemyPrefab.bossMoveSpeed = Mathf.Max(0.3f, enemyPrefab.bossMoveSpeed - enemySpeedDecreasePerLevel);
                enemyPrefab.wanderSpeed = Mathf.Max(0.5f, enemyPrefab.wanderSpeed - enemySpeedDecreasePerLevel);
            }
        }

        // ❌ Removed spawn interval scaling (it stays the same)
        // spawnInterval = Mathf.Min(spawnInterval + spawnIncreasePerLevel, maxSpawnInterval);

        // Start next level after delay
        StartCoroutine(StartLevelWithDelay(startDelay));
    }

    IEnumerator FadeIn(GameObject obj, float duration)
    {
        SpriteRenderer[] srs = obj.GetComponentsInChildren<SpriteRenderer>();
        if (srs.Length == 0) yield break;

        float t = 0f;
        Color[] baseColors = new Color[srs.Length];
        for (int i = 0; i < srs.Length; i++)
        {
            Color c = srs[i].color;
            c.a = 0f;
            srs[i].color = c;
            baseColors[i] = c;
        }

        while (t < duration)
        {
            float alpha = Mathf.Clamp01(t / duration);
            for (int i = 0; i < srs.Length; i++)
            {
                Color c = baseColors[i];
                c.a = alpha;
                srs[i].color = c;
            }
            t += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < srs.Length; i++)
        {
            Color c = srs[i].color;
            c.a = 1f;
            srs[i].color = c;
        }
    }

    void HandleEnemyAttack(CombinedEnemyController e)
    {
        if (player == null) return;

        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null)
            pc.TakeDamage(1);
    }

    void HandleEnemyDefeated(CombinedEnemyController e)
    {
        // Add score, drops, etc.
    }
}