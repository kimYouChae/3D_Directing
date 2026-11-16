using UnityEngine;

// 적 Die 상태에 붙임: 애니가 끝까지 재생되면 Destroy (클립 길이가 바뀌어도 맞음, Loop Time은 꺼야 함)
public class EnemyDieState : StateMachineBehaviour
{
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (stateInfo.normalizedTime >= 1f)
            animator.GetComponentInParent<Enemy>().OnDieEnd();   // 한 번만 처리는 Enemy가 막음
    }
}
