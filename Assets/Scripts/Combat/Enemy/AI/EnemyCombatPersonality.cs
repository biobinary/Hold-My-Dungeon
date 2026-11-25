using UnityEngine;

[CreateAssetMenu(fileName = "EnemyCombatPersonality", menuName = "Combat/AI/Enemy Combat Personality")]
public sealed class EnemyCombatPersonality : ScriptableObject {

	[Header("Ability Effects")]
	[SerializeField, Min(0f)] private float m_damageWeight = 1.5f;
	[SerializeField, Min(0f)] private float m_finisherWeight = 0.75f;
	[SerializeField, Min(0f)] private float m_healingWeight = 1.4f;
	[SerializeField, Min(0f)] private float m_statusWeight = 0.35f;
	[SerializeField, Min(0f)] private float m_friendlyRiskWeight = 1.8f;

	[Header("Planning")]
	[SerializeField, Min(0f)] private float m_safetyWeight = 0.18f;
	[SerializeField, Min(0f)] private float m_apCostWeight = 0.24f;
	[SerializeField, Range(0f, 0.5f)] private float m_followUpWeight = 0.25f;

	internal float DamageWeight => GetWeight(m_damageWeight);
	internal float FinisherWeight => GetWeight(m_finisherWeight);
	internal float HealingWeight => GetWeight(m_healingWeight);
	internal float StatusWeight => GetWeight(m_statusWeight);
	internal float FriendlyRiskWeight => GetWeight(m_friendlyRiskWeight);
	internal float SafetyWeight => GetWeight(m_safetyWeight);
	internal float APCostWeight => GetWeight(m_apCostWeight);
	internal float FollowUpWeight => Mathf.Min(0.5f, GetWeight(m_followUpWeight));

	private static float GetWeight(float weight) =>
		float.IsNaN(weight) || float.IsInfinity(weight) ? 0f : Mathf.Max(0f, weight);

}
