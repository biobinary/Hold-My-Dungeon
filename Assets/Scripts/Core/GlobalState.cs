using Sisus.Init;

[Service]
public class GlobalState {

	public MutableState<int> CurrentWave { get; }
		= new(0);

	public EnemySpawnCountdown EnemySpawnCountdown { get; }
		= new();

}
