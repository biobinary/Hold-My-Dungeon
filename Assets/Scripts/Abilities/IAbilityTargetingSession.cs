using UnityEngine;

public interface IAbilityTargetingSession {

	public event System.Action<AbilityTarget> OnComplete;
	public event System.Action OnCancel;

	public void OnEnter();
	public void Tick(WorldTarget target);
	public void Next(WorldTarget target);
	public void Back();
	public void OnExit();

}
