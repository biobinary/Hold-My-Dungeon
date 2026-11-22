using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using Sisus.Init;

[DisallowMultipleComponent]
public sealed class PlayerCameraController : MonoBehaviour<CameraFocusController> {

	private const float FocusBoundaryInset = 2f;
	private const float PanSlowingDistance = 2f;

	[Header("References")]
	[SerializeField] private PlayerCameraInputHandler m_inputHandler;
	[SerializeField] private CinemachineCamera m_cinemachineCamera;
	[SerializeField] private CinemachineOrbitalFollow m_orbitalFollow;
	[SerializeField] private CinemachineRotationComposer m_rotationComposer;
	[SerializeField] private Transform m_cameraTarget;
	[SerializeField] private Camera m_outputCamera;

	[Header("Movement")]
	[SerializeField, Min(0f)] private float m_moveSpeed = 12f;
	[SerializeField, Min(0f)] private float m_positionDamping = 0.15f;
	[SerializeField, Min(0.01f)] private float m_followSmoothTime = 0.2f;

	[Header("Orbit")]
	[SerializeField] private float m_initialYaw = 0f;
	[SerializeField] private float m_initialPitch = 55f;
	[SerializeField] private Vector2 m_pitchRange = new Vector2(25f, 75f);
	[SerializeField, Min(0f)] private float m_orbitSensitivity = 0.2f;

	[Header("Zoom")]
	[SerializeField, Min(0.01f)] private float m_initialDistance = 18f;
	[SerializeField] private Vector2 m_distanceRange = new Vector2(6f, 30f);
	[SerializeField, Min(0f)] private float m_zoomSpeed = 2f;
	[SerializeField, Min(0f)] private float m_zoomSmoothTime = 0.12f;

	private CameraFocusController m_focusController;
	private CinemachineConfiner3D m_confiner;

	private float m_targetDistance;
	private float m_zoomVelocity;

	private Transform m_followTarget;
	private Vector3 m_followVelocity;

	protected override void Init(CameraFocusController cameraFocusController) {
		m_focusController = cameraFocusController;
	}

	protected override void OnAwake() {
		
		base.OnAwake();

		if (m_inputHandler == null || 
			m_cinemachineCamera == null || 
			m_orbitalFollow == null ||
			m_rotationComposer == null || 
			m_cameraTarget == null || 
			m_outputCamera == null) {
			Debug.LogError("Assign the camera input handler, Cinemachine components, camera target and output camera.", this);
			enabled = false;
			return;
		}

		ClampSettings();
		ConfigureRig();

	}

	private void ConfigureRig() {
		
		m_cinemachineCamera.Follow = m_cameraTarget;
		m_cinemachineCamera.LookAt = m_cameraTarget;

		m_orbitalFollow.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
		m_orbitalFollow.TargetOffset = Vector3.zero;
		m_orbitalFollow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
		m_orbitalFollow.TrackerSettings.PositionDamping = Vector3.one * m_positionDamping;

		m_orbitalFollow.Radius = 1f;
		m_orbitalFollow.HorizontalAxis = new InputAxis {
			Value = m_initialYaw,
			Center = m_initialYaw,
			Range = new Vector2(-180f, 180f),
			Wrap = true
		};

		m_orbitalFollow.VerticalAxis = new InputAxis {
			Value = m_initialPitch,
			Center = m_initialPitch,
			Range = m_pitchRange
		};

		m_orbitalFollow.RadialAxis = new InputAxis {
			Value = m_initialDistance,
			Center = m_initialDistance,
			Range = m_distanceRange
		};

		m_rotationComposer.TargetOffset = Vector3.zero;
		m_rotationComposer.Composition.ScreenPosition = Vector2.zero;
		m_rotationComposer.Composition.DeadZone.Enabled = false;
		m_rotationComposer.Composition.HardLimits.Enabled = false;
		m_rotationComposer.Lookahead.Enabled = false;
		m_rotationComposer.CenterOnActivate = true;
		m_rotationComposer.Damping = Vector2.zero;

		m_targetDistance = m_initialDistance;
		m_zoomVelocity = 0f;

		m_cinemachineCamera.TryGetComponent(out m_confiner);
		BoxCollider boundary = GetActiveBoundary();
		if (boundary != null) {
			m_cameraTarget.position = ClampFocusPosition(boundary, m_cameraTarget.position);
			m_orbitalFollow.RadialAxis.Range = GetZoomRange(boundary);
			m_orbitalFollow.RadialAxis.Value = m_orbitalFollow.RadialAxis.ClampValue(m_initialDistance);
		}

		m_cinemachineCamera.PreviousStateIsValid = false;

	}

	private void Update() {

		BoxCollider boundary = GetActiveBoundary();
		bool hasInput = m_inputHandler.TryReadInput(out Vector2 move, out Vector2 orbitDelta, out float zoom);

		if (hasInput) {
			HandleOrbit(orbitDelta);
			MoveTarget(move, boundary);
		}

		UpdateFollowTarget(boundary);

		if (hasInput)
			HandleZoom(zoom, boundary);
		else
			StopZoom(boundary);

	}

	private void UpdateFollowTarget(BoxCollider boundary) {

		if (m_followTarget == null)
			return;

		Vector3 destination = m_followTarget.position;
		if (boundary != null)
			destination = ClampFocusPosition(boundary, destination);

		Vector3 position = Vector3.SmoothDamp(
			m_cameraTarget.position,
			destination,
			ref m_followVelocity,
			m_followSmoothTime
		);

		if (boundary != null) {
			Vector3 clampedPosition = ClampFocusPosition(boundary, position);
			Vector3 correction = position - clampedPosition;
			if (correction.sqrMagnitude > 0.000001f)
				m_followVelocity = Vector3.ProjectOnPlane(m_followVelocity, correction);

			position = clampedPosition;
		}

		m_cameraTarget.position = position;

	}

	public void SetFollowTarget(Transform followTarget) {

		if (m_followTarget == followTarget)
			return;

		m_followTarget = followTarget;
		m_followVelocity = Vector3.zero;

	}

	private void MoveTarget(Vector2 input, BoxCollider boundary) {

		if (input.sqrMagnitude == 0f)
			return;

		SetFollowTarget(null);

		Vector3 forward = Vector3.ProjectOnPlane(m_outputCamera.transform.forward, Vector3.up).normalized;
		Vector3 right = Vector3.Cross(Vector3.up, forward);
		Vector3 movement = (right * input.x + forward * input.y) * (m_moveSpeed * Time.deltaTime);

		if (boundary == null) {
			m_cameraTarget.position += movement;
			return;
		}

		Transform boundaryTransform = boundary.transform;
		Bounds focusBounds = GetLocalFocusBounds(boundary);
		Vector3 localPosition = boundaryTransform.InverseTransformPoint(m_cameraTarget.position);
		Vector3 localMovement = boundaryTransform.InverseTransformVector(movement);

		localMovement.x = SlowPanAxis(localPosition.x, localMovement.x, focusBounds.min.x, focusBounds.max.x);
		localMovement.z = SlowPanAxis(localPosition.z, localMovement.z, focusBounds.min.z, focusBounds.max.z);

		m_cameraTarget.position = boundaryTransform.TransformPoint(focusBounds.ClosestPoint(localPosition + localMovement));

	}

	private static float SlowPanAxis(float position, float movement, float min, float max) {

		float distanceToEdge = movement >= 0f ? max - position : position - min;
		float speedFactor = Mathf.SmoothStep(0.15f, 1f, distanceToEdge / PanSlowingDistance);
		return movement * speedFactor;

	}

	private BoxCollider GetActiveBoundary() {

		if (m_confiner == null || !m_confiner.isActiveAndEnabled || !m_confiner.IsValid)
			return null;

		return m_confiner.BoundingVolume as BoxCollider;

	}

	private static Bounds GetLocalFocusBounds(BoxCollider boundary) {

		Vector3 extents = boundary.size * 0.5f;
		Vector3 inset = Vector3.Min(
			Vector3.one * FocusBoundaryInset, 
			extents * 0.5f
		);
		
		Bounds bounds = new Bounds();
		bounds.SetMinMax(
			boundary.center - extents + new Vector3(inset.x, 0f, inset.z),
			boundary.center + extents - inset
		);
		
		return bounds;

	}

	private static Vector3 ClampFocusPosition(BoxCollider boundary, Vector3 position) {

		Transform boundaryTransform = boundary.transform;
		Vector3 localPosition = boundaryTransform.InverseTransformPoint(position);
		return boundaryTransform.TransformPoint(GetLocalFocusBounds(boundary).ClosestPoint(localPosition));

	}

	private void HandleOrbit(Vector2 delta) {

		m_orbitalFollow.HorizontalAxis.Value = m_orbitalFollow.HorizontalAxis.ClampValue(
			m_orbitalFollow.HorizontalAxis.Value + delta.x * m_orbitSensitivity
		);

		m_orbitalFollow.VerticalAxis.Value = m_orbitalFollow.VerticalAxis.ClampValue(
			m_orbitalFollow.VerticalAxis.Value - delta.y * m_orbitSensitivity
		);

	}

	private void HandleZoom(float input, BoxCollider boundary) {

		Vector2 range = GetZoomRange(boundary);
		float targetDistance = Mathf.Clamp(m_targetDistance, range.x, range.y);

		if (input != 0f) {
			float nextDistance = Mathf.Clamp(targetDistance - input * m_zoomSpeed, range.x, range.y);
			if (nextDistance != targetDistance)
				m_targetDistance = targetDistance = nextDistance;
		}

		float currentDistance = m_orbitalFollow.RadialAxis.Value;
		if (currentDistance > range.y) {
			currentDistance = range.y;
			m_zoomVelocity = 0f;
		}

		float distance = m_zoomSmoothTime > 0f
			? Mathf.SmoothDamp(currentDistance, targetDistance, ref m_zoomVelocity,
				m_zoomSmoothTime, Mathf.Infinity, Time.deltaTime)
			: targetDistance;

		float boundedDistance = Mathf.Clamp(distance, 0.01f, range.y);
		if (boundedDistance != distance)
			m_zoomVelocity = 0f;

		SetZoomDistance(boundedDistance, range);

	}

	private Vector2 GetZoomRange(BoxCollider boundary) {

		if (boundary == null)
			return m_distanceRange;

		Transform boundaryTransform = boundary.transform;
		Vector3 direction = Quaternion.Euler(
			m_orbitalFollow.VerticalAxis.Value, 
			m_orbitalFollow.HorizontalAxis.Value, 0f) * Vector3.back;
		
		Vector3 origin = boundaryTransform.InverseTransformPoint(m_cameraTarget.position) - boundary.center;
		Vector3 localDirection = boundaryTransform.InverseTransformVector(direction);
		Vector3 extents = boundary.size * 0.5f;

		float xDistance = DistanceToBoxFace(origin.x, localDirection.x, extents.x);
		float yDistance = DistanceToBoxFace(origin.y, localDirection.y, extents.y);
		float zDistance = DistanceToBoxFace(origin.z, localDirection.z, extents.z);

		float maxDistance = Mathf.Clamp(Mathf.Min(Mathf.Min(xDistance, yDistance), zDistance), 0.01f, m_distanceRange.y);
		float minDistance = Mathf.Max(0.01f, m_distanceRange.x * (maxDistance / m_distanceRange.y));

		return new Vector2(minDistance, maxDistance);

	}

	private static float DistanceToBoxFace(float origin, float direction, float extent) {

		if (Mathf.Abs(direction) < 0.000001f)
			return float.PositiveInfinity;

		float face = direction > 0f ? extent : -extent;
		return (face - origin) / direction;

	}

	private void SetZoomDistance(float distance, Vector2 range) {
		
		m_orbitalFollow.RadialAxis.Range = new Vector2(
			Mathf.Min(distance, range.x), 
			range.y
		);
		
		m_orbitalFollow.RadialAxis.Value = distance;

	}

	private void StopZoom(BoxCollider boundary = null) {

		m_zoomVelocity = 0f;
		if (m_orbitalFollow == null)
			return;

		m_targetDistance = m_orbitalFollow.RadialAxis.Value;
		
		if (boundary != null) {
			Vector2 range = GetZoomRange(boundary);
			m_targetDistance = Mathf.Min(m_targetDistance, range.y);
			SetZoomDistance(m_targetDistance, range);
		}

	}

	private void OnEnable() {
		
		if(m_focusController != null)
			m_focusController.RegisterCamera(this);

	}

	private void OnDisable() {

		if(m_focusController != null)
			m_focusController.UnregisterCamera(this);

		if (m_inputHandler != null)
			m_inputHandler.CancelOrbit();

		StopZoom();

	}

	private void OnValidate() {
		ClampSettings();
	}

	private void ClampSettings() {

		m_moveSpeed = Mathf.Max(0f, m_moveSpeed);
		m_positionDamping = Mathf.Max(0f, m_positionDamping);
		m_followSmoothTime = Mathf.Max(0.01f, m_followSmoothTime);
		m_orbitSensitivity = Mathf.Max(0f, m_orbitSensitivity);
		m_pitchRange.x = Mathf.Clamp(m_pitchRange.x, 1f, 89f);
		m_pitchRange.y = Mathf.Clamp(m_pitchRange.y, m_pitchRange.x, 89f);
		m_initialPitch = Mathf.Clamp(m_initialPitch, m_pitchRange.x, m_pitchRange.y);
		m_initialYaw = Mathf.Repeat(m_initialYaw + 180f, 360f) - 180f;
		m_distanceRange.x = Mathf.Max(0.01f, m_distanceRange.x);
		m_distanceRange.y = Mathf.Max(m_distanceRange.x, m_distanceRange.y);
		m_initialDistance = Mathf.Clamp(m_initialDistance, m_distanceRange.x, m_distanceRange.y);
		m_zoomSpeed = Mathf.Max(0f, m_zoomSpeed);
		m_zoomSmoothTime = Mathf.Max(0f, m_zoomSmoothTime);

	}

}
