using UnityEngine;

// 적 Hit 상태에 붙임: 경직이 끝나면 Walk로 복귀
public class EnemyHitState : StateMachineBehaviour
{
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.GetComponentInParent<Enemy>().OnHitEnd();
    }
}
