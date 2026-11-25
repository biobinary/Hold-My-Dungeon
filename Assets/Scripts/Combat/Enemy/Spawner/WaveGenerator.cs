using System.Collections.Generic;
using UnityEngine;

public sealed class WaveGenerator {

	private readonly WaveConfiguration m_config;

	public WaveGenerator(WaveConfiguration config) {
		m_config = config;
	}

	public List<GameObject> Generate(int wave) {

		var enemies = new List<GameObject>();

		int budget = m_config.GetBudget(wave);

		while (budget > 0) {

			EnemySpawnEntry selected = SelectEnemy(wave, budget);

			if (selected == null)
				break;

			enemies.Add(selected.Prefab);
			budget -= selected.SpawnCost;
		
		}

		return enemies;

	}

	private EnemySpawnEntry SelectEnemy(int wave, int remainingBudget) {

		float totalWeight = 0f;

		foreach (EnemySpawnEntry entry in m_config.Enemies) {

			if (entry.Prefab == null || entry.SpawnCost > remainingBudget)
				continue;

			totalWeight += entry.GetWeight(wave);

		}

		if (totalWeight <= 0f)
			return null;

		float roll = Random.Range(0f, totalWeight);

		EnemySpawnEntry fallback = null;

		foreach (EnemySpawnEntry entry in m_config.Enemies) {

			if (entry.Prefab == null || entry.SpawnCost > remainingBudget)
				continue;

			float weight = entry.GetWeight(wave);

			if (weight <= 0f)
				continue;

			fallback = entry;
			roll -= weight;

			if (roll < 0f)
				return entry;
		
		}

		return fallback;

	}

}
