using System;
using System.Collections.Generic;
using EntityStates;
using KinematicCharacterController;
using PaladinMod.Misc;
using PaladinMod.Modules;
using RoR2;
using RoR2.Projectile;
using RoR2.Skills;
using UnityEngine;
using UnityEngine.Networking;

namespace PaladinMod.States;

public class Slash : BaseSkillState, IStepSetter
{
	public static float damageCoefficient = 3f;

	public float baseDuration = 1.8f;

	public static float attackRecoil = 1.5f;

	public static float hitHopVelocity = 5.5f;

	private const float attackStartTime = 0.21f;

	private const float attackStartTimAlt = 0.25f;

	private const float attackEndTime = 0.35f;

	public static float earlyExitTime = 0.22f;

	public static float earlyExitTime2 = 0.75f;

	public static float earlyExitTimeORIGINAL = 0.46f;

	public int swingIndex;

	private bool inCombo;

	private float earlyExitDuration;

	private float duration;

	private bool hasFired;

	private float hitPauseTimer;

	protected OverlapAttack attack;

	private bool inHitPause;

	private bool hasHopped;

	private float stopwatch;

	private bool cancelling;

	private Animator animator;

	private HitStopCachedState hitStopCachedState;

	private PaladinSwordController swordController;

	private Vector3 storedVelocity;

	private PaladinVRController vrController;

	private GameObject swingEffectInstance;

	private bool storedJump;

	public override void OnEnter()
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Expected Obj, but got Unknown
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Expected Obj, but got Unknown
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		((BaseState)this).OnEnter();
		duration = baseDuration / ((BaseState)this).attackSpeedStat;
		if (swingIndex == 1)
		{
			earlyExitDuration = duration * earlyExitTime2;
		}
		else
		{
			earlyExitDuration = duration * earlyExitTime;
		}
		hasFired = false;
		cancelling = false;
		animator = ((EntityState)this).GetModelAnimator();
		swordController = ((EntityState)this).GetComponent<PaladinSwordController>();
		vrController = ((EntityState)this).GetComponent<PaladinVRController>();
		((BaseState)this).StartAimMode(0.5f + duration, false);
		((EntityState)this).characterBody.isSprinting = false;
		((EntityState)this).characterBody.outOfCombatStopwatch = 0f;
		((EntityState)this).characterBody.OnJump += CharacterBody_OnJump;
		if (Object.op_Implicit((Object)(object)swordController))
		{
			swordController.attacking = true;
		}
		HitBoxGroup hitBoxGroup = null;
		Transform modelTransform = ((EntityState)this).GetModelTransform();
		if (Object.op_Implicit((Object)(object)modelTransform))
		{
			hitBoxGroup = Array.Find(((Component)modelTransform).GetComponents<HitBoxGroup>(), (HitBoxGroup element) => element.groupName == "Sword");
		}
		Util.PlaySound("PaladinCloth1", ((EntityState)this).gameObject);
		string text = "Slash" + (1 + swingIndex);
		if (inCombo)
		{
			text = "SlashCombo1";
		}
		((EntityState)this).PlayCrossfade("Gesture, Override", text, "Slash.playbackRate", duration, 0.05f * duration);
		if (!animator.GetBool("isMoving") && animator.GetBool("isGrounded"))
		{
			((EntityState)this).PlayCrossfade("FullBody, Override", text, "Slash.playbackRate", duration, 0.05f * duration);
		}
		float num = damageCoefficient;
		attack = new OverlapAttack();
		attack.damageType = DamageTypeCombo.GenericPrimary;
		attack.attacker = ((EntityState)this).gameObject;
		attack.inflictor = ((EntityState)this).gameObject;
		attack.teamIndex = ((BaseState)this).GetTeam();
		attack.damage = num * ((BaseState)this).damageStat;
		attack.procCoefficient = 1f;
		attack.hitEffectPrefab = swordController.hitEffect;
		attack.forceVector = Vector3.zero;
		attack.pushAwayForce = 750f;
		attack.hitBoxGroup = hitBoxGroup;
		attack.isCrit = ((BaseState)this).RollCrit();
		attack.impactSound = Asset.swordHitSoundEventS.index;
		if (swordController.isBlunt)
		{
			attack.impactSound = Asset.batHitSoundEventS.index;
		}
		if (((EntityState)this).characterBody.HasBuff(Buffs.overchargeBuff))
		{
			attack.damageType = DamageTypeCombo.op_Implicit((DamageType)32);
			attack.damage = 4f * ((BaseState)this).damageStat;
		}
	}

	private void CharacterBody_OnJump()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if (inHitPause)
		{
			storedVelocity = ((EntityState)this).characterMotor.velocity;
			storedJump = true;
		}
	}

	public override void OnExit()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		((EntityState)this).OnExit();
		if (!hasFired)
		{
			FireAttack();
		}
		if (inHitPause)
		{
			((BaseState)this).ConsumeHitStopCachedState(hitStopCachedState, ((EntityState)this).characterMotor, animator);
			inHitPause = false;
		}
		if (Object.op_Implicit((Object)(object)swordController))
		{
			swordController.attacking = false;
		}
	}

	protected virtual void FireSwordBeam()
	{
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		if (PaladinPlugin.IsLocalVRPlayer(((EntityState)this).characterBody))
		{
			if (Object.op_Implicit((Object)(object)swordController) && swordController.swordActive)
			{
				Camera main = Camera.main;
				((Component)main).transform.Rotate(5f, 0f, 0f);
				Vector3 val = Vector3.Lerp(((Component)main).transform.forward, vrController.GetSwordPointingVR(), 0.1f);
				((Component)main).transform.Rotate(-5f, 0f, 0f);
				Quaternion val2 = Util.QuaternionSafeLookRotation(val, vrController.GetSlashUpwardVR());
				ProjectileManager.instance.FireProjectile(Projectiles.swordBeamProjectile, ((Component)main).transform.position, val2, ((EntityState)this).gameObject, 3f * ((BaseState)this).damageStat, 0f, Util.CheckRoll(((BaseState)this).critStat, ((EntityState)this).characterBody.master), (DamageColorIndex)5, (GameObject)null, 160f, (Nullable)null);
			}
		}
		else
		{
			Ray aimRay = ((BaseState)this).GetAimRay();
			if (Object.op_Implicit((Object)(object)swordController) && swordController.swordActive)
			{
				ProjectileManager.instance.FireProjectile(Projectiles.swordBeamProjectile, aimRay.origin, Util.QuaternionSafeLookRotation(aimRay.direction), ((EntityState)this).gameObject, 3f * ((BaseState)this).damageStat, 0f, Util.CheckRoll(((BaseState)this).critStat, ((EntityState)this).characterBody.master), (DamageColorIndex)5, (GameObject)null, 160f, (Nullable)null);
			}
		}
	}

	protected virtual void OnHitAuthority()
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		if (!hasHopped)
		{
			if (Object.op_Implicit((Object)(object)((EntityState)this).characterMotor) && !((EntityState)this).characterMotor.isGrounded)
			{
				((BaseState)this).SmallHop(((EntityState)this).characterMotor, hitHopVelocity);
			}
			if (((EntityState)this).skillLocator.utility.skillDef.skillNameToken == "PALADIN_UTILITY_DASH_NAME")
			{
				((EntityState)this).skillLocator.utility.RunRecharge(1f);
			}
			hasHopped = true;
		}
		if (inHitPause)
		{
			return;
		}
		if (((EntityState)this).characterMotor.velocity != Vector3.zero)
		{
			storedVelocity = ((EntityState)this).characterMotor.velocity;
		}
		hitStopCachedState = ((BaseState)this).CreateHitStopCachedState(((EntityState)this).characterMotor, animator, "Slash.playbackRate");
		float num = 0.075f;
		if (swingIndex == 1)
		{
			num = 0.22f;
		}
		hitPauseTimer = num / ((BaseState)this).attackSpeedStat;
		inHitPause = true;
		if (Object.op_Implicit((Object)(object)swingEffectInstance))
		{
			ScaleParticleSystemDuration component = swingEffectInstance.GetComponent<ScaleParticleSystemDuration>();
			if (Object.op_Implicit((Object)(object)component))
			{
				component.newDuration = 20f;
			}
		}
	}

	public void FireAttack()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		if (((EntityState)this).isAuthority)
		{
			Ray aimRay = ((BaseState)this).GetAimRay();
			Vector3 direction = aimRay.direction;
			direction.y = Mathf.Max(direction.y, direction.y * 0.5f);
			((BaseState)this).FindModelChild("SwordHitboxAnchor").rotation = Util.QuaternionSafeLookRotation(direction);
		}
		if (!hasFired)
		{
			hasFired = true;
			swordController.PlaySwingSound();
			if (((EntityState)this).isAuthority)
			{
				string text = null;
				text = ((swingIndex != 0) ? "SwingLeft" : "SwingRight");
				((BaseState)this).AddRecoil(-1f * attackRecoil, -2f * attackRecoil, -0.5f * attackRecoil, 0.5f * attackRecoil);
				Transform val = ((BaseState)this).FindModelChild(text);
				if (Object.op_Implicit((Object)(object)val))
				{
					swingEffectInstance = Object.Instantiate<GameObject>(swordController.swingEffect, val);
					ScaleParticleSystemDuration component = swingEffectInstance.GetComponent<ScaleParticleSystemDuration>();
					if (Object.op_Implicit((Object)(object)component))
					{
						component.newDuration = component.initialDuration;
					}
				}
				FireSwordBeam();
			}
		}
		if (((EntityState)this).isAuthority && attack.Fire((List<HurtBox>)null))
		{
			OnHitAuthority();
		}
	}

	public override void FixedUpdate()
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		((EntityState)this).FixedUpdate();
		if (Object.op_Implicit((Object)(object)animator))
		{
			animator.SetBool("inCombat", true);
		}
		hitPauseTimer -= Time.deltaTime;
		if (hitPauseTimer <= 0f && inHitPause)
		{
			((BaseState)this).ConsumeHitStopCachedState(hitStopCachedState, ((EntityState)this).characterMotor, animator);
			inHitPause = false;
			if (storedVelocity != Vector3.zero)
			{
				((BaseCharacterController)((EntityState)this).characterMotor).Motor.ForceUnground(0.1f);
				((EntityState)this).characterMotor.velocity = storedVelocity;
			}
			if (Object.op_Implicit((Object)(object)swingEffectInstance))
			{
				ScaleParticleSystemDuration component = swingEffectInstance.GetComponent<ScaleParticleSystemDuration>();
				if (Object.op_Implicit((Object)(object)component))
				{
					component.newDuration = component.initialDuration;
				}
			}
		}
		if (!inHitPause)
		{
			stopwatch += Time.deltaTime;
		}
		else
		{
			stopwatch += 0.05f * Time.deltaTime;
			if (Object.op_Implicit((Object)(object)((EntityState)this).characterMotor))
			{
				((EntityState)this).characterMotor.velocity = Vector3.zero;
			}
			if (Object.op_Implicit((Object)(object)animator))
			{
				animator.SetFloat("Slash.playbackRate", 0.05f);
			}
		}
		float num = ((swingIndex == 1) ? 0.25f : 0.21f);
		if ((stopwatch >= duration * num && stopwatch <= duration * 0.35f) || PaladinPlugin.IsLocalVRPlayer(((EntityState)this).characterBody))
		{
			FireAttack();
		}
		if (((EntityState)this).isAuthority && stopwatch >= duration)
		{
			((EntityState)this).outer.SetNextStateToMain();
		}
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		if (cancelling)
		{
			return (InterruptPriority)0;
		}
		if (stopwatch >= earlyExitDuration)
		{
			return (InterruptPriority)0;
		}
		return (InterruptPriority)1;
	}

	public void SetStep(int i)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		swingIndex = i;
		if (swingIndex > 1)
		{
			((InstanceData)((BaseSkillState)this).activatorSkillSlot.skillInstanceData).step = 0;
			swingIndex = 0;
			inCombo = true;
		}
	}

	public override void OnSerialize(NetworkWriter writer)
	{
		((BaseSkillState)this).OnSerialize(writer);
		writer.Write((byte)swingIndex);
	}

	public override void OnDeserialize(NetworkReader reader)
	{
		((BaseSkillState)this).OnDeserialize(reader);
		swingIndex = reader.ReadByte();
	}
}
