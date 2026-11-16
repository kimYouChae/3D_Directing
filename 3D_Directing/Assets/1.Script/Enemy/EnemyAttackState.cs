using UnityEngine;

// 적 Attack 상태에 붙임
// 피격 순간은 TakeDamage 쪽만 알기 때문에, 진행도를 매 프레임 Enemy에 넣어 두고 Enemy가 슈퍼아머를 판정한다
public class EnemyAttackState : StateMachineBehaviour
{
    private Enemy enemy;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemy = animator.GetComponentInParent<Enemy>();
        enemy.OnAttackEnter();
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemy.SetAttackProgress(stateInfo.normalizedTime);
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemy.OnAttackExit();
    }
}
