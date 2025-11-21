using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using UnityEngine.Rendering.Universal;


public enum EnemyVariant
{
    Normal,
    Healer,
    Boss
}

public class CombinedEnemyController : MonoBehaviour
{
    [Header("Basic Pattern")]
    public string[] pattern;
    private int currentIndex = 0;

    [Header("Movement")]
    public float moveSpeed = 1.5f;
    private Transform player;

    [Header("UI Pattern Display")]
    public Transform patternUIParent;
    public GameObject iconPrefab;
    public Sprite fireIcon;
    public Sprite waterIcon;
    public Sprite airIcon;
    public Sprite woodIcon;
    public Sprite lightningIcon;
    private Image[] iconImages;

    [Header("Variant")]
    public EnemyVariant variant = EnemyVariant.Normal;

    [Header("Normal Enemy Attack")]
    public float attackCooldown = 1f;
    private float nextAttackTime = 0f;
    public float attackRange = 0.3f;

    [Header("Knockback (normal)")]
    public float knockbackDistance = 1f;
    public float knockbackDuration = 0.3f;
    private bool isKnockback = false;

    [Header("Healer (variant)")]
    public int healAmount = 1;
    public float lifetime = 10f;
    private Coroutine selfDestructCoroutine;

    [Header("Healer Wander Settings")]
    public float wanderRadius = 2f;
    public float minDistance = 1.2f;
    public float wanderSpeed = 1f;
    public float wanderChangeInterval = 2f;

    private Vector3 wanderTarget;
    private float nextWanderChangeTime;

    [Header("Boss Settings")]
    public float bossMoveSpeed = 0.8f;
    public int extraPatternLength = 2;
    public int bossHP = 3;
    private int currentBossHP;
    public int bossHitDamage = 2;
    public float bossAttackCooldown = 1f;

    private Animator bossAnimator;
    private bool isDead = false;
    private Light2D healerLight;

    private bool playerIsDead = false;

    public Action<CombinedEnemyController> onEnemyReachedPlayer;
    public Action<CombinedEnemyController> onEnemyDefeated;

    void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        bossAnimator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
    }

    void Start()
    {
        SetVariant(variant);
        CreatePatternIcons();

        if (player != null)
        {
            bool spawnedLeft = transform.position.x < player.position.x;
            ApplyFlip(spawnedLeft); // Flip any variant depending on spawn side
        }

        if (variant == EnemyVariant.Healer)
            healerLight = GetComponentInChildren<Light2D>();
    }

    void Update()
    {
        if (isDead || player == null || playerIsDead) return;

        // -------- HEALER LIGHT2D GLOW + ROTATION + WANDER + MIRROR --------
        if (variant == EnemyVariant.Healer)
        {
            // Flip to face player dynamically
            if (player != null)
            {
                bool flip = transform.position.x > player.position.x; // flip if on right side
                ApplyFlip(flip);
            }

            if (healerLight != null)
            {
                healerLight.intensity = 6.7f; // fixed glow
                healerLight.transform.Rotate(Vector3.forward * 50f * Time.deltaTime);
            }

            float distance = Vector3.Distance(transform.position, player.position);

            if (Time.time >= nextWanderChangeTime)
            {
                nextWanderChangeTime = Time.time + wanderChangeInterval;
                Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized *
                                       UnityEngine.Random.Range(minDistance, wanderRadius);
                wanderTarget = player.position + new Vector3(randomCircle.x, randomCircle.y, 0f);
            }

            if (distance < minDistance)
            {
                Vector3 dirAway = (transform.position - player.position).normalized;
                wanderTarget = player.position + dirAway * wanderRadius;
            }

            transform.position = Vector3.MoveTowards(transform.position, wanderTarget, wanderSpeed * Time.deltaTime);
            return;
        }

        // -------- NORMAL ENEMY --------
        if (variant == EnemyVariant.Normal)
        {
            if (!isKnockback)
                transform.position = Vector3.MoveTowards(transform.position, player.position, moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, player.position) <= attackRange && Time.time >= nextAttackTime)
            {
                if (!playerIsDead)
                {
                    onEnemyReachedPlayer?.Invoke(this);
                    StartCoroutine(KnockbackFromPlayer());
                }
                nextAttackTime = Time.time + attackCooldown;
            }
            return;
        }

        // -------- BOSS --------
        if (variant == EnemyVariant.Boss)
        {
            if (!isKnockback)
                transform.position = Vector3.MoveTowards(transform.position, player.position, bossMoveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, player.position) <= attackRange && Time.time >= nextAttackTime)
            {
                if (!playerIsDead)
                {
                    PlayerController pc = player.GetComponent<PlayerController>();
                    if (pc != null)
                        pc.TakeDamage(bossHitDamage);

                    StartCoroutine(KnockbackFromPlayer());
                }

                nextAttackTime = Time.time + bossAttackCooldown;
            }
            return;
        }
    }

    public void SetPlayerDead()
    {
        playerIsDead = true;
        isKnockback = false;

        Animator[] anims = GetComponentsInChildren<Animator>();
        foreach (var a in anims)
            a.enabled = false;
    }

    IEnumerator KnockbackFromPlayer()
    {
        if (player == null || playerIsDead) yield break;

        isKnockback = true;

        Vector3 startPos = transform.position;
        Vector3 dir = (transform.position - player.position).normalized;
        Vector3 endPos = startPos + dir * knockbackDistance;

        float elapsed = 0f;
        while (elapsed < knockbackDuration && !playerIsDead)
        {
            transform.position = Vector3.Lerp(startPos, endPos, elapsed / knockbackDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        isKnockback = false;
    }

    public void CheckInput(string element)
    {
        if (isDead || playerIsDead) return;
        if (pattern == null || pattern.Length == 0) return;
        if (currentIndex >= pattern.Length) return;

        if (element == pattern[currentIndex])
        {
            iconImages[currentIndex].color = new Color(1, 1, 1, 0);
            currentIndex++;

            if (currentIndex >= pattern.Length)
            {
                if (variant == EnemyVariant.Healer)
                    HealPlayer();

                onEnemyDefeated?.Invoke(this);
                StartCoroutine(DeathSequence());
            }
        }
    }

    void HealPlayer()
    {
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null && !playerIsDead)
            pc.Heal(healAmount);
    }

    void CreatePatternIcons()
    {
        if (pattern == null || patternUIParent == null || iconPrefab == null) return;

        for (int i = patternUIParent.childCount - 1; i >= 0; i--)
            Destroy(patternUIParent.GetChild(i).gameObject);

        iconImages = new Image[pattern.Length];

        for (int i = 0; i < pattern.Length; i++)
        {
            GameObject icon = Instantiate(iconPrefab, patternUIParent);
            Image img = icon.GetComponent<Image>() ?? icon.AddComponent<Image>();

            switch (pattern[i])
            {
                case "Fire": img.sprite = fireIcon; break;
                case "Water": img.sprite = waterIcon; break;
                case "Air": img.sprite = airIcon; break;
                case "Wood": img.sprite = woodIcon; break;
                case "Lightning": img.sprite = lightningIcon; break;
            }
            iconImages[i] = img;
        }
    }

    public void SetVariant(EnemyVariant v)
    {
        variant = v;

        if (variant == EnemyVariant.Healer)
        {
            int finalLength = UnityEngine.Random.Range(1, 4);
            pattern = GenerateRandomPattern(finalLength);

            if (selfDestructCoroutine == null)
                selfDestructCoroutine = StartCoroutine(SelfDestructTimer());
            return;
        }

        if (selfDestructCoroutine != null)
        {
            StopCoroutine(selfDestructCoroutine);
            selfDestructCoroutine = null;
        }

        if (variant == EnemyVariant.Boss)
        {
            currentBossHP = bossHP;
            int finalLength = UnityEngine.Random.value < 0.5f ? 5 : 7;
            pattern = GenerateRandomPattern(finalLength);
            return;
        }
    }

    string[] GenerateRandomPattern(int len)
    {
        string[] all = { "Fire", "Water", "Air", "Wood", "Lightning" };
        string[] arr = new string[len];
        for (int i = 0; i < len; i++)
            arr[i] = all[UnityEngine.Random.Range(0, all.Length)];
        return arr;
    }

    IEnumerator SelfDestructTimer()
    {
        yield return new WaitForSeconds(lifetime);
        StartCoroutine(DeathSequence());
    }

    IEnumerator FadeOut(float duration = 0.4f)
    {
        SpriteRenderer[] srs = GetComponentsInChildren<SpriteRenderer>();
        if (srs.Length == 0) yield break;

        float t = 0f;
        Color[] baseColors = new Color[srs.Length];
        for (int i = 0; i < srs.Length; i++)
            baseColors[i] = srs[i].color;

        while (t < duration)
        {
            float a = 1f - (t / duration);
            for (int i = 0; i < srs.Length; i++)
            {
                Color c = baseColors[i];
                c.a = a;
                srs[i].color = c;
            }
            t += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < srs.Length; i++)
        {
            Color c = baseColors[i];
            c.a = 0;
            srs[i].color = c;
        }
    }

    IEnumerator DeathSequence()
    {
        isDead = true;

        // Stop only movement coroutines
        if (selfDestructCoroutine != null)
        {
            StopCoroutine(selfDestructCoroutine);
            selfDestructCoroutine = null;
        }

        // Disable animators
        Animator[] anims = GetComponentsInChildren<Animator>();
        foreach (var a in anims)
            a.enabled = false;

        isKnockback = true;
        nextAttackTime = Mathf.Infinity;

        // Disable colliders
        Collider2D[] cols = GetComponentsInChildren<Collider2D>();
        foreach (var c in cols)
            c.enabled = false;

        // Fade out sprites
        yield return StartCoroutine(FadeOut(0.4f));

        // Turn off Light2D and destroy
        if (healerLight != null)
        {
            healerLight.intensity = 0f;
            Destroy(healerLight.gameObject);
        }

        // Destroy healer object
        Destroy(gameObject);
    }

    void ApplyFlip(bool flip)
    {
        SpriteRenderer[] srs = GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in srs)
            sr.flipX = flip;
    }
}