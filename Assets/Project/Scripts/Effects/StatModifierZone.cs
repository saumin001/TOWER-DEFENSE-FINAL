using UnityEngine;

public class StatModifierZone : EffectZone
{
    [Header("Speed")]
    [Tooltip("-0.3 = giảm 30% | 0.5 = tăng 50%")]
    [SerializeField]
    private float speedModifier = 0f;

    [Header("HP")]
    [Tooltip("-0.3 = giảm 30% | 0.5 = tăng 50%")]
    [SerializeField]
    private float hpModifier = 0f;

    [Header("Visual")]
    [SerializeField]
    private SpriteRenderer zoneRenderer;

    [SerializeField]
    private Color neutralColor =
        new Color(1f, 1f, 1f, 0.5f);

    [SerializeField]
    private Color buffColor =
        new Color(0.2f, 1f, 0.3f, 0.5f);

    [SerializeField]
    private Color debuffColor =
        new Color(1f, 0.15f, 0.15f, 0.5f);

    [SerializeField]
    private Color mixedColor =
        new Color(0.7f, 0.2f, 1f, 0.5f);

    // Enemy ra khỏi zone vẫn giữ effect.
    protected override bool EffectPersistsAfterExit => true;

    public float SpeedModifier => speedModifier;
    public float HpModifier => hpModifier;

    public bool HasSpeedEffect =>
        !Mathf.Approximately(
            speedModifier,
            0f
        );

    public bool HasHpEffect =>
        !Mathf.Approximately(
            hpModifier,
            0f
        );

    // =========================================================
    // UNITY
    // =========================================================

    protected override void Awake()
    {
        base.Awake();

        if (zoneRenderer == null)
        {
            zoneRenderer =
                GetComponent<SpriteRenderer>();
        }

        UpdateVisual();
    }

    // =========================================================
    // INIT
    // =========================================================

    public void Init(
        float speed,
        float hp,
        int maxAffected,
        Sprite itemSprite = null)
    {
        speedModifier = speed;
        hpModifier = hp;

        SetMaxAffectedEnemies(
            maxAffected
        );

        SetItemSprite(itemSprite);
    }

    // =========================================================
    // VISUAL
    // =========================================================

    private void UpdateVisual()
    {
        if (zoneRenderer == null)
            return;

        bool hasSpeed =
            HasSpeedEffect;

        bool hasHp =
            HasHpEffect;

        // Không có effect
        if (!hasSpeed && !hasHp)
        {
            zoneRenderer.color =
                neutralColor;

            return;
        }

        // Chỉ Speed
        if (hasSpeed && !hasHp)
        {
            zoneRenderer.color =
                speedModifier > 0f
                    ? buffColor
                    : debuffColor;

            return;
        }

        // Chỉ HP
        if (!hasSpeed && hasHp)
        {
            zoneRenderer.color =
                hpModifier > 0f
                    ? buffColor
                    : debuffColor;

            return;
        }

        // Có cả Speed + HP
        bool speedBuff =
            speedModifier > 0f;

        bool hpBuff =
            hpModifier > 0f;

        // Cùng buff hoặc cùng debuff
        if (speedBuff == hpBuff)
        {
            zoneRenderer.color =
                speedBuff
                    ? buffColor
                    : debuffColor;
        }
        else
        {
            // Một buff + một debuff
            zoneRenderer.color =
                mixedColor;
        }
    }

    /// <summary>
    /// Item prefab dùng sprite riêng để người chơi biết chính xác hiệu ứng trước
    /// khi quái chạm vào. Không có sprite thì giữ màu vùng hiệu ứng cũ.
    /// </summary>
    private void SetItemSprite(Sprite itemSprite)
    {
        if (zoneRenderer == null)
            return;

        if (itemSprite == null)
        {
            UpdateVisual();
            return;
        }

        zoneRenderer.sprite = itemSprite;
        zoneRenderer.color = Color.white;
    }

    // =========================================================
    // APPLY
    // =========================================================

    protected override void ApplyEffect(
        Enemy enemy)
    {
        if (enemy == null)
            return;

        // SPEED
        if (HasSpeedEffect)
        {
            enemy.AddSpeedModifier(
                this,
                speedModifier
            );
        }

        // HP
        if (HasHpEffect)
        {
            enemy.AddHpModifier(
                this,
                hpModifier
            );
        }
    }

    // =========================================================
    // REMOVE
    // =========================================================

    protected override void RemoveEffect(
        Enemy enemy)
    {
        if (enemy == null)
            return;

        // Speed cần remove.
        if (HasSpeedEffect)
        {
            enemy.RemoveSpeedModifier(
                this
            );
        }

        // HP chỉ remove tracking.
        // Không hoàn lại lượng HP đã thay đổi.
        if (HasHpEffect)
        {
            enemy.RemoveHpModifier(
                this
            );
        }
    }
}
