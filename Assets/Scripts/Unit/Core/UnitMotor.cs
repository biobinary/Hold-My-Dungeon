
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnitMotor : MonoBehaviour {

	[Header("References")]
	[SerializeField] private CharacterController m_characterController;

	[Header("Movement Settings")]
	[SerializeField] private float m_maxSpeed = 6.0f;
	[SerializeField] private float m_acceleration = 12.0f;
	[SerializeField] private float m_deceleration = 16.0f;
	[SerializeField] private float m_rotationSpeed = 7.0f;

	[Header("Path Following")]
	[SerializeField] private float m_waypointRadius = 0.2f;
	[SerializeField] private float m_stoppingDistance = 0.08f;
	[SerializeField] private float m_cornerSlowdownAngle = 90.0f;

	[Header("Targeting")]
	[SerializeField] private float m_targetingRotationSpeed = 5.0f;
	[SerializeField] private float m_rotationTolerance = 0.5f;

	public float MaxSpeed => m_maxSpeed;
	public float CurrentSpeed => m_currentSpeed;
	public CharacterController Controller => m_characterController;

	public bool IsFollowingPath => m_waypointIndex < m_paths.Count;

	private readonly List<Vector3> m_paths = new();

	private int m_waypointIndex;
	private float m_currentSpeed;

	private Vector3 m_segmentStart;

	private Quaternion m_targetRotation;
	private bool m_hasTargetRotation;

	private void Awake() {
		ValidateController();
	}

	private void OnDisable() {
		Stop();
	}

	private bool ValidateController() {

		if (m_characterController != null)
			return true;

		Debug.LogError(
			"UnitMotor requires a CharacterController reference.",
			this
		);

		enabled = false;
		return false;
	}

	private void Update() {

		UpdateWaypoint();

		if (!IsFollowingPath) {
			UpdateTargetRotation();
			m_characterController.SimpleMove(Vector3.zero);
			return;
		}

		Vector3 offset = Flat(
			m_paths[m_waypointIndex] - m_characterController.transform.position
		);

		float distance = offset.magnitude;

		if (distance <= 0.0001f)
			return;

		Vector3 direction = offset / distance;

		float desiredSpeed = CalculateDesiredSpeed(distance);

		UpdateSpeed(desiredSpeed);
		UpdateMovementRotation(direction);

		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f)
			return;

		float step = Mathf.Min(
			m_currentSpeed * deltaTime,
			distance
		);

		Vector3 velocity = direction * (step / deltaTime);

		m_characterController.SimpleMove(velocity);

		UpdateWaypoint();
	}

	private float CalculateDesiredSpeed(float distance) {

		bool isLast = m_waypointIndex == m_paths.Count - 1;

		float radius = isLast
			? m_stoppingDistance
			: m_waypointRadius;

		float brakingDistance = Mathf.Max(
			0f,
			distance - radius
		);

		float cornerSpeed = CalculateCornerSpeed();

		float brakingSpeed = Mathf.Sqrt(
			cornerSpeed * cornerSpeed +
			2f * m_deceleration * brakingDistance
		);

		return Mathf.Min(m_maxSpeed, brakingSpeed);
	}

	private float CalculateCornerSpeed() {

		if (m_waypointIndex >= m_paths.Count - 1)
			return 0f;

		Vector3 currentWaypoint = m_paths[m_waypointIndex];
		Vector3 nextWaypoint = m_paths[m_waypointIndex + 1];

		Vector3 incoming = Flat(
			currentWaypoint - m_segmentStart
		);

		Vector3 outgoing = Flat(
			nextWaypoint - currentWaypoint
		);

		if (incoming.sqrMagnitude < 0.0001f ||
			outgoing.sqrMagnitude < 0.0001f)
			return 0f;

		float angle = Vector3.Angle(incoming, outgoing);

		float factor = 1f - Mathf.Clamp01(
			angle / Mathf.Max(1f, m_cornerSlowdownAngle)
		);

		return m_maxSpeed * factor;

	}

	private void UpdateSpeed(float desiredSpeed) {

		float rate = desiredSpeed > m_currentSpeed
			? m_acceleration
			: m_deceleration;

		m_currentSpeed = Mathf.MoveTowards(
			m_currentSpeed,
			desiredSpeed,
			rate * Time.deltaTime
		);
	}

	private void UpdateMovementRotation(Vector3 direction) {

		if (direction.sqrMagnitude < 0.0001f)
			return;

		Quaternion targetRotation = Quaternion.LookRotation(
			direction,
			Vector3.up
		);

		SmoothRotate(targetRotation, m_rotationSpeed);
	}

	private void UpdateTargetRotation() {

		if (!m_hasTargetRotation)
			return;

		SmoothRotate(
			m_targetRotation,
			m_targetingRotationSpeed
		);

		float facingAngle = Quaternion.Angle(
			m_characterController.transform.rotation,
			m_targetRotation
		);

		if (facingAngle <= m_rotationTolerance)
			CompleteTargetRotation();

	}

	private void CompleteTargetRotation() {
		m_characterController.transform.rotation = m_targetRotation;
		m_hasTargetRotation = false;
	}

	private void SmoothRotate(
		Quaternion targetRotation,
		float speed
	) {

		float t = 1f - Mathf.Exp(
			-speed * Time.deltaTime
		);

		m_characterController.transform.rotation = Quaternion.Slerp(
			m_characterController.transform.rotation,
			targetRotation,
			t
		);
	}

	public void FaceTowards(Vector3 worldPosition) =>
		FaceTowards(worldPosition, immediately: false);

	internal void FaceTowardsImmediately(Vector3 worldPosition) =>
		FaceTowards(worldPosition, immediately: true);

	private void FaceTowards(Vector3 worldPosition, bool immediately) {

		if (m_characterController == null || IsFollowingPath)
			return;

		Vector3 direction = Flat(
			worldPosition - m_characterController.transform.position
		);

		if (direction.sqrMagnitude < 0.0001f) {
			
			if (immediately)
				m_hasTargetRotation = false;

			return;

		}

		m_targetRotation = Quaternion.LookRotation(
			direction,
			Vector3.up
		);

		if(immediately) {
			CompleteTargetRotation();
			return;
		}

		m_hasTargetRotation = true;

	}

	private void UpdateWaypoint() {

		while (IsFollowingPath) {

			Vector3 offset = Flat(
				m_paths[m_waypointIndex] - m_characterController.transform.position
			);

			bool isLast = m_waypointIndex == m_paths.Count - 1;

			float radius = isLast
				? m_stoppingDistance
				: m_waypointRadius;

			if (offset.sqrMagnitude > radius * radius)
				break;

			m_segmentStart = m_paths[m_waypointIndex];
			m_waypointIndex++;

			if (!IsFollowingPath) {
				Stop();
				break;
			}
		}
	}

	private Vector3 Flat(Vector3 vector) {
		return Vector3.ProjectOnPlane(vector, Vector3.up);
	}

	public void Move(IReadOnlyList<Vector3> newPath) {

		Stop();

		if (!ValidateController() || newPath == null)
			return;

		m_segmentStart = m_characterController.transform.position;

		for (int i = 0; i < newPath.Count; i++)
			m_paths.Add(newPath[i]);

		UpdateWaypoint();

	}

	public void Teleport(Vector3 position) {

		Stop();

		m_characterController.enabled = false;
		m_characterController.transform.position = position;
		m_characterController.enabled = true;

	}

	internal static void SwapPositions(UnitMotor first, UnitMotor second) {

		first.Stop();
		second.Stop();

		CharacterController firstBody = first.Controller;
		CharacterController secondBody = second.Controller;
		
		Vector3 firstPosition = firstBody.transform.position;
		Vector3 secondPosition = secondBody.transform.position;

		firstBody.enabled = false;
		secondBody.enabled = false;
		
		try {
			firstBody.transform.position = secondPosition;
			secondBody.transform.position = firstPosition;
		
		} finally {
			firstBody.enabled = true;
			secondBody.enabled = true;
		
		}

	}

	public IEnumerator WaitUntilArrived() {

		while (isActiveAndEnabled && IsFollowingPath)
			yield return null;

	}

	public void Stop() {

		m_paths.Clear();
		m_waypointIndex = 0;
		m_currentSpeed = 0f;

		m_hasTargetRotation = false;

	}

}
