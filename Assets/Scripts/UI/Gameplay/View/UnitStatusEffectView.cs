using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UnitStatusEffectView : IDisposable {

	public event Action OnCloseRequested;

	private readonly VisualElement m_statusEffectsPanel;
	private readonly ScrollView m_scrollView;
	private readonly VisualElement m_emptyPanel;
	private readonly Button m_closeButton;
	private readonly VisualTreeAsset m_rowTemplate;
	private readonly List<StatusEffectRow> m_rows = new();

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
		
		m_scrollView = scrollView ?? 
			throw new ArgumentNullException(nameof(scrollView));
		
		m_emptyPanel = emptyPanel ?? 
			throw new ArgumentNullException(nameof(emptyPanel));
		
		m_closeButton = closeButton ?? 
			throw new ArgumentNullException(nameof(closeButton));
		
		m_rowTemplate = rowTemplate;

		m_closeButton.clicked += OnCloseClicked;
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

	public void Show() {
		m_statusEffectsPanel.style.display = DisplayStyle.Flex;
		m_scrollView.scrollOffset = Vector2.zero;
	}

	public void Hide() {
		m_statusEffectsPanel.style.display = DisplayStyle.None;
	}

	private void OnCloseClicked() {
		OnCloseRequested?.Invoke();
	}

	public void Dispose() {
		m_closeButton.clicked -= OnCloseClicked;
		Bind(null);
		Hide();
	}

}
