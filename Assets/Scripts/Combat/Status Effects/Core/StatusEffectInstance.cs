using UnityEngine;

public sealed class StatusEffectInstance {

	public StatusEffectDefinition Definition { get; }
	public UnitStatusEffects Owner { get; }

	public int RemainingTurns { get; private set; }
	public int Stacks { get; private set; } = 1;
	
	public int LastAppliedPhase { get; private set; }

	private double m_nextExplorationTickAt;

	public StatusEffectInstance(
		StatusEffectDefinition definition, 
		UnitStatusEffects owner,
		int phase) {
		
		Definition = definition;
		Owner = owner;

		RemainingTurns = definition.DurationTurns;
		LastAppliedPhase = phase;
		ScheduleExplorationTick(Time.timeAsDouble);

	}

	public void Reapply(int phase) {

		switch(Definition.ReapplyMode) {
			
			case StatusEffectReapplyMode.StackAndRefresh:
				Stacks = (int)Mathf.Min(Definition.MaxStacks, (long)Stacks + 1);
				break;

			case StatusEffectReapplyMode.Refresh:
				Stacks = 1;
				break;

		}

		RemainingTurns = Definition.DurationTurns;
		LastAppliedPhase = phase;
		
		ScheduleExplorationTick(Time.timeAsDouble);

	}

	public bool AdvanceTurn(int currentOwnerPhase) {

		if (LastAppliedPhase == currentOwnerPhase)
			return false;

		return AdvanceDuration();

	}

	internal bool AdvanceDuration() {
		RemainingTurns--;
		return RemainingTurns <= 0;
	}

	internal bool IsExplorationTickDue(double currentTime) => 
		currentTime >= m_nextExplorationTickAt;

	internal void ScheduleExplorationTick(double currentTime) {
		m_nextExplorationTickAt = currentTime + Definition.ExplorationTickIntervalSeconds;
	}

	internal void ResumeExploration(double currentTime) {
		LastAppliedPhase = 0;
		ScheduleExplorationTick(currentTime);
	}

}
