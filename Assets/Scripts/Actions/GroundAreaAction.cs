using System.Collections;

public sealed class GroundAreaAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public GroundAreaAction(Unit actor, AbilityDefinition definition, AbilityTarget target) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;

	}

	public bool TryPrepare() {

		if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(m_definition, out _))
			return false;

		return AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target);

	}

	public IEnumerator Execute() {
		yield break;
	}

}
