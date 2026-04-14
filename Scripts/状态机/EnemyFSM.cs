using UnityEngine;

/// <summary>
/// 敌人AI状态机：待机→巡逻→追击→攻击→受伤→死亡
/// 修复：发现玩家后一直追击，受击时播放受击动画
/// </summary>
public class EnemyFSM : MonoBehaviour
{
    // ==================== 状态枚举 ====================
    public enum State
    {
        Idle,    // 待机：原地停留
        Patrol,  // 巡逻：在固定范围内随机走动
        Chase,   // 追击：发现玩家后一直追过去
        Attack,  // 攻击：靠近玩家后造成伤害
        Damaged, // 受伤：被攻击后播放受伤动画
        Death,   // 死亡：播死亡动画，掉落奖励后销毁
    }

    /// <summary>攻击类型枚举</summary>
    public enum AttackType
    {
        Melee,   // 近战：靠近后造成伤害
        Ranged,  // 远程：发射投射物
    }

    [Header("攻击类型")]
    [Tooltip("Melee=近战, Ranged=远程发射子弹")]
    public AttackType attackType = AttackType.Melee;

    // ==================== 外部配置参数 ====================
    [Header("动画组件")]
    public Animator animator;
    public SpriteRenderer sprite;

    [Header("移动速度")]
    public float moveSpeed = 1f;
    public float chaseSpeed = 2f;

    [Header("感知与巡逻")]
    public float chaseRange = 5f;     // 感知玩家的范围
    public float patrolRadius = 3f;    // 巡逻范围
    public Vector2 patrolCenter;       // 巡逻范围的中心点
    public Vector2 patrolPoint;       // 当前巡逻的目标点

    [Header("攻击参数")]
    public Transform attackPoint;
    public float attackArea = 1f;
    public float stopDistance = 0.5f;  // 停止距离，怪物离玩家这么近时停止移动
    public int harm = 1;
    public LayerMask targetLayer;

    [Header("攻击冷却")]
    [Tooltip("近战攻击冷却时间（秒）")]
    public float attackCooldown = 1.5f;  // 攻击间隔
    float _attackCooldownTimer;

    [Header("无敌时间")]
    [Tooltip("玩家被攻击后的无敌时间（秒）")]
    public float playerInvincibleTime = 0.5f;  // 玩家无敌时间
    float _playerInvincibleTimer;  // 玩家当前无敌计时

    [Header("远程攻击（仅Ranged类型生效）")]
    public GameObject bulletPrefab;
    public float fireRange = 6f;
    public float fireRate = 1.5f;
    float _fireTimer;
    bool _hasFired;

    [Header("战斗属性")]
    public Transform target;
    public bool isHit;
    public int life = 3;

    [Header("BOSS设置")]
    [Tooltip("是否为BOSS（死亡时触发游戏胜利）")]
    public bool isBoss = false;

    [Header("追击设置")]
    [Tooltip("发现玩家后是否一直追击不丢失（即使玩家跑出视野）")]
    public bool persistentChase = true;  // 默认一直追击
    [Tooltip("失去玩家后多少秒重新搜索")]
    public float searchCooldown = 2f;
    float _searchTimer;

    // ==================== 内部运行变量 ====================
    private State _currentState;
    private float _idleTimer;
    private float _attackTimer;
    private bool _attackHit;
    private bool _deathRewarded;
    private Vector2 _originalScale;
    private bool _hasFoundPlayer;  // 是否曾经发现过玩家

    // ==================== 初始化 ====================
    private void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        _originalScale = new Vector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
        patrolCenter = transform.position;
        RandomPatrolPoint();
        _currentState = State.Idle;
        _idleTimer = 0f;
        _searchTimer = 0f;
        _hasFoundPlayer = false;

        Debug.Log("[" + gameObject.name + "] 状态机启动，初始状态：待机");
    }

    // ==================== 每帧更新 ====================
    private void Update()
    {
        // 根据当前状态执行对应逻辑
        switch (_currentState)
        {
            case State.Idle:    UpdateIdle();    break;
            case State.Patrol:  UpdatePatrol();  break;
            case State.Chase:   UpdateChase();   break;
            case State.Attack:  UpdateAttack(); break;
            case State.Damaged: UpdateDamaged(); break;
            case State.Death:   UpdateDeath();   break;
        }

        // 检查是否被击中（所有状态都需要检测，除了死亡）
        if (isHit && _currentState != State.Death)
        {
            isHit = false;
            SwitchState(State.Damaged);
        }

        if (life <= 0 && _currentState != State.Death)
        {
            SwitchState(State.Death);
        }
    }

    // ==================== 待机状态逻辑 ====================
    private void UpdateIdle()
    {
        _idleTimer += Time.deltaTime;
        if (_idleTimer >= 2f)
        {
            SwitchState(State.Patrol);
            return;
        }

        // 检测玩家
        TryFindPlayer();
    }

    // ==================== 巡逻状态逻辑 ====================
    private void UpdatePatrol()
    {
        if (patrolPoint == Vector2.zero) RandomPatrolPoint();

        FlipTo(patrolPoint);

        transform.position = Vector2.MoveTowards(
            transform.position, patrolPoint, moveSpeed * Time.deltaTime);

        float dist = Vector2.Distance(transform.position, patrolPoint);
        if (dist < 0.1f)
        {
            SwitchState(State.Idle);
            return;
        }

        TryFindPlayer();
    }

    // ==================== 追击状态逻辑 ====================
    private void UpdateChase()
    {
        if (target == null)
        {
            Debug.Log("[" + gameObject.name + "] 丢失目标，重新搜索");
            _hasFoundPlayer = true;  // 保持曾经发现过的标记
            SwitchState(State.Idle);
            return;
        }

        // 面向玩家
        FlipTo(target.position);

        // 计算与玩家的距离
        float dist = DistanceToTarget();

        // 停止距离判断
        if (dist > stopDistance)
        {
            // 朝玩家位置移动
            transform.position = Vector2.MoveTowards(
                transform.position, target.position, chaseSpeed * Time.deltaTime);
        }

        // 进入攻击范围且冷却结束，切换到攻击状态
        float attackRange = (attackType == AttackType.Ranged) ? fireRange : attackArea;
        if (attackPoint != null)
        {
            Collider2D hit = Physics2D.OverlapCircle(
                attackPoint.position, attackRange, targetLayer);
            if (hit != null && _attackCooldownTimer <= 0f)
            {
                Debug.Log("[" + gameObject.name + "] 进入攻击范围，进入攻击");
                SwitchState(State.Attack);
                return;
            }
        }

        // 冷却中，怪物保持追击但等待冷却
        if (_attackCooldownTimer > 0f)
        {
            _attackCooldownTimer -= Time.deltaTime;
        }

        // 【关键修改】即使玩家跑出视野范围，也继续追击
        // 只有在 persistentChase = false 时才会返回待机
        if (!persistentChase && dist > chaseRange)
        {
            Debug.Log("[" + gameObject.name + "] 玩家脱离感知范围，返回待机");
            _hasFoundPlayer = true;  // 保持标记
            SwitchState(State.Idle);
        }
    }

    // ==================== 攻击状态逻辑 ====================
    private void UpdateAttack()
    {
        if (target == null)
        {
            SwitchState(State.Chase);
            return;
        }

        // 远程攻击逻辑
        if (attackType == AttackType.Ranged)
        {
            _fireTimer += Time.deltaTime;

            // 发射子弹后进入冷却
            if (_hasFired)
            {
                if (_fireTimer >= fireRate)
                {
                    _hasFired = false;
                    _fireTimer = 0f;
                    Debug.Log("[" + gameObject.name + "] 攻击结束，进入冷却");
                    _attackCooldownTimer = attackCooldown;
                    SwitchState(State.Chase);
                }
                return;
            }

            // 发射子弹
            if (_fireTimer >= fireRate * 0.5f)
            {
                _hasFired = true;
                _fireTimer = 0f;
                FireBullet();
            }

            float dist = DistanceToTarget();
            if (dist > chaseRange)
            {
                SwitchState(State.Chase);
            }
            return;
        }

        // 近战攻击逻辑
        _attackTimer += Time.deltaTime;

        if (!_attackHit && _attackTimer >= 0.3f && target != null)
        {
            _attackHit = true;
            DealDamageToPlayer();
        }

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.normalizedTime >= 0.95f)
        {
            Debug.Log("[" + gameObject.name + "] 攻击结束，进入冷却");
            _attackCooldownTimer = attackCooldown;  // 设置冷却时间
            SwitchState(State.Chase);
        }
    }

    // ==================== 受伤状态逻辑 ====================
    private void UpdateDamaged()
    {
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.normalizedTime >= 0.95f)
        {
            Debug.Log("[" + gameObject.name + "] 受伤动画结束，继续追击");
            // 受伤后继续追击，不返回待机
            if (target != null)
            {
                SwitchState(State.Chase);
            }
            else
            {
                SwitchState(State.Idle);
            }
        }
    }

    // ==================== 死亡状态逻辑 ====================
    private void UpdateDeath()
    {
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.normalizedTime >= 0.95f && !_deathRewarded)
        {
            _deathRewarded = true;
            SpawnDeathRewards();
        }

        if (info.normalizedTime >= 0.95f)
        {
            Destroy(gameObject);
        }
    }

    // ==================== 状态切换 ====================
    private void SwitchState(State nextState)
    {
        OnStateExit(_currentState);
        _currentState = nextState;
        _idleTimer = 0f;
        _attackTimer = 0f;
        _attackHit = false;
        OnStateEnter(_currentState);
    }

    // ==================== 状态进入逻辑 ====================
    private void OnStateEnter(State state)
    {
        switch (state)
        {
            case State.Idle:
                break;

            case State.Patrol:
                animator.Play("walk");
                RandomPatrolPoint();
                break;

            case State.Chase:
                animator.Play("walk");
                _attackCooldownTimer = 0f;  // 重置攻击冷却
                break;

            case State.Attack:
                _attackTimer = 0f;
                _attackHit = false;
                _hasFired = false;
                _fireTimer = 0f;

                if (attackType == AttackType.Melee)
                {
                    animator.Play("attack");
                    DealDamageToPlayer();
                }
                else
                {
                    animator.Play("attack");
                }
                break;

            case State.Damaged:
                // 【关键修复】播放受击动画
                animator.Play("hit");
                Debug.Log("[" + gameObject.name + "] 播放受击动画");
                break;

            case State.Death:
                _deathRewarded = false;
                animator.Play("dead");
                sprite.color = new Color(1f, 0.2f, 0.2f, 1f);
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;

                // BOSS死亡触发游戏胜利
                if (isBoss && GameManager.instance != null)
                {
                    Debug.Log("[" + gameObject.name + "] BOSS死亡，触发游戏胜利！");
                    GameManager.instance.CompleteCurrentLevel();
                }
                break;
        }
    }

    // ==================== 状态退出逻辑 ====================
    private void OnStateExit(State state)
    {
        // 当前版本各状态退出时无需特殊处理
    }

    // ==================== 尝试找到玩家 ====================
    private void TryFindPlayer()
    {
        if (target != null) return;  // 已经有目标

        // 优先使用触发器检测到的目标
        // 如果没有，通过射线检测或搜索附近玩家
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist <= chaseRange)
            {
                target = player.transform;
                _hasFoundPlayer = true;
                Debug.Log("[" + gameObject.name + "] 发现玩家，开始追击！");
                SwitchState(State.Chase);
            }
        }
    }

    // ==================== 工具方法 ====================

    void FireBullet()
    {
        if (bulletPrefab == null || target == null) return;

        GameObject bulletObj = Instantiate(bulletPrefab, attackPoint.position, Quaternion.identity);
        EnemyProjectile bullet = bulletObj.GetComponent<EnemyProjectile>();
        if (bullet != null)
        {
            Vector2 dir = (target.position - attackPoint.position).normalized;
            bullet.Init(dir);
        }
    }

    private void FlipTo(Vector2 targetPos)
    {
        // sprite 初始朝向与 localScale.x 方向相反，所以判断要反转
        float dir = targetPos.x > transform.position.x ? -1f : 1f;
        transform.localScale = new Vector2(
            Mathf.Abs(_originalScale.x) * dir,
            _originalScale.y
        );
    }

    private void RandomPatrolPoint()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float dist = Mathf.Sqrt(Random.value) * patrolRadius;
        float x = patrolCenter.x + Mathf.Cos(angle) * dist;
        float y = patrolCenter.y + Mathf.Sin(angle) * dist;
        patrolPoint = new Vector2(x, y);
    }

    private float DistanceToTarget()
    {
        if (target == null) return float.MaxValue;
        return Vector2.Distance(transform.position, target.position);
    }

    private void DealDamageToPlayer()
    {
        if (target == null) return;

        Player player = target.GetComponent<Player>();
        if (player != null)
        {
            player.GetHit(harm);
            Debug.Log("[" + gameObject.name + "] 对玩家造成伤害！");
        }
    }

    private void SpawnDeathRewards()
    {
        bool isBoss = CompareTag("boss");

        // ========== 金币掉落 ==========
        float totalStats = life + harm + chaseRange + moveSpeed + chaseSpeed;
        float randomMin = GameManager.instance != null ? GameManager.instance.goldRandomMin : 0.05f;
        float randomMax = GameManager.instance != null ? GameManager.instance.goldRandomMax : 0.7f;
        float goldMultiplier = Random.Range(randomMin, randomMax);
        float finalMultiplier = GameManager.instance != null ? GameManager.instance.goldDropMultiplier : 1f;
        int gold = Mathf.RoundToInt(totalStats * goldMultiplier * finalMultiplier);

        if (AssetManager.instance != null)
        {
            AssetManager.instance.AddGold(gold);
            Debug.Log($"[{gameObject.name}] 死亡，金币 +{gold}");
        }

        // ========== 经验掉落 ==========
        float diff = 1f;
        if (GameData.instance != null)
            diff = GameData.instance.difficultyMultiplier;

        int exp = isBoss ? Mathf.RoundToInt(50 * diff) : Mathf.RoundToInt(15 * diff);
        if (exp > 0 && PlayerManager.instance != null)
        {
            PlayerManager.instance.AddExp(exp);
            Debug.Log($"[{gameObject.name}] 死亡，经验 +{exp}");
        }
    }

    // ==================== 受伤统一入口 ====================
    public void TakeDamage(int damage)
    {
        if (_currentState == State.Death || life <= 0) return;

        life -= damage;
        isHit = true;

        Debug.Log("[" + gameObject.name + "] 受到 " + damage + " 点伤害，剩余生命：" + life);

        if (life <= 0)
        {
            life = 0;
            SwitchState(State.Death);
        }
    }

    public void GetHit(int damage)
    {
        TakeDamage(damage);
    }

    // ==================== 碰撞回调 ====================
    private void OnTriggerEnter2D(Collider2D other)
    {
        // 发现玩家
        if (other.CompareTag("Player"))
        {
            target = other.transform;
            _hasFoundPlayer = true;
            Debug.Log("[" + gameObject.name + "] 进入感知范围，发现玩家！");

            // 如果当前不是死亡/受击状态，立即追击
            if (_currentState != State.Death && _currentState != State.Damaged)
            {
                SwitchState(State.Chase);
            }
        }

        // 被剑击中
        if (other.CompareTag("sword"))
        {
            TakeDamage(1);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // 【关键修改】不轻易清空 target
        // 只有在没有开启持续追击时才清空
        if (other.CompareTag("Player") && !persistentChase)
        {
            target = null;
        }
    }

    // ==================== 编辑器可视化 ====================
    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && target != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(target.position, chaseRange);
        }

        if (attackPoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(attackPoint.position, attackArea);
        }

        Vector2 center = Application.isPlaying ? patrolCenter : (Vector2)transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, patrolRadius);

        if (Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(patrolPoint, 0.1f);
        }
    }
}
