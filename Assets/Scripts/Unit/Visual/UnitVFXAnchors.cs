using UnityEngine;
using UnityEngine.XR;

public class UnitVFXAnchors : MonoBehaviour {

	[Header("Anchors")]
	[SerializeField] private Transform m_casterAnchor;

	public Transform Caster => 
		m_casterAnchor != null ? m_casterAnchor : transform;

	public AbilityVFXContext CreateContext() {
		return new AbilityVFXContext(
			Caster
		);
	}

}
