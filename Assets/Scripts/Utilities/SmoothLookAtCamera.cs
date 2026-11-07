using UnityEngine;

public class SmoothLookAtCamera : MonoBehaviour {
	
	[Header("Visual Reference")]
	[SerializeField] private GameObject m_visual;

	[Header("Visual Settings")]
	[SerializeField] private float m_smoothSpeed = 5.0f;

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

		Vector3 currentEuler = m_visual.transform.eulerAngles;
		Vector3 targetEuler = targetRotation.eulerAngles;

		float t = Mathf.Clamp01(m_smoothSpeed * Time.deltaTime);

		float x = Mathf.LerpAngle(
			currentEuler.x,
			targetEuler.x,
			t
		);

		float y = Mathf.LerpAngle(
			currentEuler.y,
			targetEuler.y,
			t
		);

		m_visual.transform.rotation = Quaternion.Euler(x, y, 0f);

	}

}