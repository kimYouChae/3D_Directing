using UnityEngine;

// 적 수치 데이터 (값은 Inspector에서 설정)
// 런타임 상태(현재 HP, 다음 공격 시각)는 넣지 않는다 -> Enemy가 가짐
[CreateAssetMenu(fileName = "EnemyData", menuName = "Data/EnemyData")]
public class EnemyData : ScriptableObject
{
    [SerializeField] private float maxHp;            // 시작 HP
    [SerializeField] private float moveSpeed;        // Walk 이동 속도
    [SerializeField] private float attackCooldown;   // 공격 쿨타임 (초)
    [SerializeField] private float attackRange;      // 공격 사거리 (y 뺀 거리, 이 안이면 멈추고 공격)
    [SerializeField] private float chaseMargin;      // 대기 중 attackRange + 이 값보다 멀어져야 다시 추적 (경계 떨림 방지)
    [SerializeField, Range(0f, 1f)] private float armorStart;   // 슈퍼아머 시작 (Attack 애니 진행도)
    [SerializeField, Range(0f, 1f)] private float armorEnd;     // 슈퍼아머 끝 (Attack 애니 진행도)

    [SerializeField, Range(0f, 1f)] private float attackHitTime = .5f;
    [SerializeField, Min(0f)] private float attackDamage = 10f;

    public float AttackHitTime => attackHitTime;
    public float AttackDamage => attackDamage;
    [SerializeField] private EffectSpawn armorHitSparks;
    public EffectSpawn ArmorHitSparks => armorHitSparks;

    public float MaxHp => maxHp;
    public float MoveSpeed => moveSpeed;
    public float AttackCooldown => attackCooldown;
    public float AttackRange => attackRange;
    public float ChaseRange => attackRange + chaseMargin;
    public float ArmorStart => armorStart;
    public float ArmorEnd => armorEnd;
}
