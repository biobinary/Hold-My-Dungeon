public interface IInteractionMode {

	int ExpectedActionPointCost { get; }

	public void OnEnter();
    public void Tick(WorldTarget target);
    public void OnLeftClicked(WorldTarget target);
    public void OnRightClicked();
    public void OnExit();

}
