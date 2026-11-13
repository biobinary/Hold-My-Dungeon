using UnityEngine;

public class UnitVFXAnchors : MonoBehaviour {

	[Header("Anchors")]
	[SerializeField] private Transform m_casterAnchor;
	[SerializeField] private Transform m_casterHand;

	public Transform Caster => 
		m_casterAnchor != null ? m_casterAnchor : transform;

	public Transform Hand =>
		m_casterHand != null ? m_casterHand : transform;

	public AbilityVFXContext CreateContext() {
		return new AbilityVFXContext(
			Caster,
			Hand
		);
	}

}
