using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UnitStatusEffectView : IDisposable {

	public event Action OnCloseRequested;

	private const int LeftMouseButton = 0;
	private const int LeftMouseButtonMask = 1 << LeftMouseButton;

	private readonly VisualElement m_statusEffectsPanel;
	private readonly VisualElement m_viewport;
	private readonly Label m_header;
	private readonly ScrollView m_scrollView;
	private readonly VisualElement m_emptyPanel;
	private readonly Button m_closeButton;
	private readonly VisualTreeAsset m_rowTemplate;
	private readonly List<StatusEffectRow> m_rows = new();

	private Vector2 m_position;
	private Vector2 m_maxPosition;
	private Vector2 m_dragOffset;
	private bool m_isOpen;
	private bool m_centerOnLayout;
	private bool m_isDragging;

	public UnitStatusEffectView(
		VisualElement statusEffectsPanel,
		ScrollView scrollView,
		VisualElement emptyPanel,
		Button closeButton,
		VisualTreeAsset rowTemplate) {

		if (rowTemplate == null)
			throw new ArgumentNullException(nameof(rowTemplate));

		m_statusEffectsPanel = statusEffectsPanel ?? 
			throw new ArgumentNullException(nameof(statusEffectsPanel));

		m_viewport = m_statusEffectsPanel.parent ??
			throw new ArgumentException("Status effect panel must have a HUD parent.", nameof(statusEffectsPanel));

		m_header = m_statusEffectsPanel.Q<Label>("Title") ??
			throw new ArgumentException("Status effect panel must contain a Title label.", nameof(statusEffectsPanel));
		
		m_scrollView = scrollView ?? 
			throw new ArgumentNullException(nameof(scrollView));
		
		m_emptyPanel = emptyPanel ?? 
			throw new ArgumentNullException(nameof(emptyPanel));
		
		m_closeButton = closeButton ?? 
			throw new ArgumentNullException(nameof(closeButton));
		
		m_rowTemplate = rowTemplate;

		m_closeButton.clicked += OnCloseClicked;
		
		m_header.pickingMode = PickingMode.Position;
		m_header.RegisterCallback<PointerDownEvent>(OnPointerDown);
		m_header.RegisterCallback<PointerMoveEvent>(OnPointerMove);
		m_header.RegisterCallback<PointerUpEvent>(OnPointerUp);
		m_header.RegisterCallback<PointerCancelEvent>(OnPointerCancel);
		m_header.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
		
		m_statusEffectsPanel.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
		m_viewport.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
		
		Hide();

	}

	public void Bind(IReadOnlyList<StatusEffectInstance> effects) {
		
		int rowIndex = 0;
		int effectCount = effects?.Count ?? 0;
		
		for (int i = 0; i < effectCount; i++) {
		
			StatusEffectInstance effect = effects[i];
			if (effect?.Definition == null)
				continue;

			if (rowIndex == m_rows.Count) {
				StatusEffectRow row = new(m_rowTemplate.Instantiate());
				m_scrollView.contentContainer.Add(row.Root);
				m_rows.Add(row);
			}
			
			m_rows[rowIndex].Bind(effect);
			rowIndex++;
		
		}

		for (int i = m_rows.Count - 1; i >= rowIndex; i--) {
			m_rows[i].Root.RemoveFromHierarchy();
			m_rows.RemoveAt(i);
		}

		bool hasEffects = rowIndex > 0;
	
		m_scrollView.style.display = hasEffects ? DisplayStyle.Flex : DisplayStyle.None;
		m_emptyPanel.style.display = hasEffects ? DisplayStyle.None : DisplayStyle.Flex;
	
	}

	public void Show(bool resetPosition) {
		
		m_scrollView.scrollOffset = Vector2.zero;
		if (m_isOpen && !resetPosition)
			return;

		EndDrag();
		
		m_isOpen = true;
		m_centerOnLayout = true;
		m_statusEffectsPanel.style.visibility = Visibility.Hidden;
		m_statusEffectsPanel.style.display = DisplayStyle.Flex;
		
		UpdatePanelBounds();

	}

	public void Hide() {
		m_isOpen = false;
		EndDrag();
		m_statusEffectsPanel.style.display = DisplayStyle.None;
	}

	private void OnGeometryChanged(GeometryChangedEvent evt) {
		UpdatePanelBounds();
	}

	private void UpdatePanelBounds() {
		
		if (!m_isOpen)
			return;

		Vector2 viewportSize = m_viewport.layout.size;
		Vector2 panelSize = m_statusEffectsPanel.layout.size;
		
		if (!(viewportSize.x > 0f && viewportSize.y > 0f))
			return;
		
		if (!(panelSize.x > 0f && panelSize.y > 0f))
			return;

		float fitScale = Mathf.Min(viewportSize.x / panelSize.x, viewportSize.y / panelSize.y);
		float scale = Mathf.Min(1f, fitScale);
		
		m_statusEffectsPanel.style.scale = new Scale(Vector2.one * scale);
		m_maxPosition = Vector2.Max(Vector2.zero, viewportSize - panelSize * scale);

		Vector2 centerOffset = new(
			0.0f,
			viewportSize.y * -0.10f
		);

		SetPanelPosition(
			m_centerOnLayout ? m_maxPosition * 0.5f + centerOffset : m_position
		);

		if (m_centerOnLayout) {
			m_centerOnLayout = false;
			m_statusEffectsPanel.style.visibility = Visibility.Visible;
		}

	}

	private void SetPanelPosition(Vector2 position) {
		
		m_position = new Vector2(
			Mathf.Clamp(position.x, 0f, m_maxPosition.x),
			Mathf.Clamp(position.y, 0f, m_maxPosition.y)
		);
		
		Vector2 translation = m_position - m_statusEffectsPanel.layout.position;
		
		m_statusEffectsPanel.style.translate = new Translate(
			new Length(translation.x, LengthUnit.Pixel),
			new Length(translation.y, LengthUnit.Pixel)
		);

	}

	private void OnPointerDown(PointerDownEvent evt) {
		
		if (!m_isOpen || m_centerOnLayout || m_isDragging)
			return;
		
		if (evt.pointerId != PointerId.mousePointerId || evt.button != LeftMouseButton)
			return;

		m_dragOffset = m_viewport.WorldToLocal((Vector2)evt.position) - m_position;
		m_isDragging = true;
		m_header.CapturePointer(evt.pointerId);
		
		evt.StopPropagation();

	}

	private void OnPointerMove(PointerMoveEvent evt) {
		
		if (!m_isDragging || evt.pointerId != PointerId.mousePointerId)
			return;
		
		if ((evt.pressedButtons & LeftMouseButtonMask) == 0) {
			EndDrag();
			return;
		}

		Vector2 pointerPosition = m_viewport.WorldToLocal((Vector2)evt.position);
		SetPanelPosition(pointerPosition - m_dragOffset);
		evt.StopPropagation();

	}

	private void OnPointerUp(PointerUpEvent evt) {
		
		if (!m_isDragging || evt.pointerId != PointerId.mousePointerId)
			return;
		
		if (evt.button != LeftMouseButton)
			return;

		EndDrag();
		evt.StopPropagation();

	}

	private void OnPointerCancel(PointerCancelEvent evt) {
		if (evt.pointerId == PointerId.mousePointerId)
			EndDrag();
	}

	private void OnPointerCaptureOut(PointerCaptureOutEvent evt) {
		if (evt.pointerId == PointerId.mousePointerId)
			m_isDragging = false;
	}

	private void EndDrag() {
		
		if (!m_isDragging)
			return;

		m_isDragging = false;
		if (m_header.HasPointerCapture(PointerId.mousePointerId))
			m_header.ReleasePointer(PointerId.mousePointerId);
	
	}

	private void OnCloseClicked() {
		OnCloseRequested?.Invoke();
	}

	public void Dispose() {
		
		Hide();
		
		m_closeButton.clicked -= OnCloseClicked;
		
		m_header.UnregisterCallback<PointerDownEvent>(OnPointerDown);
		m_header.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
		m_header.UnregisterCallback<PointerUpEvent>(OnPointerUp);
		m_header.UnregisterCallback<PointerCancelEvent>(OnPointerCancel);
		m_header.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
		
		m_statusEffectsPanel.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
		m_viewport.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
	
		Bind(null);
	
	}

}
