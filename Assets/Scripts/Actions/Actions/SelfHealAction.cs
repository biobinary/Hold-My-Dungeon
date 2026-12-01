using System.Collections;

internal sealed class SelfHealAction : IUnitAction {

	private readonly SelfHealAbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly int m_healAmount;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;

	public Unit Actor { get; }
	public int APCost => m_definition.APCost;

	internal SelfHealAction(
		Unit actor,
		SelfHealAbilityDefinition definition,
		AbilityTarget target,
		int healAmount,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		Actor = actor;
		m_definition = definition;
		m_target = target;
		m_healAmount = healAmount;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;

	}

	public bool TryPrepare() {
		
		if (!AbilityTargetValidator.IsSelectionValid(m_definition, Actor, m_target))
			return false;

		return Actor.UnitHealth.HasHealth;

	}

	public IEnumerator Execute() {
		
		if (!TryPrepare())
			yield break;

		Actor.UnitHealth.Heal(m_healAmount);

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
