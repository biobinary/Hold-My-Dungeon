
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class PlayerInteractionInputHandler : MonoBehaviour {
	
	public event Action<WorldTarget> OnLeftClick;
	public event Action<WorldTarget> OnRightClick;

	[Header("Input")]
	[SerializeField] private InputActionReference m_leftClickReference;
	[SerializeField] private InputActionReference m_positionReference;
	[SerializeField] private InputActionReference m_rightClickReference;

	[Header("World Targeting")]
	[SerializeField] private Camera m_camera;
	[SerializeField, Min(0f)] private float m_maxDistance = 1000f;
	[SerializeField] private LayerMask m_excludedWorldLayers = 0;

	private InputAction m_leftClickAction;
	private InputAction m_positionAction;
	private InputAction m_rightClickAction;
	private int? m_worldRaycastMaskOverride;

	private WorldTarget m_hoveredTarget = default;
	public WorldTarget HoveredTarget => m_hoveredTarget;
	public bool IsInputAvailable => isActiveAndEnabled &&
		m_leftClickAction != null && m_leftClickAction.enabled &&
		m_positionAction != null && m_positionAction.enabled &&
		m_rightClickAction != null && m_rightClickAction.enabled &&
		Mouse.current != null;

	private void Awake() {
		
		m_leftClickAction = m_leftClickReference != null ? m_leftClickReference.action : null;
		m_positionAction = m_positionReference != null ? m_positionReference.action : null;
		m_rightClickAction = m_rightClickReference != null ? m_rightClickReference.action : null;

		if ( m_leftClickAction == null || 
			 m_positionAction == null || 
			 m_rightClickAction == null ) {
			
			Debug.LogError(
				"Missing input action references.",
				this
			);

			enabled = false;
			return;
		
		}

		if (m_camera == null)
			m_camera = Camera.main;

	}

	private void LateUpdate() {
		
		if (!IsInputAvailable) {
			ClearHoveredTarget();
			return;
		}

		bool rightClicked = m_rightClickAction.WasPressedThisFrame();
		bool leftClicked = m_leftClickAction.WasPressedThisFrame();

		if (IsPointerOverUI()) {
			ClearHoveredTarget();
			return;
		}

		Vector2 screenPosition = m_positionAction.ReadValue<Vector2>();
		WorldTarget target = GetWorldTarget(screenPosition);

		m_hoveredTarget = target;

		if (rightClicked) {
			OnRightClick?.Invoke(target);
			 
		} else if(leftClicked) {
			OnLeftClick?.Invoke(target);

		}
	
	}

	private WorldTarget GetWorldTarget(Vector2 screenPosition) {
		
		if (m_camera == null)
			m_camera = Camera.main;

		if (m_camera == null)
			return default;

		Ray ray = m_camera.ScreenPointToRay(screenPosition);
		int layerMask = m_worldRaycastMaskOverride ?? ~m_excludedWorldLayers.value;

		if (!Physics.Raycast(
			ray,
			out RaycastHit hit,
			m_maxDistance,
			layerMask,
			QueryTriggerInteraction.Ignore)) {
			
			return default;
		
		}

		return new WorldTarget(hit);
	
	}

	private static bool IsPointerOverUI() {
		
		EventSystem eventSystem = EventSystem.current;
		Mouse mouse = Mouse.current;

		return eventSystem != null &&
			   mouse != null &&
			   eventSystem.IsPointerOverGameObject(mouse.deviceId);

	}

	public void SetWorldRaycastMaskOverride(int? layerMask) {
		m_worldRaycastMaskOverride = layerMask;
		ClearHoveredTarget();
	}

	public void ClearHoveredTarget() {
		m_hoveredTarget = default;
	}

	private void OnDisable() {
		ClearHoveredTarget();
	}

}
