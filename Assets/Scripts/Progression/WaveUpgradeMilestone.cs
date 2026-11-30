using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class WaveUpgradeMilestone {

	internal const int MaxChoices = 3;

	[SerializeField, Min(1)] private int m_wave = 3;
	[SerializeField] private List<UpgradeDefinition> m_upgrades = new();

	public int Wave => m_wave;

	internal List<UpgradeDefinition> DrawOptions(IReadOnlyList<Unit> party) {

		List<UpgradeDefinition> candidates = new();
		
		foreach (UpgradeDefinition upgrade in m_upgrades) {
		
			if (upgrade == null || candidates.Contains(upgrade))
				continue;

			if (upgrade.CanOffer(party))
				candidates.Add(upgrade);
		
		}

		int choiceCount = Mathf.Min(MaxChoices, candidates.Count);
		choiceCount = Mathf.Min(choiceCount, candidates.Count);

		List<UpgradeDefinition> options = new List<UpgradeDefinition>(choiceCount);
		
		while (options.Count < choiceCount) {
			int index = UnityEngine.Random.Range(0, candidates.Count);
			options.Add(candidates[index]);
			candidates.RemoveAt(index);
		}

		return options;

	}

}
