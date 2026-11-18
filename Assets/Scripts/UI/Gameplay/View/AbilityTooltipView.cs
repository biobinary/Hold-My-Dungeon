using UnityEngine;
using UnityEngine.UIElements;

public sealed class AbilityTooltipView {

	private const string VisibleClass = "ability-tooltip-instance--visible";
	private const string PositionedClass = "ability-tooltip-instance--positioned";
	private const float CursorOffset = 16f;
	private const float ScreenMargin = 8f;

	private readonly VisualElement m_root;
	private readonly VisualElement m_hudRoot;
	private readonly Label m_title;
	private readonly Label m_description;
	private readonly Label m_apCost;
	private readonly Label m_cooldown;

	private VisualElement m_hoveredSlot;
	private Vector2 m_pointerPanelPosition;

	private AbilityTooltipView(
		VisualElement root,
		Label title,
		Label description,
		Label apCost,
		Label cooldown
	) {

		m_root = root;
		m_hudRoot = root.parent;
		m_title = title;
		m_description = description;
		m_apCost = apCost;
		m_cooldown = cooldown;

	}

	public static bool TryCreate(VisualElement root, out AbilityTooltipView tooltipView) {

		tooltipView = null;

		if (root == null || root.parent == null)
			return false;

		Label title = root.Q<Label>("AbilityTooltipTitle");
		Label description = root.Q<Label>("AbilityTooltipDescription");
		Label apCost = root.Q<Label>("ActionPointCostValue");
		Label cooldown = root.Q<Label>("CooldownValue");

		if (title == null || description == null || apCost == null || cooldown == null)
			return false;

		tooltipView = new AbilityTooltipView(root, title, description, apCost, cooldown);
		return true;

	}

	public void Show(VisualElement slot, AbilityInstance ability, Vector2 pointerPanelPosition) {

		AbilityDefinition definition = ability?.Definition;
		if (definition == null) {
			Hide(slot);
			return;
		}

		m_title.text = string.IsNullOrWhiteSpace(definition.AbilityID)
			? definition.name
			: definition.AbilityID;
		m_description.text = definition.AbilityDescription ?? string.Empty;
		m_apCost.text = definition.APCost.ToString();
		m_cooldown.text = definition.Cooldown.ToString();

		if (m_hoveredSlot == null) {
			m_root.RegisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
			m_hudRoot.RegisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
			m_root.AddToClassList(VisibleClass);
		}

		m_hoveredSlot = slot;
		Move(slot, pointerPanelPosition);

	}

	public void Move(VisualElement slot, Vector2 pointerPanelPosition) {

		if (m_hoveredSlot != slot)
			return;

		m_pointerPanelPosition = pointerPanelPosition;
		UpdatePosition();

	}

	public void Hide(VisualElement slot) {

		if (m_hoveredSlot != slot)
			return;

		m_hoveredSlot = null;
		m_root.UnregisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
		m_hudRoot.UnregisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
		m_root.RemoveFromClassList(PositionedClass);
		m_root.RemoveFromClassList(VisibleClass);

	}

	private void HandleGeometryChanged(GeometryChangedEvent evt) {
		UpdatePosition();
	}

	private void UpdatePosition() {

		if (m_hoveredSlot == null || m_root.panel == null)
			return;

		Rect viewport = m_hudRoot.WorldToLocal(m_root.panel.visualTree.worldBound);
		Vector2 cardSize = m_root.layout.size;
		bool hasViewportSize = viewport.width > 0f && viewport.height > 0f;
		bool hasCardSize = cardSize.x > 0f && cardSize.y > 0f;

		if (!hasViewportSize || !hasCardSize) {
			m_root.RemoveFromClassList(PositionedClass);
			return;
		}

		float horizontalMargin = Mathf.Min(ScreenMargin, viewport.width * 0.25f);
		float verticalMargin = Mathf.Min(ScreenMargin, viewport.height * 0.25f);
		float left = viewport.xMin + horizontalMargin;
		float right = viewport.xMax - horizontalMargin;
		float top = viewport.yMin + verticalMargin;
		float bottom = viewport.yMax - verticalMargin;

		float widthScale = (right - left) / cardSize.x;
		float heightScale = (bottom - top) / cardSize.y;
		float scale = Mathf.Min(1f, Mathf.Min(widthScale, heightScale));
		Vector2 scaledSize = cardSize * scale;

		Vector2 pointer = m_hudRoot.WorldToLocal(m_pointerPanelPosition);
		Vector2 position = new Vector2(
			FitAxis(pointer.x, scaledSize.x, left, right),
			FitAxis(pointer.y, scaledSize.y, top, bottom)
		);

		Vector2 translation = position - m_root.layout.position;
		m_root.style.translate = new Translate(
			new Length(translation.x, LengthUnit.Pixel),
			new Length(translation.y, LengthUnit.Pixel)
		);
		m_root.style.scale = new Scale(new Vector2(scale, scale));
		m_root.AddToClassList(PositionedClass);

	}

	private static float FitAxis(float pointer, float size, float minimum, float maximum) {

		float position = pointer + CursorOffset;
		if (position + size > maximum)
			position = pointer - CursorOffset - size;

		return Mathf.Clamp(position, minimum, Mathf.Max(minimum, maximum - size));

	}

}
