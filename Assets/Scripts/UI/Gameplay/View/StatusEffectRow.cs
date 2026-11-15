using System;
using UnityEngine.UIElements;

public class StatusEffectRow {

	public VisualElement Root { get; }

	private readonly Label m_effectName;
	private readonly Label m_effectDescription;
	private readonly Label m_stackValue;
	private readonly Label m_turnValue;

	public StatusEffectRow(VisualElement root) {
		
		Root = root ?? throw new ArgumentNullException(nameof(root));
		
		m_effectName = Root.Q<Label>(
			"EffectName"
		);
		
		m_effectDescription = Root.Q<Label>(
			"EffectDescription"
		);
		
		m_stackValue = Root.Q<Label>(
			"StackValue"
		);
		
		m_turnValue = Root.Q<Label>(
			"TurnValue"
		);

		if (m_effectName == null || m_effectDescription == null)
			throw new ArgumentException("Status effect row must contain EffectName and EffectDescription labels.", nameof(root));
		
		if (m_stackValue == null || m_turnValue == null)
			throw new ArgumentException("Status effect row must contain StackValue and TurnValue labels.", nameof(root));

		Root.pickingMode = PickingMode.Ignore;
		Root.style.flexShrink = 0;

	}

	public void Bind(StatusEffectInstance effect) {
		StatusEffectDefinition definition = effect.Definition;
		m_effectName.text = definition.DisplayName;
		m_effectDescription.text = definition.Description;
		m_stackValue.text = effect.Stacks.ToString();
		m_turnValue.text = effect.RemainingTurns.ToString();
	}

}
