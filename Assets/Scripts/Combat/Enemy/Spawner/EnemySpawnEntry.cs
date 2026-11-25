using System;
using UnityEngine;

[Serializable]
public class EnemySpawnEntry {

	[Header("Main Unit")]
	[SerializeField] private GameObject m_prefab;

	[Header("Properties")]
	[SerializeField, Min(1)] private int m_spawnCost = 1;
	[SerializeField, Min(1)] private int m_minimumWave = 1;
	[SerializeField] private AnimationCurve m_spawnWeight;

	public GameObject Prefab => m_prefab;
	public int SpawnCost => Mathf.Max(1, m_spawnCost);

	public float GetWeight(int wave) {

		if (wave < m_minimumWave)
			return 0f;

		return Mathf.Max(
			0f, m_spawnWeight.Evaluate(wave)
		);
	
	}

}