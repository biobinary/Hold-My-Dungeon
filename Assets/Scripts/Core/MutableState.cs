public sealed class MutableState<T> : ObservableState<T> {

	public MutableState(T initialValue = default)
		: base(initialValue) { }

	public void Set(T value) {
		SetValue(value);
	}

}