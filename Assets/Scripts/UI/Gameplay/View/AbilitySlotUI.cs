using System;
using UnityEngine;
using UnityEngine.UIElements;

public class AbilitySlotUI : IDisposable {

	private readonly VisualElement m_root;
	private readonly Button m_button;
	private readonly Image m_icon;
	private readonly VisualElement m_cooldownOverlay;
	private readonly Label m_cooldownTimer;
	private readonly AbilityTooltipView m_tooltipView;

	private Action<AbilityInstance> m_onClicked;
	private bool m_isDisposed;
	private bool m_isHovered;
	private Vector2 m_pointerPanelPosition;

	private AbilityInstance m_abilityInstance;
	public AbilityDefinition AbilityDefinition => m_abilityInstance?.Definition;

	public AbilitySlotUI(VisualElement root, int index, AbilityTooltipView tooltipView = null) {

		if (root == null)
			throw new ArgumentNullException(nameof(root));
		
		if (index < 0)
			throw new ArgumentOutOfRangeException(nameof(index));

		m_root = root;
		m_tooltipView = tooltipView;

		m_button = m_root as Button ?? m_root.Q<Button>(
			"AbilitySlot"
		);

		if (m_button == null)
			throw new ArgumentException(
				"Ability slot must contain an AbilitySlot Button.", 
				nameof(root)
			);

		m_icon = m_button.Q<Image>(
			"AbilitySlotIcon"
		);

		if (m_icon == null)
			throw new ArgumentException(
				"Ability slot must contain an AbilitySlotIcon Image.", 
				nameof(root)
			);

		m_cooldownOverlay = m_button.Q<VisualElement>("AbilityCooldownOverlay");
		m_cooldownTimer = m_button.Q<Label>("AbilityCooldownTimer");

		if (m_cooldownOverlay == null || m_cooldownTimer == null)
			throw new ArgumentException("Ability slot must contain cooldown overlay and timer elements.", nameof(root));

		if (!ReferenceEquals(m_root, m_button))
			m_root.pickingMode = PickingMode.Ignore;

		m_button.pickingMode = PickingMode.Position;
		m_icon.pickingMode = PickingMode.Ignore;
		m_cooldownTimer.pickingMode = PickingMode.Ignore;
		
		m_button.clicked += HandleClicked;
		m_button.RegisterCallback<PointerEnterEvent>(HandlePointerEnter);
		m_button.RegisterCallback<PointerMoveEvent>(HandlePointerMove, CallbackOptions.IncludeDisabled);
		m_button.RegisterCallback<PointerLeaveEvent>(HandlePointerLeave);
		Bind(null, false, null);

	}

	public void SetSelected(bool isSelected) {
		m_button.EnableInClassList("ability-slot--selected", isSelected);
	}

	public void Bind(
		AbilityInstance ability,
		bool isEnabled,
		Action<AbilityInstance> onClicked
	) {

		if (m_isDisposed)
			return;

		SetSelected(false);
		AbilityDefinition definition = ability?.Definition;

		m_abilityInstance = ability;
		m_onClicked = ability != null ? onClicked : null;

		if (m_isHovered)
			m_tooltipView?.Show(m_button, m_abilityInstance, m_pointerPanelPosition);

		bool isOnCooldown = definition != null && !ability.IsReady;
		m_cooldownOverlay.style.display = isOnCooldown ? DisplayStyle.Flex : DisplayStyle.None;
		m_cooldownTimer.style.display = isOnCooldown ? DisplayStyle.Flex : DisplayStyle.None;
		m_cooldownTimer.text = isOnCooldown ? ability.CooldownRemaining.ToString() : string.Empty;

		if (definition == null) {
			m_icon.sprite = null;
			m_button.tooltip = string.Empty;
			m_button.SetEnabled(false);
			return;
		}

		string displayName = string.IsNullOrWhiteSpace(definition.AbilityID)
			? definition.name
			: definition.AbilityID;

		string tooltip = ability.IsReady
			? displayName
			: $"{displayName}\n({ability.CooldownRemaining})";

		m_icon.sprite = definition.Icon;
		m_button.tooltip = tooltip;
		m_button.SetEnabled(isEnabled);
	
	}

	private void HandlePointerEnter(PointerEnterEvent evt) {

		if (evt.pointerId != PointerId.mousePointerId)
			return;

		m_isHovered = true;
		m_pointerPanelPosition = (Vector2)evt.position;
		m_tooltipView?.Show(m_button, m_abilityInstance, m_pointerPanelPosition);

	}

	private void HandlePointerMove(PointerMoveEvent evt) {

		if (!m_isHovered || evt.pointerId != PointerId.mousePointerId)
			return;

		m_pointerPanelPosition = (Vector2)evt.position;
		m_tooltipView?.Move(m_button, m_pointerPanelPosition);

	}

	private void HandlePointerLeave(PointerLeaveEvent evt) {

		if (evt.pointerId != PointerId.mousePointerId)
			return;

		m_isHovered = false;
		m_tooltipView?.Hide(m_button);

	}

	private void HandleClicked() {
		
		if (!m_isDisposed && m_button.enabledInHierarchy)
			m_onClicked?.Invoke(m_abilityInstance);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_button.UnregisterCallback<PointerEnterEvent>(HandlePointerEnter);
		m_button.UnregisterCallback<PointerMoveEvent>(HandlePointerMove, CallbackOptions.IncludeDisabled);
		m_button.UnregisterCallback<PointerLeaveEvent>(HandlePointerLeave);
		m_isHovered = false;
		m_tooltipView?.Hide(m_button);

		Bind(null, false, null);
		
		m_button.clicked -= HandleClicked;
		
		m_onClicked = null;
		m_isDisposed = true;

	}

}
