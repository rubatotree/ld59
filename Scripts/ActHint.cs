using Godot;

public partial class ActHint : Node2D
{
	private CanvasItem _keyboard;
	private CanvasItem _joycon;
	private bool _hasLastState = false;
	private bool _lastShowJoycon = false;

	public override void _Ready()
	{
		_keyboard = GetNodeOrNull<CanvasItem>("Keyboard");
		_joycon = GetNodeOrNull<CanvasItem>("Joycon");
		UpdateHintVisibility(force: true);
	}

	public override void _Process(double delta)
	{
		UpdateHintVisibility();
	}

	private void UpdateHintVisibility(bool force = false)
	{
		bool showJoycon = GlobalManager.Instance?.IsJoycon ?? false;
		if (!force && _hasLastState && _lastShowJoycon == showJoycon)
		{
			return;
		}

		if (_keyboard != null)
		{
			_keyboard.Visible = !showJoycon;
		}

		if (_joycon != null)
		{
			_joycon.Visible = showJoycon;
		}

		_lastShowJoycon = showJoycon;
		_hasLastState = true;
	}
}
