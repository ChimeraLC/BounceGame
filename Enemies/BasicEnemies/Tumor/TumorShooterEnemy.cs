using Godot;
using System;

public class TumorShooterEnemy : Enemy
{
    CircleHitbox hitbox;
    Node2D tumorBody;

    protected enum TumorState
    {
        None,
        Spawning,
        Active,
    }
    protected TumorState state = TumorState.Spawning;

    [Export]
    public PackedScene projectileScene;

    protected int minimumSize = 20;
    protected int maximumSize = 70;
    protected int chosenSize;
    protected Vector2 projectileLocation;
    protected Vector2 projectileDirection;
    protected float age;

    protected float spawnTimer = 6;
    protected const float spawnSpacing = 2 * Mathf.Pi;

    public override void _Ready()
    {
        base._Ready();

        chosenSize = rand.Next() % (maximumSize - minimumSize) + minimumSize;    
        hitbox = new CircleHitbox(this, Position, chosenSize);

        tumorBody = GetNode<Node2D>("TumorBody");
        tumorBody.Scale = Vector2.Zero; 
        tumorBody.Modulate = Consts.colorEnemy;

        // TODO: Maybe vary health with size?
        health = 2;
    }

    protected override void EnableHitflash(bool enabled)
    {
        tumorBody.Modulate = enabled ? Consts.colorLight : Consts.colorEnemy;
    }

    protected override void TickAnimation(float delta)
    {
        age += delta * 2;
        switch (state)
        {
            case TumorState.Spawning:
                tumorBody.Scale = Utils.SCurve(0, chosenSize, age / 4) * Vector2.One;
                if (age >= 4)
                {
                    state = TumorState.Active;
                    hitbox.SetEnabled(true);
                }
            break;
            case TumorState.Active:
                if (Player.Instance == null)
                    tumorBody.Scale = chosenSize * (1 + Mathf.Max(0, Mathf.Cos(age) - 0.9f) / 2) * Vector2.One;
            break;
        }
    }
    protected override void TickMainPlayer(float delta)
    {
        spawnTimer -= delta;
        if (spawnTimer <= 0)
        {
            spawnTimer += spawnSpacing;
            Node2D projectile = projectileScene.Instance<Node2D>();
            projectile.GlobalPosition = GlobalPosition;
            GameManager.WorldRoot.AddChild(projectile);
        }
        
        tumorBody.Scale = chosenSize * (1 + Mathf.Max(0, Mathf.Cos(spawnTimer * 2) - 0.9f) / 2) * Vector2.One;
        if (spawnTimer <= Mathf.Pi / 2)
        {
            tumorBody.Scale *= 0.75f + spawnTimer / Mathf.Pi / 2;
            hitbox.radius = chosenSize * (0.75f + spawnTimer / Mathf.Pi / 2); 
        }
        else
        {
            hitbox.radius = chosenSize;
        }
    }

    
    public override Vector2 GetSpawnpoint()
    {
        return Utils.GenerateRandomEdgepoint(48, -5, FieldEdge.Left | FieldEdge.Right | FieldEdge.Bottom).Item1;
    }

    public override void UpdateHitbox() {} // Doesn't move

    public override Hitbox GetHitbox()
    {
        return hitbox;
    }
}
