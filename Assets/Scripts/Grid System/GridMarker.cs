using UnityEngine;
using DG.Tweening;

public class GridMarker : MonoBehaviour {

	[Header("References")]
	[SerializeField] private GameObject m_markerVisual;

	[Header("Hover")]
	[Tooltip("Additional height above the visual's original local position, in local units.")]
	[SerializeField, Min(0f)] private float m_hoverHeight = 0.3f;
	[SerializeField, Min(0f)] private float m_hoverDuration = 0.15f;
	[SerializeField] private Color m_hoverBorderColor = new(0f, 0.27058825f, 1f, 1f);
	[SerializeField] private Color m_hoverFillColor = new(0.3529412f, 0.5294118f, 1f, 1f);

	private static readonly int BorderColorId = Shader.PropertyToID("_BorderColor");
	private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

	private bool m_initialized;

	private Renderer m_renderer;
	private MaterialPropertyBlock m_normalProperties;
	private MaterialPropertyBlock m_hoverProperties;
	private Transform m_visual;
	private Vector3 m_originalVisualLocalPosition;
	private float m_hoverOffset;

	private bool m_isHovered;
	
	private Tween m_hoverTween;

	private Vector2Int m_gridPosition = default;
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
		m_hoverProperties = new MaterialPropertyBlock();
		
		m_renderer.GetPropertyBlock(m_normalProperties);
		m_renderer.GetPropertyBlock(m_hoverProperties);
		
		return true;
	
	}

	public void Setup(Vector2Int gridPosition, Vector3 worldPosition, float scale) {
		
		if (!Initialize())
			return;

		if (m_gridPosition != gridPosition)
			ResetVisuals();

		m_gridPosition = gridPosition;
		transform.position = worldPosition;
		transform.localScale = Vector3.one * scale;
		
		ApplyHoverPosition();

	}

	public void SetHovered(bool hovered) {
		
		if (!Initialize() || !isActiveAndEnabled || m_isHovered == hovered)
			return;

		m_isHovered = hovered;
		
		if (hovered) {
			m_hoverProperties.SetColor(BorderColorId, m_hoverBorderColor);
			m_hoverProperties.SetColor(FillColorId, m_hoverFillColor);
			m_renderer.SetPropertyBlock(m_hoverProperties);
		
		} else {
			RestoreColors();
		
		}

		m_hoverTween?.Kill();

		float targetOffset = hovered ? Mathf.Max(0f, m_hoverHeight) : 0f;
		
		if (m_hoverDuration <= 0f || Mathf.Approximately(m_hoverOffset, targetOffset)) {
			SetHoverOffset(targetOffset);
			return;
		}

		m_hoverTween = DOTween.To(() => m_hoverOffset, SetHoverOffset, targetOffset, m_hoverDuration)
			.SetEase(Ease.OutCubic)
			.OnKill(() => m_hoverTween = null);

	}

	private void SetHoverOffset(float offset) {
		m_hoverOffset = offset;
		ApplyHoverPosition();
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
		
		m_hoverTween?.Kill();
		m_hoverTween = null;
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
