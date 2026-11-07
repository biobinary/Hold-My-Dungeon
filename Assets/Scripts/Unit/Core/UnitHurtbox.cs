
using UnityEngine;

public class UnitHurtbox : MonoBehaviour {
	
	[SerializeField] private LayerMask m_hurtboxLayerMask;

	private Rigidbody[] m_rigidbodies;
	private Collider[] m_colliders;

	private bool m_isEnabled;

	public bool IsEnabled => m_isEnabled;

	private void Awake() {
		
		m_rigidbodies =
			GetComponentsInChildren<Rigidbody>(true);

		m_colliders =
			GetComponentsInChildren<Collider>(true);

	}

	private void OnEnable() {
		SetupRigidbodies();
		SetEnabled(true);
	}

	private void OnDisable() {
		SetEnabled(false);
	}

	private bool IsInHurtboxLayer(int layer) {
		return (m_hurtboxLayerMask.value & (1 << layer)) != 0;
	}

	private void SetupRigidbodies() {
		
		foreach (Rigidbody rb in m_rigidbodies) {
		
			if (!IsInHurtboxLayer(rb.gameObject.layer))
				continue;

			rb.isKinematic = true;

		}

	}

	public void SetEnabled(bool isEnabled) {
		
		if (m_isEnabled == isEnabled)
			return;

		m_isEnabled = isEnabled;

		foreach (Collider collider in m_colliders) {
		
			if (!IsInHurtboxLayer(collider.gameObject.layer))
				continue;

			collider.enabled = isEnabled;
		
		}

	}

}
