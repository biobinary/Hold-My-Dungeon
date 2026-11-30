using UnityEngine;

[CreateAssetMenu(fileName = "Agility", menuName = "Combat/Upgrades/Agility")]
public sealed class AgilityUpgradeDefinition : UpgradeDefinition {

	[SerializeField, Range(1, 99)] private int m_percent = 5;

	public override string Description =>
		$"Each living party member spends {m_percent}% less AP to move.";

	protected override bool CanApplyTo(Unit unit) {

		PlayerStats playerStats = unit.PlayerStats;
		return (
			playerStats != null && 
			playerStats.CanAddMovementAPCostReduction(m_percent)
		);

	}

	protected override void ApplyTo(Unit unit) {
		unit.PlayerStats.AddMovementAPCostReduction(m_percent);
	}

}
