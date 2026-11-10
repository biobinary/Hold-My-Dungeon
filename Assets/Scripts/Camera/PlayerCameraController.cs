using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using Sisus.Init;

[DisallowMultipleComponent]
public sealed class PlayerCameraController : MonoBehaviour<CameraFocusController> {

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
		m_cinemachineCamera.PreviousStateIsValid = false;

	}

	private void Update() {

		if (!m_inputHandler.TryReadInput(
			out Vector2 move, 
			out Vector2 orbitDelta, 
			out float zoom)) {
			
			StopZoom();
			return;

		}

		HandleOrbit(orbitDelta);
		MoveTarget(move);
		HandleZoom(zoom);

	}

	private void LateUpdate() {

		if (m_followTarget == null)
			return;

		m_cameraTarget.position = Vector3.SmoothDamp(
			m_cameraTarget.position,
			m_followTarget.position,
			ref m_followVelocity,
			m_followSmoothTime
		);

	}

	public void SetFollowTarget(Transform followTarget) {

		if (m_followTarget == followTarget)
			return;

		m_followTarget = followTarget;
		m_followVelocity = Vector3.zero;

	}

	private void MoveTarget(Vector2 input) {

		if (input.sqrMagnitude > 0f)
			SetFollowTarget(null);

		if (m_followTarget != null)
			return;

		Vector3 forward = Vector3.ProjectOnPlane(
			m_outputCamera.transform.forward, 
			Vector3.up
		).normalized;
		
		Vector3 right = Vector3.Cross(Vector3.up, forward);
		Vector3 movement = right * input.x + forward * input.y;

		m_cameraTarget.position += movement * (m_moveSpeed * Time.deltaTime);

	}

	private void HandleOrbit(Vector2 delta) {

		m_orbitalFollow.HorizontalAxis.Value = m_orbitalFollow.HorizontalAxis.ClampValue(
			m_orbitalFollow.HorizontalAxis.Value + delta.x * m_orbitSensitivity
		);

		m_orbitalFollow.VerticalAxis.Value = m_orbitalFollow.VerticalAxis.ClampValue(
			m_orbitalFollow.VerticalAxis.Value - delta.y * m_orbitSensitivity
		);

	}

	private void HandleZoom(float input) {

		m_targetDistance = Mathf.Clamp(m_targetDistance - input * m_zoomSpeed, m_distanceRange.x, m_distanceRange.y);

		float distance = m_zoomSmoothTime > 0f
			? Mathf.SmoothDamp(m_orbitalFollow.RadialAxis.Value, m_targetDistance, ref m_zoomVelocity,
				m_zoomSmoothTime, Mathf.Infinity, Time.deltaTime)
			: m_targetDistance;

		m_orbitalFollow.RadialAxis.Value = m_orbitalFollow.RadialAxis.ClampValue(distance);

	}

	private void StopZoom() {

		m_zoomVelocity = 0f;
		if (m_orbitalFollow != null)
			m_targetDistance = m_orbitalFollow.RadialAxis.Value;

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
