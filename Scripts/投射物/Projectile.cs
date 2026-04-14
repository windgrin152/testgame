using UnityEngine;

/// <summary>
/// 玩家右键技能发射的投射物：直线飞行，命中敌人时结算伤害后销毁。
/// 需挂载到技能预制体根物体，配合 IsTrigger 的 Collider2D 使用。
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    /// <summary>飞行速度（单位/秒）。</summary>
    public float speed = 12f;

    /// <summary>最大存活时长（秒），超时自动销毁。</summary>
    public float lifetime = 4f;

    /// <summary>命中敌人时造成的伤害值（不含装备加成，装备加成在脚本中动态计算）。</summary>
    public int damage = 1;

    /// <summary>命中哪些 Layer 时销毁（用于打墙消失等场景）。</summary>
    public LayerMask hitMask;

    // 运行时飞行方向
    Vector2 _dir;
    // 已存活计时
    float _t;

    /// <summary>
    /// 初始化投射物方向。需在 Instantiate 后立即调用。
    /// </summary>
    /// <param name="worldDirection">世界空间飞行方向（非零向量）</param>
    public void Init(Vector2 worldDirection)
    {
        // 归一化并缓存方向
        _dir = worldDirection.sqrMagnitude > 0.01f ? worldDirection.normalized : Vector2.right;
        // 根据方向计算并设置旋转角度，使 Sprite 指向飞行方向
        float ang = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(ang, Vector3.forward);
    }

    void Awake()
    {
        // 确保碰撞体为触发器模式（检测命中但不产生物理碰撞）
        var c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;

        // 使用 Kinematic 刚体，禁止重力，避免物理干扰飞行轨迹
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }
    }

    void Update()
    {
        // 按速度向量移动（手动控制，不依赖刚体物理）
        transform.position += (Vector3)(_dir * speed * Time.deltaTime);
        _t += Time.deltaTime;
        // 超过最大存活时长后自动销毁
        if (_t >= lifetime)
            Destroy(gameObject);
    }

    /// <summary>
    /// 触发器命中检测：命中敌人（带 FSM）时结算伤害并销毁。
    /// </summary>
    void OnTriggerEnter2D(Collider2D other)
    {
        // 忽略玩家自身
        if (other.CompareTag("Player")) return;

        // 尝试获取敌人状态机组件，结算伤害（装备攻击加成在此处生效）
        var fsm = other.GetComponent<EnemyFSM>();
        if (fsm != null)
        {
            // 统一调用受伤函数
            fsm.TakeDamage(damage);

            Destroy(gameObject);
            return;
        }

        // 非敌人碰撞体：检查是否命中需销毁的 Layer
        if (hitMask.value != 0 && ((1 << other.gameObject.layer) & hitMask.value) != 0)
            Destroy(gameObject);
    }
}
