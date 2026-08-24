using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enemy đi theo waypoint về Base.
///
/// Enemy sử dụng Object Pooling:
/// - Không Destroy.
/// - Khi chết hoặc tới Base -> SetActive(false).
/// - Khi spawn lại -> SetPath() reset toàn bộ trạng thái.
/// - Animator tự chạy Default State khi Enemy được bật.
///
/// Speed Modifier:
/// - Enemy KHÔNG bao giờ bị đổi vĩnh viễn stats.moveSpeed.
/// - Các hệ thống bên ngoài gọi AddSpeedModifier / RemoveSpeedModifier.
///
/// HP Modifier:
/// - Các EffectZone có thể tăng/giảm HP bằng %.
/// - HP modifier không làm thay đổi stats.maxHealth.
/// - HP thay đổi là hiệu ứng tức thời khi zone tác động.
/// - Khi Enemy được spawn lại, HP được reset về maxHealth.
/// </summary>
public class Enemy : MonoBehaviour
{
    [Header("Thông số")]
    [SerializeField] private EnemyStats stats;

    [Header("Thanh máu")]
    [Tooltip("Kéo Transform phần ruột thanh máu vào đây.")]
    [SerializeField] private Transform healthBarFill;

    [Header("Hiệu ứng chết")]
    [Tooltip("Thời gian mờ dần trước khi trả về Pool.")]
    [SerializeField] private float deathFadeDuration = 0.6f;

    [Tooltip("Khoảng cách lún xuống trong lúc chết.")]
    [SerializeField] private float deathSinkDistance = 0.01f;

    // =========================================================
    // ACTIVE ENEMIES
    // =========================================================

    private static readonly List<Enemy> activeEnemies =
        new List<Enemy>();

    public static IReadOnlyList<Enemy> ActiveEnemies =>
        activeEnemies;

    // =========================================================
    // STATE
    // =========================================================

    private Transform[] waypoints;
    private int currentWaypointIndex;

    private bool isDying;

    private int currentHealth;

    private Animator animator;
    private EnemySpawner spawner;
    private SpriteRenderer spriteRenderer;

    // =========================================================
    // SPEED MODIFIER
    // =========================================================

    private readonly Dictionary<object, float> speedPercentModifiers =
        new Dictionary<object, float>();

    private float BaseSpeed =>
        stats != null ? stats.moveSpeed : 2f;

    /// <summary>
    /// Tốc độ thực tế sau khi cộng dồn toàn bộ modifier.
    /// </summary>
    public float CurrentSpeed { get; private set; }

    public void AddSpeedModifier(
        object source,
        float percent)
    {
        if (source == null)
            return;

        speedPercentModifiers[source] = percent;

        RecalculateSpeed();
    }

    public void RemoveSpeedModifier(object source)
    {
        if (source == null)
            return;

        if (speedPercentModifiers.Remove(source))
            RecalculateSpeed();
    }

    private void RecalculateSpeed()
    {
        float totalPercent = 0f;

        foreach (
            KeyValuePair<object, float> kv
            in speedPercentModifiers)
        {
            totalPercent += kv.Value;
        }

        float multiplier =
            Mathf.Max(0.1f, 1f + totalPercent);

        CurrentSpeed =
            BaseSpeed * multiplier;
    }

    private void ClearAllSpeedModifiers()
    {
        speedPercentModifiers.Clear();

        RecalculateSpeed();
    }

    // =========================================================
    // HP MODIFIER
    // =========================================================

    private readonly Dictionary<object, float> hpPercentModifiers =
        new Dictionary<object, float>();

    /// <summary>
    /// HP hiện tại của Enemy.
    /// </summary>
    public int CurrentHealth => currentHealth;

    /// <summary>
    /// Max HP gốc của Enemy.
    /// </summary>
    public int MaxHealth =>
        stats != null ? stats.maxHealth : 30;

    /// <summary>
    /// Thêm một HP modifier từ một source.
    ///
    /// Ví dụ:
    /// +0.3 = tăng 30% Max HP
    /// -0.3 = giảm 30% Max HP
    ///
    /// Hiệu ứng chỉ tác động một lần.
    /// </summary>
    public void AddHpModifier(
        object source,
        float percent)
    {
        if (source == null)
            return;

        if (isDying)
            return;

        if (!IsAlive)
            return;

        // Source này đã tác động rồi.
        if (hpPercentModifiers.ContainsKey(source))
            return;

        hpPercentModifiers[source] = percent;

        int amount = Mathf.RoundToInt(
            MaxHealth * percent
        );

        currentHealth += amount;

        currentHealth = Mathf.Clamp(
            currentHealth,
            0,
            MaxHealth
        );

        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Xóa tracking của HP modifier.
    ///
    /// Không hoàn lại HP.
    /// </summary>
    public void RemoveHpModifier(object source)
    {
        if (source == null)
            return;

        hpPercentModifiers.Remove(source);
    }

    private void ClearAllHpModifiers()
    {
        hpPercentModifiers.Clear();
    }

    // =========================================================
    // PUBLIC PROPERTIES
    // =========================================================

    public EnemyStats Stats => stats;

    public bool IsAlive =>
        !isDying && currentHealth > 0;

    /// <summary>
    /// Enemy đã đi được bao xa trên đường.
    /// </summary>
    public float PathProgress { get; private set; }

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (!activeEnemies.Contains(this))
            activeEnemies.Add(this);

        if (animator != null)
            animator.ResetTrigger("Die");
    }

    private void OnDisable()
    {
        activeEnemies.Remove(this);

        ClearAllSpeedModifiers();
        ClearAllHpModifiers();
    }

    public static void ClearRegistry()
    {
        activeEnemies.Clear();
    }

    // =========================================================
    // SPAWNER
    // =========================================================

    public void SetSpawner(
        EnemySpawner enemySpawner)
    {
        spawner = enemySpawner;
    }

    // =========================================================
    // SET PATH
    // =========================================================

    public void SetPath(Transform[] path)
    {
        waypoints = path;

        currentWaypointIndex = 0;

        PathProgress = 0f;

        isDying = false;

        // Reset HP
        currentHealth = MaxHealth;

        UpdateHealthBar();

        // Reset visual
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;

            color.a = 1f;

            spriteRenderer.color = color;
        }

        // Reset animation
        if (animator != null)
            animator.ResetTrigger("Die");

        // Reset tất cả modifier cũ
        ClearAllSpeedModifiers();
        ClearAllHpModifiers();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDying)
            return;

        if (waypoints == null ||
            waypoints.Length == 0)
            return;

        MoveToWaypoint();
    }

    // =========================================================
    // MOVEMENT
    // =========================================================

    private void MoveToWaypoint()
    {
        if (currentWaypointIndex >= waypoints.Length)
        {
            ReachBase();
            return;
        }

        Transform target =
            waypoints[currentWaypointIndex];

        if (target == null)
            return;

        float speed = CurrentSpeed;

        transform.position =
            Vector3.MoveTowards(
                transform.position,
                target.position,
                speed * Time.deltaTime
            );

        float distanceToTarget =
            Vector3.Distance(
                transform.position,
                target.position
            );

        // Flip sprite theo hướng di chuyển
        if (spriteRenderer != null)
        {
            float dx =
                target.position.x -
                transform.position.x;

            if (Mathf.Abs(dx) > 0.01f)
            {
                spriteRenderer.flipX =
                    dx < 0f;
            }
        }

        PathProgress =
            currentWaypointIndex +
            (1f - Mathf.Clamp01(
                distanceToTarget
            ));

        if (distanceToTarget < 0.05f)
        {
            currentWaypointIndex++;

            if (currentWaypointIndex >= waypoints.Length)
                ReachBase();
        }
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    public void TakeDamage(int amount)
    {
        if (isDying)
            return;

        if (amount <= 0)
            return;

        currentHealth -= amount;

        currentHealth =
            Mathf.Max(0, currentHealth);

        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // =========================================================
    // DIE
    // =========================================================

    private void Die()
    {
        if (isDying)
            return;

        isDying = true;

        if (stats != null)
        {
            GameManager.Instance?.AddCoins(
                stats.coinReward
            );
        }

        AudioManager.Instance?.PlayEnemyDeath();

        if (animator != null)
        {
            animator.ResetTrigger("Die");

            animator.SetTrigger("Die");
        }

        StartCoroutine(
            ReturnToPoolAfterDeath()
        );
    }

    // =========================================================
    // DEATH EFFECT
    // =========================================================

    private IEnumerator ReturnToPoolAfterDeath()
    {
        Vector3 startPosition =
            transform.position;

        float elapsed = 0f;

        while (elapsed < deathFadeDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / deathFadeDuration
                );

            if (spriteRenderer != null)
            {
                Color color =
                    spriteRenderer.color;

                color.a = 1f - t;

                spriteRenderer.color = color;
            }

            transform.position =
                startPosition +
                new Vector3(
                    0f,
                    -deathSinkDistance * t,
                    0f
                );

            yield return null;
        }

        ReturnToPool();
    }

    // =========================================================
    // REACH BASE
    // =========================================================

    private void ReachBase()
    {
        if (isDying)
            return;

        isDying = true;

        int damage =
            stats != null
                ? stats.damageToBase
                : 1;

        GameManager.Instance?.TakeDamage(
            damage
        );

        ReturnToPool();
    }

    // =========================================================
    // RETURN TO POOL
    // =========================================================

    public void ReturnToPool()
    {
        StopAllCoroutines();

        isDying = true;

        if (spawner != null)
        {
            spawner.ReturnEnemyToPool(
                gameObject
            );
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // =========================================================
    // HEALTH BAR
    // =========================================================

    private void UpdateHealthBar()
    {
        if (healthBarFill == null)
            return;

        if (stats == null)
            return;

        if (stats.maxHealth <= 0)
            return;

        float ratio =
            Mathf.Clamp01(
                (float)currentHealth /
                stats.maxHealth
            );

        Vector3 scale =
            healthBarFill.localScale;

        scale.x = ratio;

        healthBarFill.localScale = scale;
    }
}