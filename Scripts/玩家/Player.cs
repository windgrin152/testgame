using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 玩家控制器 - 战斗逻辑
/// 负责移动、攻击、技能
/// 数据由 PlayerManager 统一管理
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    // ==================== 组件引用 ====================
    [Header("组件 - 刚体")]
    public Rigidbody2D rb;
    [Header("组件 - 动画控制器")]
    public CharacterAnimator characterAnimator;

    // ==================== 移动设置（速度从PlayerManager获取） ====================
    public bool isMoving { get; private set; }

    // ==================== 投射物 ====================
    [Header("投射物 - 预制体")]
    public GameObject skillProjectilePrefab;
    [Header("投射物 - 生成点")]
    public Transform skillSpawnPoint;
    [Header("投射物 - 销毁层级")]
    public LayerMask projectileDestroyMask;

    // ==================== 蓄力重击 ====================
    [Header("蓄力重击 - 蓝量消耗")]
    public int chargeManaCost = 15;
    [Header("蓄力重击 - 蓄力时长(秒)")]
    public float chargeHoldDuration = 2f;
    [Header("蓄力重击 - 范围半径")]
    public float chargeRadius = 3f;
    [Header("蓄力重击 - 伤害倍数")]
    public float chargeDamageMultiplier = 2.5f;
    [Header("蓄力重击 - 伤害延迟(秒)")]
    public float chargeDelay = 0.25f;
    [Header("蓄力重击 - 特效预制体")]
    public GameObject chargeEffectPrefab;
    [Header("蓄力重击 - 特效生成点")]
    public Transform chargeEffectSpawnPoint;
    [Header("蓄力重击 - 敌人层级")]
    public LayerMask enemyLayer;

    // ==================== 普通攻击范围 ====================
    [Header("普通攻击 - 范围半径")]
    public float attackRadius = 1.5f;
    [Header("普通攻击 - 伤害延迟(秒)")]
    public float attackDelay = 0.25f;
    [Header("普通攻击 - 特效预制体")]
    public GameObject attackEffectPrefab;
    [Header("普通攻击 - 特效生成点")]
    public Transform attackEffectSpawnPoint;

    // ==================== 运行时状态 ====================
    private float _rmbHoldTime;
    private float _lmbHoldTime;
    private bool _isAttacking, _isHeavyAttack, _isSkillCasting;
    private bool _isCharging;
    private bool _isHurt, _isDead;
    private Vector2 _moveInput;

    [Header("无敌时间")]
    [Tooltip("受伤后无敌时间（秒）")]
    public float invincibleTime = 0.5f;  // 无敌时间
    private float _invincibleTimer;  // 无敌计时器

    // 动画优先级：死亡 > 攻击 > 受伤 > 跑步 > 走路 > 待机
    private enum AnimPriority { None, Idle, Walk, Run, Hurt, Attack, HeavyAttack, Death }
    private AnimPriority _currentPriority = AnimPriority.None;

    // 缓存当前动画名，避免重复调用
    private string _lastAnimationName = "";

    // ==================== 生命周期 ====================
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        characterAnimator = GetComponent<CharacterAnimator>();
    }

    void Start()
    {
        RefreshAllUI();
    }

    void Update()
    {
        if (_isDead) return;

        ReadInput();
        UpdateFacing();

        // 更新无敌计时器
        if (_invincibleTimer > 0f)
        {
            _invincibleTimer -= Time.deltaTime;
        }

        // 只有不在攻击/蓄力/技能状态时才更新动画
        if (!_isAttacking && !_isHeavyAttack && !_isSkillCasting && !_isCharging)
        {
            UpdateAnimPriority();
        }

        UpdateUI();
    }

    void FixedUpdate()
    {
        // 攻击/技能状态下不能移动
        if (_isAttacking || _isHeavyAttack || _isSkillCasting || _isCharging) return;

        bool isRunning = Input.GetKey(KeyCode.LeftShift) && _moveInput.x != 0;
        float speed = isRunning ? PlayerManager.instance.RunSpeed : PlayerManager.instance.WalkSpeed;

        Vector2 movement = _moveInput.normalized * speed;
        rb.MovePosition(rb.position + movement * Time.fixedDeltaTime);
    }

    // ==================== 核心方法 ====================

    void ReadInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        _moveInput = new Vector2(h, v);

        ReadMeleeAttack();
        ReadHeavyAttack();
        ReadSkill();
    }

    void ReadMeleeAttack()
    {
        if (_isHeavyAttack || _isSkillCasting || _isDead) return;

        if (Input.GetMouseButtonDown(0))
        {
            _lmbHoldTime = 0f;
        }

        if (Input.GetMouseButton(0))
        {
            _lmbHoldTime += Time.deltaTime;
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (_lmbHoldTime >= chargeHoldDuration && PlayerManager.instance.CanUseSkill() && !_isAttacking)
            {
                StartCoroutine(CoChargeAttack());
            }
            else if (_lmbHoldTime < chargeHoldDuration && !_isAttacking)
            {
                StartCoroutine(CoAttack(false));
            }

            _lmbHoldTime = 0f;
        }
    }

    void ReadHeavyAttack()
    {
        if (_isAttacking || _isHeavyAttack || _isSkillCasting || _isDead) return;

        if (Input.GetMouseButtonDown(1))
            StartCoroutine(CoAttack(true));
    }

    void ReadSkill()
    {
        if (Input.GetMouseButtonDown(1))
            _rmbHoldTime = 0f;

        if (Input.GetMouseButton(1))
            _rmbHoldTime += Time.deltaTime;

        if (Input.GetMouseButtonUp(1))
        {
            if (_rmbHoldTime >= 0.2f && PlayerManager.instance.CanUseSkill() && !_isAttacking && !_isHeavyAttack)
                StartCoroutine(CoSkill());

            _rmbHoldTime = 0f;
        }
    }

    IEnumerator CoAttack(bool heavy)
    {
        string animName = heavy ? "Special" : "Attack1";

        if (heavy)
        {
            _isHeavyAttack = true;
            _currentPriority = AnimPriority.HeavyAttack;
        }
        else
        {
            _isAttacking = true;
            _currentPriority = AnimPriority.Attack;
        }

        characterAnimator.ChangeAnimation(animName);

        float animDuration = characterAnimator.CurrentAnimDuration;

        _lastAnimationName = "";
        _moveInput = Vector2.zero;

        // 延迟触发范围攻击
        float delay = heavy ? 0.25f : attackDelay;
        yield return new WaitForSeconds(delay);

        ExecuteAreaAttack(false);

        yield return new WaitForSeconds(animDuration - delay);

        _isAttacking = false;
        _isHeavyAttack = false;

        _currentPriority = AnimPriority.Idle;
        characterAnimator.ChangeAnimation("Idle");
        _lastAnimationName = "Idle";
    }

    IEnumerator CoChargeAttack()
    {
        _isCharging = true;
        PlayerManager.instance.UseMana(chargeManaCost);

        characterAnimator.ChangeAnimation("Attack1");
        _moveInput = Vector2.zero;

        yield return new WaitForSeconds(chargeDelay);

        ExecuteAreaAttack(true);

        yield return new WaitForSeconds(characterAnimator.CurrentAnimDuration - chargeDelay);

        _isCharging = false;
        _currentPriority = AnimPriority.Idle;
        characterAnimator.ChangeAnimation("Idle");
        _lastAnimationName = "Idle";
    }

    void ExecuteAreaAttack(bool isCharge)
    {
        float radius = isCharge ? chargeRadius : attackRadius;
        float damageMultiplier = isCharge ? chargeDamageMultiplier : 1f;
        GameObject effectPrefab = isCharge ? chargeEffectPrefab : attackEffectPrefab;
        Transform effectSpawn = isCharge ? chargeEffectSpawnPoint : attackEffectSpawnPoint;

        Vector2 center = effectSpawn.position;
        Vector2 forward = transform.localScale.x > 0 ? Vector2.right : Vector2.left;

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayer);
        int damage = Mathf.RoundToInt(PlayerManager.instance.GetAttack() * damageMultiplier);

        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<EnemyFSM>(out var enemy))
            {
                enemy.GetHit(damage);
            }
        }

        if (effectPrefab != null && effectSpawn != null)
        {
            float dirSign = transform.localScale.x > 0 ? 1f : -1f;
            GameObject effect = Instantiate(effectPrefab, center, Quaternion.identity);
            effect.transform.localScale = new Vector3(Mathf.Abs(effect.transform.localScale.x) * dirSign,
                                                     effect.transform.localScale.y,
                                                     effect.transform.localScale.z);
            Destroy(effect, 1f);
        }
    }

    IEnumerator CoSkill()
    {
        _isSkillCasting = true;
        PlayerManager.instance.UseMana(PlayerManager.instance.runtime.skillManaCost);

        Vector3 origin = skillSpawnPoint.position;
        Vector2 dir = new Vector2(Mathf.Sign(transform.localScale.x), 0f);

        GameObject go = Instantiate(skillProjectilePrefab, origin, Quaternion.identity);
        Projectile proj = go.GetComponent<Projectile>();
        proj.hitMask = projectileDestroyMask;
        proj.Init(dir);

        // 播放技能动画并等待真实动画时长
        characterAnimator.ChangeAnimation("Special");
        yield return new WaitForSeconds(characterAnimator.CurrentAnimDuration);

        _isSkillCasting = false;

        // 技能结束后恢复待机
        _currentPriority = AnimPriority.Idle;
        characterAnimator.ChangeAnimation("Idle");
        _lastAnimationName = "Idle";
    }

    void UpdateFacing()
    {
        if (_isAttacking || _isHeavyAttack) return;
        if (_moveInput.x == 0) return;

        float dir = Mathf.Sign(_moveInput.x);
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * dir, transform.localScale.y, transform.localScale.z);
    }

    void UpdateAnimPriority()
    {
        bool isRunning = Input.GetKey(KeyCode.LeftShift) && _moveInput.x != 0;
        isMoving = _moveInput.x != 0 || _moveInput.y != 0;

        if (_isDead)
            _currentPriority = AnimPriority.Death;
        else if (_isHurt)
            _currentPriority = AnimPriority.Hurt;
        else if (_isAttacking)
            _currentPriority = AnimPriority.Attack;
        else if (_isHeavyAttack)
            _currentPriority = AnimPriority.HeavyAttack;
        else if (isRunning && isMoving)
            _currentPriority = AnimPriority.Run;
        else if (isMoving)
            _currentPriority = AnimPriority.Walk;
        else
            _currentPriority = AnimPriority.Idle;

        PlayAnimation();
    }

    void PlayAnimation()
    {
        string targetAnim = "";
        switch (_currentPriority)
        {
            case AnimPriority.Idle:
                targetAnim = "Idle";
                break;
            case AnimPriority.Walk:
                targetAnim = "Walk";
                break;
            case AnimPriority.Run:
                targetAnim = "Run";
                break;
            case AnimPriority.Hurt:
                targetAnim = "Hurt";
                StartCoroutine(CoHurtEnd());
                break;
            case AnimPriority.Death:
                targetAnim = "Death";
                break;
        }

        // 只在动画名称改变时才调用
        if (!string.IsNullOrEmpty(targetAnim) && targetAnim != _lastAnimationName)
        {
            characterAnimator.ChangeAnimation(targetAnim);
            _lastAnimationName = targetAnim;
        }
    }

    IEnumerator CoHurtEnd()
    {
        // 使用真实的受伤动画时长
        yield return new WaitForSeconds(characterAnimator.CurrentAnimDuration);
        _isHurt = false;
        _currentPriority = AnimPriority.None;
    }

    // ==================== 受伤与死亡 ====================

    public void GetHit(int damage = 1)
    {
        // 无敌时间或死亡或攻击中/蓄力中/技能中不受伤
        if (_isDead || _isAttacking || _isHeavyAttack || _isCharging || _isSkillCasting) return;
        if (_invincibleTimer > 0f) return;

        // 设置无敌时间
        _invincibleTimer = invincibleTime;

        PlayerManager.instance.TakeDamage(damage);

        if (PlayerManager.instance.IsDead)
        {
            _isDead = true;
            _currentPriority = AnimPriority.Death;
            characterAnimator.ChangeAnimation("Death");
            Invoke(nameof(ReloadScene), 0.8f);
            Destroy(gameObject, 1f);
            return;
        }

        _isHurt = true;
        _currentPriority = AnimPriority.Hurt;
        _lastAnimationName = ""; // 清除缓存
        characterAnimator.ChangeAnimation("Hurt");
    }

    void ReloadScene()
    {
        SceneManager.LoadScene(0);
    }

    // ==================== 经验与升级 ====================

    public void AddExp(int amount)
    {
        PlayerManager.instance.AddExp(amount);
    }

    // ==================== 药水使用 ====================

    public void UseHealthPotion()
    {
        ItemData potion = BackpackManager.instance.FindFirstHealingPotion();
        if (potion == null) return;
        if (PlayerManager.instance.IsFullHealth) return;
        if (potion.count <= 0) return;

        potion.count--;
        PlayerManager.instance.Heal(potion.healAmount);

        // 刷新背包UI和装备UI
        BackpackManager.instance.RefreshItemList();
        UIManager.instance.RefreshEquipUI();
    }

    public void UseManaPotion()
    {
        ItemData potion = BackpackManager.instance.FindFirstManaPotion();
        if (potion == null) return;
        if (PlayerManager.instance.IsFullMana) return;
        if (potion.count <= 0) return;

        potion.count--;
        PlayerManager.instance.RestoreMana(potion.manaRestoreAmount);

        // 刷新背包UI和装备UI
        BackpackManager.instance.RefreshItemList();
        UIManager.instance.RefreshEquipUI();
    }

    public void ConsumeItem(ItemData item)
    {
        if (item == null) return;
        if (!item.IsConsumable()) return;

        if (item.HasHeal())
        {
            PlayerManager.instance.Heal(item.healAmount);
        }
        if (item.HasManaRestore())
        {
            PlayerManager.instance.RestoreMana(item.manaRestoreAmount);
        }
    }

    // ==================== UI更新 ====================

    void UpdateUI()
    {
        PlayerManager.instance.RefreshUI();
    }

    void RefreshAllUI()
    {
        PlayerManager.instance.RefreshUI();
    }

    // ==================== 编辑器辅助 ====================
    private void OnDrawGizmosSelected()
    {
        // 普通攻击范围 - 绿色
        Vector2 attackCenter = attackEffectSpawnPoint != null
            ? attackEffectSpawnPoint.position
            : (Vector2)transform.position;
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawSphere(attackCenter, attackRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(attackCenter, attackRadius);

        // 蓄力攻击范围 - 红色
        Vector2 chargeCenter = chargeEffectSpawnPoint != null
            ? chargeEffectSpawnPoint.position
            : (Vector2)transform.position;
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawSphere(chargeCenter, chargeRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(chargeCenter, chargeRadius);
    }
}
