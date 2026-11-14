using System.Collections;

public interface IUnitAction {

    Unit Actor { get; }
    int APCost { get; }

    bool TryPrepare();
	IEnumerator Execute();

}
