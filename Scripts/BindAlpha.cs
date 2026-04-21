using Godot;
using System;

public partial class BindAlpha : AnimatedSprite2D
{
    [Export]
    public Node2D BindTarget;
    public override void _Ready()
    {
        if (BindTarget != null)
        {
            var modulate = BindTarget.SelfModulate;
            modulate.A = Modulate.A;
            BindTarget.SelfModulate = modulate;
        }
    }
    public override void _Process(double delta)
    {
        if (BindTarget != null)
        {
            var modulate = BindTarget.SelfModulate;
            modulate.A = Modulate.A;
            BindTarget.SelfModulate = modulate;
        }
    }
}
