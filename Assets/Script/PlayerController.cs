using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Player Stats")]
    public int maxHP = 5;
    public int currentHP;

    [Header("UI Hearts")]
    public Image[] heartImages;
    public Sprite fullHeart;
    public Sprite emptyHeart;

    [Header("Sprite + Animator")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;

    private Color originalColor;
    private Coroutine colorRoutine;

    [Header("Game Over Settings")]
    public GameObject gameOverPanel;
    public float deathDelay = 1f;

    [Header("Hit Animation")]
    public Sprite hitSprite;

    [Header("Elemental Animation Frames")]
    public Sprite fireSprite;
    public Sprite waterSprite;
    public Sprite airSprite;
    public Sprite woodSprite;
    public Sprite lightningSprite;

    [Header("Death Animation Frame")]
    public Sprite deathSprite;

    [Header("Elemental Animation Settings")]
    public float elementFrameDuration = 0.5f;

    public bool IsDead { get; private set; } = false;


    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
            animator = GetComponent<Animator>();

        originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
    }

    void Start()
    {
        currentHP = Mathf.Clamp(currentHP > 0 ? currentHP : maxHP, 0, maxHP);
        UpdateHearts();

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    public void TakeDamage(int damage)
    {
        if (IsDead) return;

        currentHP -= damage;
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);
        UpdateHearts();

        StartCoroutine(PlayHitFrame());

        if (currentHP <= 0)
            StartCoroutine(DeathSequence());
    }

    public void Heal(int amount)
    {
        if (IsDead) return;

        currentHP += amount;
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);
        UpdateHearts();
    }

    IEnumerator DeathSequence()
    {
        IsDead = true;

        CombinedEnemyController[] enemies = FindObjectsOfType<CombinedEnemyController>();
        foreach (var e in enemies)
            e.SetPlayerDead();

        if (animator != null)
            animator.enabled = false;

        if (deathSprite != null)
        {
            spriteRenderer.sprite = deathSprite;

            transform.localPosition = new Vector3(
                transform.localPosition.x,
                transform.localPosition.y - 2.2f,
                transform.localPosition.z
            );
        }

        yield return new WaitForSecondsRealtime(deathDelay);

        Time.timeScale = 0f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    void UpdateHearts()
    {
        if (heartImages == null || heartImages.Length == 0) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;

            heartImages[i].sprite = (i < currentHP) ? fullHeart : emptyHeart;
        }
    }

    public void ChangeColorTemporarily(Color newColor, float duration)
    {
        if (IsDead) return;
        if (spriteRenderer == null) return;

        if (colorRoutine != null)
            StopCoroutine(colorRoutine);

        colorRoutine = StartCoroutine(ColorRoutine(newColor, duration));
    }

    IEnumerator ColorRoutine(Color newColor, float duration)
    {
        spriteRenderer.color = newColor;
        yield return new WaitForSeconds(duration);
        if (!IsDead)
            spriteRenderer.color = originalColor;
    }

    IEnumerator PlayHitFrame()
    {
        if (IsDead) yield break;

        if (spriteRenderer != null && hitSprite != null)
        {
            Sprite originalSprite = spriteRenderer.sprite;

            if (animator != null)
                animator.enabled = false;

            spriteRenderer.sprite = hitSprite;
            yield return new WaitForSecondsRealtime(0.1f);

            if (!IsDead)
            {
                spriteRenderer.sprite = originalSprite;
                if (animator != null)
                    animator.enabled = true;
            }
        }
    }

    // ------------------------------------------------------------------
    //  ELEMENT FRAME (INI YANG ERROR-NYA!)
    // ------------------------------------------------------------------
    public void PlayElementFrame(string element)
    {
        if (IsDead) return;

        Sprite selected = null;

        switch (element)
        {
            case "Fire": selected = fireSprite; break;
            case "Water": selected = waterSprite; break;
            case "Air": selected = airSprite; break;
            case "Wood": selected = woodSprite; break;
            case "Lightning": selected = lightningSprite; break;
        }

        if (selected != null)
            StartCoroutine(PlayElementFrameRoutine(selected));
    }

    IEnumerator PlayElementFrameRoutine(Sprite frame)
    {
        if (IsDead) yield break;

        Sprite original = spriteRenderer.sprite;

        if (animator != null)
            animator.enabled = false;

        spriteRenderer.sprite = frame;

        yield return new WaitForSecondsRealtime(elementFrameDuration);

        if (!IsDead)
        {
            spriteRenderer.sprite = original;
            if (animator != null)
                animator.enabled = true;
        }
    }
}
