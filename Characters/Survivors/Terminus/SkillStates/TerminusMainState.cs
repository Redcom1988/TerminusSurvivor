using EntityStates;
using TerminusSurvivor.Components;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    public class TerminusMainState : GenericCharacterMain
    {
        Animator animator;

        public override void OnEnter()
        {
            base.OnEnter();
            animator = TerminusModelAnimator.Get(characterBody);
        }

        public override void Update()
        {
            base.Update();
            if (!animator || !characterMotor || !characterBody)
                return;
            Vector3 velocity = characterMotor.velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            float normalized = characterBody.moveSpeed > 0.05f ? speed / characterBody.moveSpeed : 0f;
            animator.SetFloat("moveSpeed", Mathf.Clamp01(normalized));
        }
    }
}
