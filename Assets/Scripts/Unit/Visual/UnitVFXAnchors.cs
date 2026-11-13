using UnityEngine;

public class UnitVFXAnchors : MonoBehaviour {

	[Header("Anchors")]
	[SerializeField] private Transform m_casterAnchor;
	[SerializeField] private Transform m_casterRightHand;
	[SerializeField] private Transform m_casterLeftHand;

	public Transform Caster => 
		m_casterAnchor != null ? m_casterAnchor : transform;

	public Transform RightHand =>
		m_casterRightHand != null ? m_casterRightHand : transform;

	public Transform LeftHand =>
		m_casterLeftHand != null ? m_casterLeftHand : transform;

	public AbilityVFXContext CreateContext() {
		return new AbilityVFXContext(
			Caster,
			RightHand,
			LeftHand
		);
	}

}
