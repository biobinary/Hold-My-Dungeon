using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class UnitMotor : MonoBehaviour {

	[Header("References")]
	[SerializeField] private CharacterController m_characterController;

	[Header("Movement Settings")]
	[SerializeField] private float m_maxSpeed = 10.0f;
	[SerializeField] private float m_acceleration = 4.0f;
	[SerializeField] private float m_deceleration = 6.0f;
	[SerializeField] private float m_stoppingDistance = 0.5f;
	[SerializeField] private float m_rotationSpeed = 5.0f;

	public float MaxSpeed => m_maxSpeed;
	public float CurrentSpeed => m_currentSpeed;

	private Vector3 m_destination;
	private float m_currentSpeed = 0.0f;
	private bool m_hasArrived = true;

	private void Awake() {
		ValidateController();
	}

	private void OnDisable() {
		Stop();
	}

	private bool ValidateController() {

		if (m_characterController != null)
			return true;

		Debug.LogError("UnitMotor requires a CharacterController reference.", this);
		m_currentSpeed = 0.0f;
		enabled = false;
		return false;

	}

	private void Update() {

		if (!ValidateController())
			return;

		if (m_hasArrived) {
			m_currentSpeed = 0.0f;
			m_hasArrived = true;
			m_characterController.SimpleMove(Vector3.zero);
			return;
		}

		Vector3 direction = Flat(m_destination - m_characterController.transform.position);
		float distance = direction.magnitude;

		float remainingDistance = Mathf.Max(
			0.0f, distance - m_stoppingDistance
		);

		if(remainingDistance <= 0.001f) {
			m_currentSpeed = 0.0f;
			m_hasArrived = true;
			m_characterController.SimpleMove(Vector3.zero);
			return;
		}

		float brakingSpeed = Mathf.Sqrt(
			2.0f * m_deceleration * remainingDistance
		);

		float desiredSpeed = Mathf.Min(
			m_maxSpeed, 
			brakingSpeed
		);

		float rate = desiredSpeed > m_currentSpeed ? 
			m_acceleration : m_deceleration;

		m_currentSpeed = Mathf.MoveTowards(
			m_currentSpeed, desiredSpeed, rate * Time.deltaTime
		);

		float speed = Mathf.Min(
			m_currentSpeed, 
			remainingDistance / Mathf.Max(Time.deltaTime, 0.0001f)
		);

		m_characterController.SimpleMove(direction.normalized * speed);
		HandleRotation(direction.normalized);

	}

	public void FaceTowards(Vector3 worldPosition) {
	
		Vector3 direction = Flat(worldPosition - transform.position);

		if (direction.sqrMagnitude <= 0.0001f)
			return;

		HandleRotation(direction);

	}

	private void HandleRotation(Vector3 lookAtTarget) {

		Vector3 positionToLookAt;

		positionToLookAt.x = lookAtTarget.x;
		positionToLookAt.y = 0.0f;
		positionToLookAt.z = lookAtTarget.z;

		Quaternion currentRotation = transform.rotation;
		Quaternion targetRotation = Quaternion.LookRotation(positionToLookAt);

		transform.rotation = Quaternion.Slerp(currentRotation, targetRotation, m_rotationSpeed * Time.deltaTime);

	}

	private Vector3 Flat(Vector3 point) {
		return Vector3.ProjectOnPlane(point, Vector3.up);
	}

	public void Move(Vector3 destination) {
		if (!ValidateController())
			return;

		m_destination = destination;
		m_hasArrived = false;
	}

	public IEnumerator WaitUntilArrived() {
		
		while(isActiveAndEnabled && !m_hasArrived)
			yield return null;

		yield break;

	}

	public void Stop() {
		m_currentSpeed = 0.0f;
		m_hasArrived = true;
	}

}
