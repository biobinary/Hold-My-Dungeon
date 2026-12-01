using System.Collections;
using System.Collections.Generic;

public sealed class ApplyStatusToUnitAction : IUnitAction {

	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly StatusEffectDefinition m_statusEffect;
	private readonly CombatManager m_combatManager;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly List<Unit> m_allies = new();

	public Unit Actor { get; }
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public ApplyStatusToUnitAction(
		Unit actor,
		AbilityDefinition definition,
		AbilityTarget target,
		StatusEffectDefinition statusEffect,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		Actor = actor;
		m_definition = definition;
		m_target = target;
		m_statusEffect = statusEffect;
		m_combatManager = combatManager;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;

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

		Unit target = m_target.TargetUnit;
		
		if (m_statusEffect is SoulLinkStatusEffect soulLink) {
			
			if (!TryCopyCombatAllies())
				yield break;
			
			if (!SoulLinkRules.TryLink(Actor, target, soulLink, m_allies))
				yield break;
		
		} else if (!targetEffects.TryApply(m_statusEffect, Actor)) {
			yield break;
		
		}

		if (target == null)
			yield break;

		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, target.transform);

		if (m_abilityVFXController == null)
			yield break;

		UnitVFXAnchors targetAnchors = target.GetComponent<UnitVFXAnchors>();
		if (targetAnchors == null)
			yield break;

		m_abilityVFXController.PlayImpact(
			m_definition.VFXProfile,
			targetAnchors.CreateContext()
		);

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
