using Godot;

// Version of the chaser enemy that explodes once within distance
public class ChaserBombEnemy : ChaserEnemy
{
    protected float explosionRadius = 200;
    protected float triggerRadius = 80;

    private Node2D explosionDisplay;
    private float explosionRotation = 0;

    public override void _Ready()
    {
        base._Ready();

        hitbox.radius = 8;

        explosionDisplay = GetNode<Node2D>("ExplosionDisplay");
        explosionDisplay.Scale = new Vector2(triggerRadius, triggerRadius);
        explosionDisplay.Modulate = new Color(1, 1, 1, 0.3f);
        explosionDisplay.Visible = false;

        health = 2;
    }

    protected override void TickMainPlayer(float delta)
    {
        switch (state)
        {
        case ChaserState.Warning: // Display spawn location
            TickWarning(delta);
            break;
        case ChaserState.Spawning: // Pop out of the wall
            TickSpawning(delta);
            break;
        case ChaserState.Chasing:
            TickChasing(delta);
            break;
        case ChaserState.Exploding:
            TickExploding(delta);
            break;
        }

        explosionRotation += delta / 10;
        explosionDisplay.GlobalRotation = explosionRotation;
    }
    
    protected override void TickWarning(float delta)
    {
        warnTimer += delta;
        warningIndicator.Visible = warnTimer % 0.3 > 0.15;
        if (warnTimer >= 2.1)
        {
            state = ChaserState.Spawning;
            warningIndicator.Visible = false;
            explosionDisplay.Visible = true;
        }
    }

    protected override  void TickChasing(float delta)
    {
        if (Player.Instance != null)
        {
            Vector2 offset = Player.Instance.GlobalPosition - GlobalPosition;
            facingAngle = Utils.MoveTowardsAngle(facingAngle, offset.Angle(), delta * turnSpeed).Item1;

            Rotation = facingAngle;

            Position += new Vector2(Mathf.Cos(facingAngle), Mathf.Sin(facingAngle)) * delta * moveSpeed;

            if (offset.LengthSquared() < triggerRadius * triggerRadius)
            {
                spawnTimer = 0;
                state = ChaserState.Exploding;
                
                explosionDisplay.Scale = new Vector2(explosionRadius, explosionRadius);
                explosionDisplay.Modulate = new Color(1, 1, 1, 1f);
            }
        }
    }

    protected virtual void TickExploding(float delta)
    {
        spawnTimer += delta;

        Modulate = new Color(1, 1, 1, spawnTimer % 0.4f > 0.2f ? 1 : 0);

        if (spawnTimer >= 3)
        {
            Suicide();
            if (Player.Instance != null)
            {
                Vector2 playerLocation = Player.Instance.GlobalPosition;

                if ((playerLocation - GlobalPosition).LengthSquared() < explosionRadius * explosionRadius)
                {
                    Player.Instance.TakeDamage(1);
                }

                state = ChaserState.None;
            }
        }
    }

    // TODO: Display trigger and explosion radiuses
}