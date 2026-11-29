using UnityEngine;

public enum StatusEffectReapplyMode {
	Refresh,
	StackAndRefresh,
	Ignore
}

public abstract class StatusEffectDefinition : ScriptableObject {

	private const float MinExplorationTickIntervalSeconds = 0.01f;
	private const float DefaultExplorationTickIntervalSeconds = 5f;

	[Header("General Info")]
	[SerializeField] private string m_displayName;
	[SerializeField, TextArea(1, 3)] private string m_descriptions;

	[Header("Duration")]
	[SerializeField, Min(1)] private int m_durationTurns = 2;
	[SerializeField, Min(MinExplorationTickIntervalSeconds)]
	private float m_explorationTickIntervalSeconds = DefaultExplorationTickIntervalSeconds;

	[Header("Stackings")]
	[SerializeField, Min(1)] private int m_maxStacks = 3;
	[SerializeField] private StatusEffectReapplyMode m_reapplyMode = 
		StatusEffectReapplyMode.Refresh;

	public string DisplayName => m_displayName;
	public string Description => m_descriptions;

	public int DurationTurns => m_durationTurns;
	public float ExplorationTickIntervalSeconds {
		get {
			float interval = m_explorationTickIntervalSeconds;
			if (interval >= MinExplorationTickIntervalSeconds && !float.IsInfinity(interval))
				return interval;

			return DefaultExplorationTickIntervalSeconds;
		}
	}
	
	public int MaxStacks => Mathf.Max(1, m_maxStacks);
	public StatusEffectReapplyMode ReapplyMode => m_reapplyMode;
	public virtual bool IsCombatOnly => false;

	public virtual bool CanApplyTo(Unit target) => true;

	public virtual void OnApplied(StatusEffectInstance effect) { }

	public virtual void OnReapplied(StatusEffectInstance effect) { }

	public virtual void OnTurnStart(StatusEffectInstance effect) { }

	public virtual void OnExpired(StatusEffectInstance effect) { }

	public virtual bool BlocksApplication(
		StatusEffectInstance effect,
		StatusEffectDefinition incoming) {
		return false;
	}

	public virtual void ModifyOutgoingDamage(
		StatusEffectInstance effect,
		DamageContext context) {
	}

	public virtual void ModifyIncomingDamage(
		StatusEffectInstance effect,
		DamageContext context) {
	}

	public virtual float ModifyDistancePerAP(
		StatusEffectInstance effect, 
		float currentDistancePerAP) { 

		return currentDistancePerAP;

	}

	public virtual void RedirectIncomingDamage(
		StatusEffectInstance effect, DamageContext context) {
	}

}
