using UnityEngine;

[CreateAssetMenu(fileName = "Stamina", menuName = "Combat/Upgrades/Max Action Points")]
public sealed class MaxActionPointsUpgradeDefinition : UpgradeDefinition {

	[SerializeField, Min(1)] private int m_amount = 1;

	public override string Description =>
		$"Each living party member gains {m_amount} maximum AP and {m_amount} current AP.";

	protected override bool CanApplyTo(Unit unit) {
		ActionPoints actionPoints = unit.ActionPoints;
		return (
			actionPoints != null && 
			actionPoints.CanIncreaseMax(m_amount)
		);
	}

	protected override void ApplyTo(Unit unit) {
		unit.ActionPoints.IncreaseMax(m_amount);
	}

}
