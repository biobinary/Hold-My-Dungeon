using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

internal sealed class UpgradePanelView : IDisposable {

	private const int SlotCount = 3;

	public event Action<int> OptionSelected;

	private readonly VisualElement m_panel;
	private readonly (VisualElement Card, Label Description, Button Button)[] m_slots;
	private readonly Action[] m_buttonCallbacks = new Action[SlotCount];
	private readonly List<VisualElement> m_disabledHud = new();

	private IVisualElementScheduledItem m_focusRequest;
	private int m_visibleOptionCount;

	private UpgradePanelView(
		VisualElement panel,
		(VisualElement Card, Label Description, Button Button)[] slots) {

		m_panel = panel;
		m_slots = slots;

		for (int index = 0; index < m_slots.Length; index++) {
			
			int slotIndex = index;
			Action callback = () => {
				SelectOption(slotIndex);
			};
			
			m_buttonCallbacks[index] = callback;
			m_slots[index].Button.clicked += callback;
		
		}

	}

	public static bool TryCreate(VisualElement root, out UpgradePanelView view) {

		view = null;
		VisualElement panel = root.Q<VisualElement>("UpgradePanel");
		if (panel == null || panel.parent == null)
			return false;

		var slots = new (VisualElement, Label, Button)[SlotCount];
		
		for (int index = 0; index < slots.Length; index++) {
		
			int number = index + 1;
			
			VisualElement card = panel.Q<VisualElement>($"UpgradeOption{number}");
			Label description = card?.Q<Label>($"UpgradeDescription{number}");
			VisualElement buttonRoot = card?.Q<VisualElement>($"ChooseButton{number}");
			Button button = buttonRoot as Button ?? buttonRoot?.Q<Button>();

			if (card == null || description == null || button == null)
				return false;

			slots[index] = (card, description, button);

		}

		view = new UpgradePanelView(panel, slots);
		return true;

	}

	public void Show(IReadOnlyList<string> descriptions) {

		Hide();
		m_visibleOptionCount = Math.Min(descriptions.Count, m_slots.Length);
		if (m_visibleOptionCount == 0)
			return;

		for (int index = 0; index < m_slots.Length; index++) {
			
			var slot = m_slots[index];
			bool isVisible = index < m_visibleOptionCount;
		
			slot.Card.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
			if (isVisible)
				slot.Description.text = descriptions[index];

		}

		foreach (VisualElement sibling in m_panel.parent.Children()) {
			
			if (sibling == m_panel || !sibling.enabledSelf)
				continue;

			m_disabledHud.Add(sibling);
			sibling.SetEnabled(false);

		}

		m_panel.style.display = DisplayStyle.Flex;
		m_focusRequest = m_panel.schedule.Execute(m_slots[0].Button.Focus);

	}

	public void Hide() {

		m_visibleOptionCount = 0;
		m_focusRequest?.Pause();
		m_focusRequest = null;

		m_panel.style.display = DisplayStyle.None;
		foreach (VisualElement element in m_disabledHud)
			element.SetEnabled(true);
		
		m_disabledHud.Clear();

	}

	private void SelectOption(int index) {

		if (index < m_visibleOptionCount)
			OptionSelected?.Invoke(index);

	}

	public void Dispose() {

		Hide();
		
		for (int index = 0; index < m_slots.Length; index++)
			m_slots[index].Button.clicked -= m_buttonCallbacks[index];

	}

}
