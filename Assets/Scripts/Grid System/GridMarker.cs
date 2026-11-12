using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class GridMarker : MonoBehaviour {

	[Header("References")]
	[SerializeField] private GameObject m_markerVisual;

	[Header("Hover")]
	[SerializeField] private Color m_hoverBorderColor = new(0f, 0.27058825f, 1f, 1f);
	[SerializeField] private Color m_hoverFillColor = new(0.3529412f, 0.5294118f, 1f, 1f);

	private static readonly int BorderColorId = Shader.PropertyToID("_BorderColor");
	private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

	private bool m_initialized;

	private Renderer m_renderer;
	private MaterialPropertyBlock m_normalProperties;
	private MaterialPropertyBlock m_colorProperties;
	private Transform m_visual;
	private Vector3 m_originalVisualLocalPosition;
	private float m_hoverOffset;

	private bool m_isHovered;
	
	private Vector2Int m_gridPosition = default;
	private UnitFaction m_faction = UnitFaction.None;
	public Vector2Int GridPosition => m_gridPosition;

	private void Awake() {
		Initialize();
	}

	private bool Initialize() {
		
		if (m_initialized)
			return m_visual != null && m_normalProperties != null;

		m_initialized = true;

		if (m_markerVisual == null) {
			Debug.LogError("Grid marker requires a marker visual reference.", this);
			enabled = false;
			return false;
		}

		Transform visual = m_markerVisual.transform;
		if (visual == transform || !visual.IsChildOf(transform)) {
			Debug.LogError("Grid marker visual must be a child of the marker root.", this);
			enabled = false;
			return false;
		}

		if (!m_markerVisual.TryGetComponent(out m_renderer)) {
			Debug.LogError("Grid marker visual requires a Renderer component.", this);
			enabled = false;
			return false;
		}

		Material material = m_renderer.sharedMaterial;
		if (material == null || !material.HasProperty(BorderColorId) || !material.HasProperty(FillColorId)) {
			Debug.LogError("Grid marker requires a renderer with _BorderColor and _FillColor properties.", this);
			enabled = false;
			return false;
		}

		m_visual = visual;
		m_originalVisualLocalPosition = m_visual.localPosition;
		
		m_normalProperties = new MaterialPropertyBlock();
		m_colorProperties = new MaterialPropertyBlock();
		
		m_renderer.GetPropertyBlock(m_normalProperties);
		m_renderer.GetPropertyBlock(m_colorProperties);
		
		return true;
	
	}

	public void Setup(
		Vector2Int gridPosition,
		Vector3 worldPosition,
		float cellSize,
		UnitFaction faction = UnitFaction.None) {
		
		if (!Initialize())
			return;

		if (m_gridPosition != gridPosition || m_faction != faction)
			ResetVisuals();

		m_gridPosition = gridPosition;
		m_faction = faction;
		transform.position = worldPosition;
		transform.localScale = Vector3.one * cellSize;
		
		ApplyHoverPosition();

	}

	public void SetHovered(bool hovered) {
		
		if (!Initialize() || !isActiveAndEnabled || m_isHovered == hovered)
			return;

		m_isHovered = hovered;
		
		if (hovered)
			SetColors(m_hoverBorderColor, m_hoverFillColor);
		else
			RestoreColors();

	}

	public void SetColors(Color borderColor, Color fillColor) {

		if (!Initialize())
			return;

		m_colorProperties.SetColor(BorderColorId, borderColor);
		m_colorProperties.SetColor(FillColorId, fillColor);
		m_renderer.SetPropertyBlock(m_colorProperties);

	}

	private void ApplyHoverPosition() {
		
		if (m_visual == null)
			return;

		m_visual.localPosition = m_originalVisualLocalPosition + Vector3.up * m_hoverOffset;

	}

	private void RestoreColors() {
		if (m_renderer != null && m_normalProperties != null)
			m_renderer.SetPropertyBlock(m_normalProperties.isEmpty ? null : m_normalProperties);
	}

	public void ResetVisuals() {

		m_isHovered = false;
		m_hoverOffset = 0f;
		
		if (m_visual != null)
			m_visual.localPosition = m_originalVisualLocalPosition;
		
		RestoreColors();

	}

	private void OnDisable() {
		ResetVisuals();
	}

	private void OnDestroy() {
		ResetVisuals();
	}

}
