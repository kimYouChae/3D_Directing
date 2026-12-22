using UnityEngine;

public class EnemyHitState : StateMachineBehaviour
{
    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (stateInfo.normalizedTime >= 1f && !animator.IsInTransition(layerIndex))
            animator.GetComponentInParent<Enemy>().OnHitEnd();
    }
}
