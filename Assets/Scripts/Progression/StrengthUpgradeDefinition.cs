using UnityEngine;

[CreateAssetMenu(fileName = "Strength", menuName = "Combat/Upgrades/Strength")]
public sealed class StrengthUpgradeDefinition : UpgradeDefinition {

	[SerializeField, Min(1)] private int m_percent = 5;

	public override string Description =>
		$"Each living party member deals {m_percent}% more attack damage.";

	protected override bool CanApplyTo(Unit unit) {

		PlayerStats playerStats = unit.PlayerStats;
		return (
			playerStats != null && 
			playerStats.CanAddAttackDamageBonus(m_percent)
		);

	}

	protected override void ApplyTo(Unit unit) {
		unit.PlayerStats.AddAttackDamageBonus(m_percent);
	}

}
