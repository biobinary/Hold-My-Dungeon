using UnityEngine;

[CreateAssetMenu(
    fileName = "WaveConfiguration", 
    menuName = "Combat/Arena/Wave Configuration")]
public class WaveConfiguration : ScriptableObject {

	[SerializeField] private EnemySpawnEntry[] m_enemies;
	[SerializeField] private AnimationCurve m_budgetCurve = 
		AnimationCurve.Linear(1, 10, 30, 97);

	public EnemySpawnEntry[] Enemies => m_enemies;

	public int GetBudget(int wave) {
		return Mathf.Max(
			0,
			Mathf.RoundToInt(m_budgetCurve.Evaluate(wave))
		);
	}

}
