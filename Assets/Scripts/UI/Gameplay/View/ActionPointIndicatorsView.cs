using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class ActionPointIndicatorsView {

	private const string AvailableClass = "action-point-item--available";
	private const string NeededClass = "action-point-item--needed";
	private const string UsedClass = "action-point-item--used";

	private readonly VisualTreeAsset m_indicatorTemplate;
	private readonly VisualElement m_container;
	private readonly List<VisualElement> m_items = new();

	public ActionPointIndicatorsView(
		VisualTreeAsset indicatorTemplate,
		VisualElement container) {

		if (indicatorTemplate == null)
			throw new ArgumentNullException(nameof(indicatorTemplate));

		m_indicatorTemplate = indicatorTemplate;
		m_container = container
			?? throw new ArgumentNullException(nameof(container));

		m_container.pickingMode = PickingMode.Ignore;
		Clear();

	}

	public void Bind(int current, int max, int previewCost = 0) {

		max = Mathf.Max(0, max);
		current = Mathf.Clamp(current, 0, max);
		previewCost = Mathf.Max(0, previewCost);

		EnsureItemCount(max);

		int neededCount = Mathf.Min(current, previewCost);
		int availableCount = current - neededCount;

		for (int i = 0; i < m_items.Count; i++) {

			bool available = i < availableCount;
			bool needed = i >= availableCount && i < current;
			bool used = i >= current;

			VisualElement item = m_items[i];

			item.EnableInClassList(AvailableClass, available);
			item.EnableInClassList(NeededClass, needed);
			item.EnableInClassList(UsedClass, used);
		
		}
	
	}

	public void Clear() {
		m_items.Clear();
		m_container.Clear();
		m_container.tooltip = null;
	}

	private void EnsureItemCount(int max) {

		if (m_items.Count == max)
			return;

		Clear();

		for (int i = 0; i < max; i++) {

			TemplateContainer instance = m_indicatorTemplate.Instantiate();

			instance.name = $"ActionPointItemInstance{i + 1}";
			instance.pickingMode = PickingMode.Ignore;
			instance.AddToClassList("action-point-item-instance");

			VisualElement item = instance.Q<VisualElement>(
				"ActionPointItem"
			);

			if (item == null)
				throw new InvalidOperationException();

			m_container.Add(instance);
			m_items.Add(item);

		}
	
	}

}
