using Godot;

// Generic boss class, to hold ui priority and stuff like that
public abstract class Boss : Enemy
{
    protected override bool IsBoss()
    {
        return true;
    }
}