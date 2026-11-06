using System;
using System.Collections;

public class CastAction : IUnitAction {

	private readonly IUnitAction m_inner;
	private readonly AbilityAnimationData m_animationData;

	public Unit Actor => m_inner.Actor;
	public int APCost => m_inner.APCost;

	public CastAction(IUnitAction action, AbilityAnimationData animationData) {
		m_inner = action ?? throw new ArgumentNullException(nameof(action));
		m_animationData = animationData;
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

	public IEnumerator Execute() {

		Unit actor = Actor;
		if(!IsActorValid(actor))
			yield break;

		UnitAbilityAnimator animator = actor.UnitAbilityAnimator;
		if (animator == null)
			yield break;

		bool released = false;
		bool castEnded = false;

		if (!animator.PlayCast(
			m_animationData,
			onRelease: () => released = true,
			onFinished: () => castEnded = true,
			onInterrupted: _ => castEnded = true))
			yield break;

		try {

			while (!released && !castEnded) {

				if(!IsActorValid(actor))
					yield break;

				yield return null;

			}

			if (!released || !IsActorValid(actor))
				yield break;

			yield return m_inner.Execute();

			while (!castEnded) {

				if (!IsActorValid(actor))
					yield break;

				yield return null;

			}

		} finally {

			if (animator != null && animator.IsCasting)
				animator.InterruptCast();

		}

	}

}
