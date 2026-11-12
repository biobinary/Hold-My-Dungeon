using UnityEngine;

public sealed class AreaRingIndicator : MonoBehaviour {

	private static readonly int RadiusId = Shader.PropertyToID("_Radius");
	private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
	private static readonly int FeatherId = Shader.PropertyToID("_Feather");
	private static readonly int GlowWidthId = Shader.PropertyToID("_Glow_Width");
	private static readonly int RingColorId = Shader.PropertyToID("_Ring_Color");
	private static readonly int FillColorId = Shader.PropertyToID("_Fill_Color");

	[Header("References")]
	[SerializeField] private GameObject m_visual;

	[Header("Settings")]
	[SerializeField, Min(0.01f)] private float m_baseMeshSize = 10.0f;

	private float m_outerPadding;
	private Transform m_visualTransform;
	private MeshRenderer m_meshRenderer;
	private MaterialPropertyBlock m_propertyBlock;
	private Color? m_targetColor;

	public float Radius { get; private set; }

	public void SetRadius(float radius) {
		TrySetRadius(radius);
	}

	internal bool TrySetRadius(float radius) {

		if (!IsValidRadius(radius) || !TryInitialize())
			return false;

		if (Radius == radius)
			return true;

		float halfExtent = radius + m_outerPadding;
		float scale = halfExtent / (m_baseMeshSize * 0.5f);
		if (!IsValidRadius(scale))
			return false;

		m_meshRenderer.GetPropertyBlock(m_propertyBlock);
		m_propertyBlock.SetFloat(RadiusId, radius);
		m_meshRenderer.SetPropertyBlock(m_propertyBlock);

		Vector3 localScale = m_visualTransform.localScale;
		localScale.x = scale;
		localScale.z = scale;
		m_visualTransform.localScale = localScale;

		Radius = radius;
		return true;

	}

	internal void SetTargetColor(Color? color) {
		
		if (System.Nullable.Equals(m_targetColor, color))
			return;

		Material material = m_meshRenderer.sharedMaterial;
		m_meshRenderer.GetPropertyBlock(m_propertyBlock);
		
		if (material.HasProperty(RingColorId))
			m_propertyBlock.SetColor(RingColorId, color ?? material.GetColor(RingColorId));
		
		if (material.HasProperty(FillColorId))
			m_propertyBlock.SetColor(FillColorId, color ?? material.GetColor(FillColorId));
		
		m_meshRenderer.SetPropertyBlock(m_propertyBlock);
		m_targetColor = color;

	}

	internal static bool IsValidRadius(float radius) {
		return radius > 0.0f && !float.IsInfinity(radius);
	}

	private bool TryInitialize() {

		if (!enabled)
			return false;

		if (m_propertyBlock != null)
			return true;

		if (m_visual == null || !m_visual.TryGetComponent(out m_meshRenderer)) {
			Debug.LogError("AreaRingIndicator: Missing visual or MeshRenderer.", this);
			enabled = false;
			return false;
		}

		Material material = m_meshRenderer.sharedMaterial;
		if (material == null || !material.HasProperty(RadiusId) || !IsValidRadius(m_baseMeshSize)) {
			Debug.LogError("AreaRingIndicator: A ring material and a positive mesh size are required.", this);
			enabled = false;
			return false;
		}

		float halfThickness = material.HasProperty(ThicknessId) ? material.GetFloat(ThicknessId) * 0.5f : 0.0f;
		float feather = material.HasProperty(FeatherId) ? material.GetFloat(FeatherId) : 0.0f;
		float glowWidth = material.HasProperty(GlowWidthId) ? material.GetFloat(GlowWidthId) : 0.0f;

		m_outerPadding = Mathf.Max(0.0f, halfThickness + Mathf.Max(feather, glowWidth));
		m_visualTransform = m_visual.transform;
		m_propertyBlock = new MaterialPropertyBlock();
		
		return true;

	}

}
