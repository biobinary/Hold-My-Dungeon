using System.Collections;

internal sealed class ApplyStatusToSelfAction : IUnitAction {

	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly StatusEffectDefinition m_statusEffect;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;

	public Unit Actor { get; }
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	internal ApplyStatusToSelfAction(
		Unit actor,
		AbilityDefinition definition,
		AbilityTarget target,
		StatusEffectDefinition statusEffect,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		Actor = actor;
		m_definition = definition;
		m_target = target;
		m_statusEffect = statusEffect;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;

	}

	public bool TryPrepare() {
		
		if (!AbilityTargetValidator.IsSelectionValid(m_definition, Actor, m_target))
			return false;
		
		if (!Actor.UnitHealth.HasHealth)
			return false;

		UnitStatusEffects statusEffects = Actor.UnitStatusEffects;
		if (statusEffects == null || !statusEffects.isActiveAndEnabled)
			return false;

		return statusEffects.CanApply(m_statusEffect);

	}

	public IEnumerator Execute() {
		
		if (!TryPrepare())
			yield break;

		if (!Actor.UnitStatusEffects.TryApply(m_statusEffect, Actor))
			yield break;

		if (Actor == null)
			yield break;

		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, Actor.transform);

		if (m_abilityVFXController == null)
			yield break;
		
		if (!Actor.TryGetComponent(out UnitVFXAnchors anchors))
			yield break;

		m_abilityVFXController.PlayRelease(
			m_definition.VFXProfile,
			anchors.CreateContext()
		);
	
	}

}
