using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UpgradePool", menuName = "Combat/Upgrades/Upgrade Pool")]
public sealed class UpgradePool : ScriptableObject {

	[SerializeField] private List<UpgradeDefinition> m_upgrades = new();

	public IReadOnlyList<UpgradeDefinition> Upgrades => m_upgrades;

}
