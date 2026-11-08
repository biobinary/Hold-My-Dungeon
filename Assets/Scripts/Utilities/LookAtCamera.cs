using UnityEngine;

public class LookAtCamera : MonoBehaviour {
	
	[Header("Visual Reference")]
	[SerializeField] private GameObject m_visual;

	private Camera m_mainCamera;

	private void Start() {
		
		m_mainCamera = Camera.main;

		if (m_visual == null)
			m_visual = gameObject;
	
	}

	private void LateUpdate() {
		
		if (m_mainCamera == null)
			return;

		Vector3 direction =
			m_visual.transform.position -
			m_mainCamera.transform.position;

		if (direction.sqrMagnitude < 0.0001f)
			return;

		Quaternion targetRotation = Quaternion.LookRotation(
			direction,
			Vector3.up
		);

		Vector3 targetEuler = targetRotation.eulerAngles;

		float x = targetEuler.x;
		float y = targetEuler.y;

		m_visual.transform.rotation = Quaternion.Euler(x, y, 0f);

	}

}