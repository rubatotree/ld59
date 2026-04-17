using Godot;
using System;

public partial class Player : Sprite2D
{
    public float Speed = 400f;
    public float SpeedSlow = 200f;
    public override void _Ready()
    {
    }
    public override void _Process(double delta)
    {
        int dir_x = 0, dir_y = 0;
        if(Input.IsActionPressed("move_right")) dir_x += 1;
        if(Input.IsActionPressed("move_left"))  dir_x -= 1;
        if(Input.IsActionPressed("move_down"))  dir_y += 1;
        if(Input.IsActionPressed("move_up"))    dir_y -= 1;
        bool is_moving = dir_x != 0 || dir_y != 0;
        bool slow_down = Input.IsActionPressed("action_shift");

        Vector2 normalized_dir = is_moving ? new Vector2(dir_x, dir_y).Normalized() : Vector2.Zero;
        float current_speed = slow_down ? SpeedSlow : Speed;
        Position += normalized_dir * current_speed * (float)delta;

        if(Input.IsActionPressed("action_ctrl"))
        {
            Input.StartJoyVibration(0, 1.0f, 1.0f, 0.1f); 
        }
        if(Input.IsActionJustPressed("action_a"))
        {
            Input.StartJoyVibration(0, 0.0f, 1.0f, 0.10f); 
        }
    }
}
