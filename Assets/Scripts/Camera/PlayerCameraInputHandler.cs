using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerCameraInputHandler : MonoBehaviour {

	[Header("Input")]
	[SerializeField] private InputActionReference m_moveReference;
	[SerializeField] private InputActionReference m_orbitHoldReference;
	[SerializeField] private InputActionReference m_orbitDeltaReference;
	[SerializeField] private InputActionReference m_zoomReference;

	private InputAction m_moveAction;
	private InputAction m_orbitHoldAction;
	private InputAction m_orbitDeltaAction;
	private InputAction m_zoomAction;

	private bool m_isOrbiting;
	private bool m_waitForOrbitRelease;
	private GameObject m_selectedObject;
	private InputField m_selectedInputField;
	private TMP_InputField m_selectedTMPInputField;

	private void Awake() {
		
		m_moveAction = m_moveReference != null ? m_moveReference.action : null;
		m_orbitHoldAction = m_orbitHoldReference != null ? m_orbitHoldReference.action : null;
		m_orbitDeltaAction = m_orbitDeltaReference != null ? m_orbitDeltaReference.action : null;
		m_zoomAction = m_zoomReference != null ? m_zoomReference.action : null;

		if (m_moveAction == null || m_orbitHoldAction == null ||
			m_orbitDeltaAction == null || m_zoomAction == null) {
			Debug.LogError("Assign input action references for camera movement, orbit hold, orbit delta, zoom and refocus.", this);
			enabled = false;
		}

	}

	private void OnEnable() {
		CancelOrbit();
		m_moveAction?.Enable();
		m_orbitHoldAction?.Enable();
		m_orbitDeltaAction?.Enable();
		m_zoomAction?.Enable();
	}

	private void OnDisable() {
		CancelOrbit();
		m_moveAction?.Disable();
		m_orbitHoldAction?.Disable();
		m_orbitDeltaAction?.Disable();
		m_zoomAction?.Disable();
		m_selectedObject = null;
		m_selectedInputField = null;
		m_selectedTMPInputField = null;
	}

	public bool TryReadInput(
		out Vector2 move, out Vector2 orbitDelta, out float zoom) {
		
		move = Vector2.zero;
		orbitDelta = Vector2.zero;
		zoom = 0f;

		if (!isActiveAndEnabled || !Application.isFocused || Time.timeScale <= 0f ||
			!m_moveAction.enabled || !m_orbitHoldAction.enabled ||
			!m_orbitDeltaAction.enabled || !m_zoomAction.enabled) {
			CancelOrbit();
			return false;
		}

		bool pointerOverUI = IsPointerOverUI();

		if (!IsTextInputFocused())
			move = Vector2.ClampMagnitude(m_moveAction.ReadValue<Vector2>(), 1f);

		orbitDelta = ReadOrbitDelta(pointerOverUI);

		if (!pointerOverUI) {

			zoom = m_zoomAction.ReadValue<float>();

			if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange &&
				(Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer))
				zoom /= 120f;

		}

		return true;

	}

	public void CancelOrbit() {
		m_isOrbiting = false;
		m_waitForOrbitRelease = true;
	}

	private Vector2 ReadOrbitDelta(bool pointerOverUI) {

		if (!m_orbitHoldAction.IsPressed()) {
			m_isOrbiting = false;
			m_waitForOrbitRelease = false;
			return Vector2.zero;
		}

		if (!m_waitForOrbitRelease && m_orbitHoldAction.WasPressedThisFrame()) {
			m_isOrbiting = !pointerOverUI;
			m_waitForOrbitRelease = true;
		}

		return m_isOrbiting ? m_orbitDeltaAction.ReadValue<Vector2>() : Vector2.zero;

	}

	private bool IsTextInputFocused() {
		EventSystem eventSystem = EventSystem.current;
		GameObject selectedObject = eventSystem != null ? eventSystem.currentSelectedGameObject : null;

		if (selectedObject != m_selectedObject) {
			m_selectedObject = selectedObject;
			m_selectedInputField = selectedObject != null ? selectedObject.GetComponentInParent<InputField>() : null;
			m_selectedTMPInputField = selectedObject != null ? selectedObject.GetComponentInParent<TMP_InputField>() : null;
		}

		return (m_selectedInputField != null && m_selectedInputField.isFocused) ||
			(m_selectedTMPInputField != null && m_selectedTMPInputField.isFocused);
	}

	private static bool IsPointerOverUI() {
		EventSystem eventSystem = EventSystem.current;
		Mouse mouse = Mouse.current;
		return eventSystem != null && mouse != null && eventSystem.IsPointerOverGameObject(mouse.deviceId);
	}

	private void OnApplicationFocus(bool hasFocus) {
		CancelOrbit();
	}

	private void OnApplicationPause(bool paused) {
		if (paused)
			CancelOrbit();
	}

}
