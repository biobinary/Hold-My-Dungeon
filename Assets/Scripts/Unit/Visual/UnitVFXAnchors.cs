using UnityEngine;

public class UnitVFXAnchors : MonoBehaviour {

	[Header("Anchors")]
	[SerializeField] private Transform m_casterAnchor;
	[SerializeField] private Transform m_casterBody;

	public Transform Caster => 
		m_casterAnchor != null ? m_casterAnchor : transform;

	public Transform Body =>
		m_casterBody != null ? m_casterBody : transform;

	public AbilityVFXContext CreateContext() {
		return new AbilityVFXContext(
			Caster,
			Body
		);
	}

}
