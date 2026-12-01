using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CastAction : IUnitAction {

	private const double AnimationEventTimeoutSeconds = 10.0;

	private readonly IUnitAction m_inner;
	private readonly AbilityAnimationData m_animationData;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly AbilityDefinition m_abilityDefinition;
	private readonly AbilityTarget m_facingTarget;

	public Unit Actor => m_inner.Actor;
	public int APCost => m_inner.APCost;

	private VFXHandle m_castVFXHandle;

	public CastAction(
		IUnitAction action, AbilityAnimationData animationData,
		AbilityVFXController abilityVFXController = null,
		AbilityDefinition abilityDefinition = null,
		AbilityTarget facingTarget = default,
		AbilitySFXController abilitySFXController = null) {
		
		m_inner = action ?? throw new ArgumentNullException(nameof(action));
		m_animationData = animationData;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;
		m_abilityDefinition = abilityDefinition;
		m_facingTarget = facingTarget;

	}

	private bool IsActorValid(Unit actor) {

		if (actor == null || !actor.isActiveAndEnabled)
			return false;

		if (!actor.IsAlive || actor.IsKnockdown)
			return false;

		return true;

	}

	public bool TryPrepare() {

		Unit actor = Actor;
		if(!IsActorValid(actor)) 
			return false;

		UnitAbilityAnimator animator = actor.UnitAbilityAnimator;
		if (animator == null || !animator.CanPlayCast(m_animationData))
			return false;

		return m_inner.TryPrepare();

	}

	private Vector3? GetFacingPoint() {

		Unit targetUnit = m_facingTarget.TargetUnit;
		if (targetUnit != null)
			return targetUnit.transform.position;

		IReadOnlyList<WorldTarget> worldTargets = m_facingTarget.Targets;
		if (worldTargets != null && worldTargets.Count > 0)
			return worldTargets[worldTargets.Count - 1].Position;

		IReadOnlyList<Vector3> groundPoints = m_facingTarget.GroundPoints;
		if (groundPoints != null && groundPoints.Count > 0)
			return groundPoints[groundPoints.Count - 1];

		return null;

	}

	public IEnumerator Execute() {

		Unit actor = Actor;
		if(!IsActorValid(actor))
			yield break;

		UnitAbilityAnimator animator = actor.UnitAbilityAnimator;
		if (animator == null)
			yield break;

		bool released = false;
		bool castEnded = false;

		UnitMotor motor = actor.UnitMotor;
		if (motor != null && GetFacingPoint() is Vector3 facingPoint)
			motor.FaceTowardsImmediately(facingPoint);

		if (!animator.PlayCast(
			m_animationData,
			onRelease: () => released = true,
			onFinished: () => castEnded = true,
			onInterrupted: _ => castEnded = true))
			yield break;

		UnitVFXAnchors vfxAnchors = Actor.GetComponent<UnitVFXAnchors>();

		if (vfxAnchors != null && 
			m_abilityVFXController != null &&
			m_abilityDefinition != null) {

			m_castVFXHandle?.Stop();
			m_castVFXHandle = m_abilityVFXController.PlayCast(
				m_abilityDefinition.VFXProfile,
				vfxAnchors.CreateContext()
			);

		}

		try {

			if (m_abilityDefinition != null)
				m_abilitySFXController?.Play(m_abilityDefinition.SFXProfile, AbilitySFXPhase.Cast, actor.transform);

			double releaseDeadline = Time.timeAsDouble + AnimationEventTimeoutSeconds;
			while (!released && !castEnded) {

				if(!IsActorValid(actor))
					yield break;

				if (Time.timeAsDouble >= releaseDeadline) {
					
					Debug.LogWarning(
						$"Cast state '{m_animationData.CastState}' for {actor.name} timed out waiting for Anim_Release.",
						actor);
					
					yield break;

				}

				yield return null;

			}

			if (!released || !IsActorValid(actor))
				yield break;

			m_castVFXHandle?.Stop();
			m_castVFXHandle = null;

			if (m_abilityDefinition != null)
				m_abilitySFXController?.Play(m_abilityDefinition.SFXProfile, AbilitySFXPhase.Release, actor.transform);

			yield return m_inner.Execute();

			double finishDeadline = Time.timeAsDouble + AnimationEventTimeoutSeconds;
			
			while (!castEnded) {

				if (!IsActorValid(actor))
					yield break;

				if (Time.timeAsDouble >= finishDeadline) {
			
					Debug.LogWarning(
						$"Cast state '{m_animationData.CastState}' for {actor.name} timed out waiting for Anim_CastFinished.",
						actor);
					
					yield break;
				
				}

				yield return null;

			}

		} finally {

			m_castVFXHandle?.Stop();
			m_castVFXHandle = null;

			if (animator != null && animator.IsCasting)
				animator.InterruptCast();

		}

	}

}
