using UnityEngine;

[CreateAssetMenu(fileName = "Vitality", menuName = "Combat/Upgrades/Max Health")]
public sealed class MaxHealthUpgradeDefinition : UpgradeDefinition {

	[SerializeField, Min(1)] private int m_amount = 5;

	public override string Description =>
		$"Each living party member gains {m_amount} maximum HP and {m_amount} current HP.";

	protected override bool CanApplyTo(Unit unit) {
		UnitHealth health = unit.UnitHealth;
		return (
			health != null && 
			health.CanIncreaseMax(m_amount)
		);
	}

	protected override void ApplyTo(Unit unit) {
		unit.UnitHealth.IncreaseMax(m_amount);
	}

}
