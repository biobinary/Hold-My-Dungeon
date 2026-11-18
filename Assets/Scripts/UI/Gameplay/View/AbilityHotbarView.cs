using System;
using UnityEngine.UIElements;

public class AbilityHotbarView : IDisposable {

	public event Action OnNextPageRequested;
	public event Action OnPreviousPageRequested;
	public event Action OnEndTurnRequested;

	private readonly Button m_nextButton;
	private readonly Button m_previousButton;
	private readonly Button m_endTurnButton;
	
	private readonly AbilitySlotUI[] m_abilitySlotUI;

	private bool m_isDisposed;

	public AbilityHotbarView(
		VisualElement slotContainer, 
		Button nextButton,
		Button previousButton,
		Button endTurnButton,
		AbilityTooltipView tooltipView = null
	) {

		if (slotContainer == null)
			throw new ArgumentNullException(nameof(slotContainer));
		
		if (nextButton == null)
			throw new ArgumentNullException(nameof(nextButton));
		
		if (previousButton == null)
			throw new ArgumentNullException(nameof(previousButton));

		if (endTurnButton == null)
			throw new ArgumentNullException(nameof(endTurnButton));

		m_nextButton = nextButton;
		m_previousButton = previousButton;
		m_endTurnButton = endTurnButton;

		slotContainer.pickingMode = PickingMode.Ignore;
		m_abilitySlotUI = new AbilitySlotUI[slotContainer.childCount];

		try {

			for (int i = 0; i < m_abilitySlotUI.Length; i++) {

				AbilitySlotUI slotUI = new AbilitySlotUI(slotContainer[i], i, tooltipView);
				m_abilitySlotUI[i] = slotUI;

			}

			m_nextButton.clicked += OnNextButtonClicked;
			m_previousButton.clicked += OnPreviousButtonClicked;
			m_endTurnButton.clicked += OnEndTurnButtonClicked;
			
			SetPageNavigation(false, false);
			SetEndTurnEnabled(false);

		} catch {
			Dispose();
			throw;

		}

	}

	public int SlotCount() =>
		m_abilitySlotUI.Length;

	public void BindSlot(
		int slotIndex,
		AbilityInstance ability,
		bool isEnabled,
		Action<AbilityInstance> onClicked
	) {
		
		if (m_isDisposed)
			return;

		if (slotIndex < 0 || slotIndex >= m_abilitySlotUI.Length)
			throw new ArgumentOutOfRangeException(nameof(slotIndex));

		m_abilitySlotUI[slotIndex].Bind(
			ability,
			isEnabled,
			onClicked
		);

	}

	public void ClearSlot(int slotIndex) {
		BindSlot(slotIndex, null, false, null);
	}

	public void SetSelectedAbilitySlot(AbilityDefinition abilityDefinition) {
		
		foreach (AbilitySlotUI slotUI in m_abilitySlotUI) {
			
			bool isSelected = (
				abilityDefinition != null && 
				slotUI.AbilityDefinition == abilityDefinition
			);
			
			slotUI.SetSelected(isSelected);

		}

	}

	public void SetPageNavigation(bool hasPreviousPage, bool hasNextPage) {

		if (m_isDisposed)
			return;

		m_previousButton.SetEnabled(hasPreviousPage);
		m_nextButton.SetEnabled(hasNextPage);

	}

	public void SetEndTurnEnabled(bool isEnable) {

		if(m_isDisposed) 
			return;

		m_endTurnButton.SetEnabled(isEnable);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		for (int i = 0; i < m_abilitySlotUI.Length; i++) {
			m_abilitySlotUI[i]?.Dispose();
		}

		m_nextButton.clicked -= OnNextButtonClicked;
		m_previousButton.clicked -= OnPreviousButtonClicked;
		m_endTurnButton.clicked -= OnEndTurnButtonClicked;
		
		m_previousButton.SetEnabled(false);
		m_nextButton.SetEnabled(false);
		m_endTurnButton.SetEnabled(false);
		
		OnNextPageRequested = null;
		OnPreviousPageRequested = null;
		OnEndTurnRequested = null;
		
	}

	private void OnNextButtonClicked() {
		if (!m_isDisposed && m_nextButton.enabledInHierarchy)
			OnNextPageRequested?.Invoke();
	}

	private void OnPreviousButtonClicked() {
		if (!m_isDisposed && m_previousButton.enabledInHierarchy)
			OnPreviousPageRequested?.Invoke();
	}

	private void OnEndTurnButtonClicked() {
		if (!m_isDisposed && m_endTurnButton.enabledInHierarchy)
			OnEndTurnRequested?.Invoke();
	}

}
