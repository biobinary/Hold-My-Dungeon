using System.Collections;
using System.Collections.Generic;

public sealed class ApplyStatusToUnitAction : IUnitAction {

	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly StatusEffectDefinition m_statusEffect;
	private readonly CombatManager m_combatManager;
	private readonly List<Unit> m_allies = new();

	public Unit Actor { get; }
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public ApplyStatusToUnitAction(
		Unit actor,
		AbilityDefinition definition,
		AbilityTarget target,
		StatusEffectDefinition statusEffect,
		CombatManager combatManager) {

		Actor = actor;
		m_definition = definition;
		m_target = target;
		m_statusEffect = statusEffect;
		m_combatManager = combatManager;

	}

	public bool TryPrepare() {

		if (!TryGetTargetEffects(out UnitStatusEffects targetEffects))
			return false;

		if (m_statusEffect is SoulLinkStatusEffect soulLink) {
			if (!TryCopyCombatAllies())
				return false;
			if (!SoulLinkRules.CanLink(Actor, m_target.TargetUnit, soulLink, m_allies))
				return false;
		}

		return targetEffects.CanApply(m_statusEffect);

	}

	public IEnumerator Execute() {

		if (!TryGetTargetEffects(out UnitStatusEffects targetEffects))
			yield break;

		if (m_statusEffect is SoulLinkStatusEffect soulLink) {
			if (TryCopyCombatAllies())
				SoulLinkRules.TryLink(Actor, m_target.TargetUnit, soulLink, m_allies);

			yield break;
		}

		targetEffects.TryApply(m_statusEffect, Actor);

	}

	private bool TryGetTargetEffects(out UnitStatusEffects targetEffects) {

		targetEffects = null;
		if (m_statusEffect == null || m_statusEffect.DurationTurns <= 0)
			return false;
		if (m_definition == null || m_definition.TargetRules?.Selection != AbilityTargetSelection.SingleUnit)
			return false;
		if (!AbilityTargetValidator.IsSelectionValid(m_definition, Actor, m_target))
			return false;

		targetEffects = m_target.TargetUnit.UnitStatusEffects;
		return targetEffects != null && targetEffects.isActiveAndEnabled;

	}

	private bool TryCopyCombatAllies() {

		if (m_combatManager == null || !m_combatManager.IsInCombat)
			return false;

		m_combatManager.CopyParticipants(Actor.UnitFaction, m_allies);
		return true;

	}

}
