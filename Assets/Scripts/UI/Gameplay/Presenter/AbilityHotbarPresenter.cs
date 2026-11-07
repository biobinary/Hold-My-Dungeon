using System;
using System.Collections.Generic;
using UnityEngine;

public class AbilityHotbarPresenter : IDisposable {

	public event Action<AbilityInstance> OnAbilitySelected;

	private readonly UnitSelectionController m_selectionController;
	private readonly PlayerInteractionController m_interactionController;
	private readonly ActionExecutor m_executor;
	private readonly CombatManager m_combatManager;
	private readonly AbilityHotbarView m_view;

	private UnitAbilitySet m_currentAbilitySet = null;
	private Unit m_currentUnit = null;
	private AbilityDefinition m_selectedAbility;
	private IReadOnlyList<AbilityInstance> m_abilities = Array.Empty<AbilityInstance>();

	private int m_currentPage = 0;
	private bool m_isDisposed;

	private int AbilityCount =>
		m_currentUnit != null ? m_abilities.Count : 0;

	private int PageCount =>
		AbilityCount > 0 && m_view.SlotCount() > 0
			? (AbilityCount - 1) / m_view.SlotCount() + 1
			: 0;

	private bool CanTakeAction =>
		m_currentUnit != null &&
		m_currentUnit.isActiveAndEnabled &&
		m_currentUnit.UnitFaction == UnitFaction.Player &&
		!m_executor.IsExecuting &&
		m_combatManager.CanAct(m_currentUnit);

	public AbilityHotbarPresenter(
		UnitSelectionController unitSelectionController,
		PlayerInteractionController interactionController,
		ActionExecutor executor,
		CombatManager combatManager,
		AbilityHotbarView view
	) {
		
		if (unitSelectionController == null)
			throw new ArgumentNullException(nameof(unitSelectionController));
		
		if(interactionController == null)
			throw new ArgumentNullException(nameof(interactionController));

		if(executor == null)
			throw new ArgumentNullException(nameof(executor));

		if(combatManager == null)
			throw new ArgumentNullException(nameof(combatManager));

		if (view == null)
			throw new ArgumentNullException(nameof(view));

		m_selectionController = unitSelectionController;
		m_interactionController = interactionController;
		m_executor = executor;
		m_combatManager = combatManager;
		m_view = view;

		m_selectionController.OnSelectionChanged += OnUnitSelectionChanged;
		m_interactionController.OnActiveAbilityChanged += SetSelectedAbility;
		m_executor.OnBusyChanged += Refresh;
		m_combatManager.CombatStarted += Refresh;
		m_combatManager.CombatEnded += Refresh;
		m_combatManager.TurnChanged += Refresh;
		m_combatManager.UnitTurnEnded += OnUnitTurnEnded;

		m_view.OnNextPageRequested += OnNextPageRequested;
		m_view.OnPreviousPageRequested += OnPreviousPageRequested;
		m_view.OnEndTurnRequested += OnEndTurnRequested;

		OnUnitSelectionChanged(null, m_selectionController.SelectedUnit);

	}

	public void SetSelectedAbility(AbilityDefinition abilityDefinition) {

		if (m_isDisposed || m_selectedAbility == abilityDefinition)
			return;

		m_selectedAbility = abilityDefinition;
		m_view.SetSelectedAbilitySlot(abilityDefinition);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;
		
		m_selectionController.OnSelectionChanged -= OnUnitSelectionChanged;
		m_interactionController.OnActiveAbilityChanged -= SetSelectedAbility;
		m_executor.OnBusyChanged -= Refresh;
		m_combatManager.CombatStarted -= Refresh;
		m_combatManager.CombatEnded -= Refresh;
		m_combatManager.TurnChanged -= Refresh;
		m_combatManager.UnitTurnEnded -= OnUnitTurnEnded;

		m_view.OnNextPageRequested -= OnNextPageRequested;
		m_view.OnPreviousPageRequested -= OnPreviousPageRequested;
		m_view.OnEndTurnRequested -= OnEndTurnRequested;
		
		DetachAbilitySet();
		
		m_currentUnit = null;
		OnAbilitySelected = null;
		
		m_view.Dispose();

	}

	private void OnUnitSelectionChanged(Unit prev, Unit current) {

		if (m_isDisposed)
			return;

		DetachAbilitySet();
		
		m_currentUnit = current;
		m_selectedAbility = null;
		m_currentPage = 0;
		m_currentAbilitySet = current != null ? current.UnitAbilitySet : null;

		if (m_currentAbilitySet != null)
			m_currentAbilitySet.OnAbilitiesChanged += OnAbilitiesChanged;

		OnAbilitiesChanged();

	}

	private void DetachAbilitySet() {

		if (m_currentAbilitySet != null)
			m_currentAbilitySet.OnAbilitiesChanged -= OnAbilitiesChanged;

		UnsubscribeFromAbilities();
		m_currentAbilitySet = null;
		m_abilities = Array.Empty<AbilityInstance>();

	}

	private void UnsubscribeFromAbilities() {

		foreach (AbilityInstance ability in m_abilities) {
			if (ability != null)
				ability.OnCooldownChanged -= Refresh;
		}

	}

	private void OnAbilitiesChanged() {

		if (m_isDisposed)
			return;

		UnsubscribeFromAbilities();
		
		m_abilities = m_currentAbilitySet != null
			? m_currentAbilitySet.Abilities
			: Array.Empty<AbilityInstance>();

		foreach (AbilityInstance ability in m_abilities) {
			if (ability != null)
				ability.OnCooldownChanged += Refresh;
		}

		Refresh();

	}

	private void OnNextPageRequested() {

		if (m_isDisposed || m_currentPage >= PageCount - 1)
			return;

		m_currentPage++;
		Refresh();

	}

	private void OnPreviousPageRequested() {

		if (m_isDisposed || m_currentPage <= 0)
			return;

		m_currentPage--;
		Refresh();

	}

	private void OnEndTurnRequested() {

		if (m_isDisposed || !m_combatManager.IsInCombat || !CanTakeAction)
			return;

		Unit unit = m_currentUnit;
		m_combatManager.EndTurnUnit(unit);
		
		Refresh();

	}

	private void OnUnitTurnEnded(Unit unit) {
		
		if (unit == m_currentUnit)
			Refresh();

	}

	private void OnSlotClicked(AbilityInstance abilityInstance) {

		if (m_isDisposed || !CanTakeAction)
			return;

		if(abilityInstance == null ||
			!abilityInstance.IsReady ||
			abilityInstance.Definition == null ||
			abilityInstance.Definition.TargetingStrategy == null) 
			return;

		OnAbilitySelected?.Invoke(abilityInstance);

	}

	private void Refresh() {

		if (m_isDisposed)
			return;

		int slotCount = m_view.SlotCount();

		m_currentPage = Mathf.Clamp(
			m_currentPage, 0,
			Mathf.Max(0, PageCount - 1)
		);

		int startIndex = m_currentPage * slotCount;
		bool canTakeAction = CanTakeAction;

		for (int i = 0; i < slotCount; i++) {

			int abilityIndex = startIndex + i;
			
			AbilityInstance ability = abilityIndex < AbilityCount ?  m_abilities[abilityIndex] : null;
			AbilityDefinition definition = ability?.Definition;

			if (definition == null) {
				m_view.ClearSlot(i);
				continue;
			}

			bool isAbilityReady = (
				canTakeAction && 
				ability.IsReady && 
				definition.TargetingStrategy != null
			);

			m_view.BindSlot(
				i, 
				ability,
				isAbilityReady,
				OnSlotClicked
			);

		}

		m_view.SetPageNavigation(m_currentPage > 0, m_currentPage + 1 < PageCount);
		m_view.SetSelectedAbilitySlot(m_selectedAbility);

		bool enabledEndTurnButton = m_combatManager.IsInCombat && canTakeAction;
		m_view.SetEndTurnEnabled(enabledEndTurnButton);

	}

}
