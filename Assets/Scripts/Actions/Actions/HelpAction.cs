using System.Collections;

internal sealed class HelpAction : IUnitAction {

	private readonly HelpAbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly int m_healAmount;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;

	public Unit Actor { get; }
	public int APCost => m_definition.APCost;

	internal HelpAction(
		Unit actor,
		HelpAbilityDefinition definition,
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

	public bool TryPrepare() => TryGetTargetHealth(out _);

	public IEnumerator Execute() {

		if (!TryGetTargetHealth(out UnitHealth targetHealth))
			yield break;

		targetHealth.Heal(m_healAmount);

		Unit target = m_target.TargetUnit;
		if (target == null)
			yield break;

		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, target.transform);

		if (m_abilityVFXController == null)
			yield break;

		if (!target.TryGetComponent(out UnitVFXAnchors targetAnchors))
			yield break;

		m_abilityVFXController.PlayRelease(
			m_definition.VFXProfile,
			targetAnchors.CreateContext()
		);

	}

	private bool TryGetTargetHealth(out UnitHealth targetHealth) {

		targetHealth = null;

		Unit target = m_target.TargetUnit;
		if (target == null || !target.IsKnockdown)
			return false;

		if (!AbilityTargetValidator.IsSelectionValid(m_definition, Actor, m_target))
			return false;

		UnitHealth health = target.UnitHealth;
		if (!health.CanHeal(m_healAmount))
			return false;

		targetHealth = health;
		return true;

	}

}
