using Godot;
using System;

// Similar to the chaser, but moves in bursts
public class Jellyfish : Enemy
{
    protected CircleHitbox hitbox;
    protected enum JellyState
    {
        Spawning,
        Idle, // Between Dashes
        Dashing, // Dashing
    }

    protected int dashCount = 0;
    protected float stateTimer = 2;
    protected const float idleLength = 4;
    protected const float dashLength = 2;
    protected const float betweenLength = 0.5f;
    protected const float rotateRate = 0.25f;
    protected Vector2 facingDirection;
    protected float rotationDirection = 0;

    protected Node2D warningIndicator;
    protected Node2D bodyNode;
    protected Node2D leftLeg;
    protected Node2D rightLeg;
    protected const float legRotation = Mathf.Pi / 6;
    protected FieldEdge spawnEdge;

    protected  JellyState currentState = JellyState.Spawning;

    public override void _Ready()
    {
        base._Ready();

        hitbox = new CircleHitbox(this, Position, 18);

        bodyNode = GetNode<Node2D>("BodyPolygon");
        bodyNode.Modulate = Consts.colorEnemy;
        rightLeg = bodyNode.GetNode<Node2D>("RightLeg");
        leftLeg = bodyNode.GetNode<Node2D>("LeftLeg");
        warningIndicator = GetNode<Node2D>("Warning");
        warningIndicator.GlobalPosition = GlobalPosition + Utils.GetEdgeNormal(spawnEdge) * 80;
        warningIndicator.GlobalRotation = 0;
        stateTimer = 2.1f;

        health = 4;
    }
    
    protected override void EnableHitflash(bool enabled)
    {
        bodyNode.Modulate = enabled ? Consts.colorLight : Consts.colorEnemy;
    }
    
    public override Vector2 GetSpawnpoint()
    {
        Vector2 spawnPoint;
        (spawnPoint, spawnEdge) = Utils.GenerateRandomEdgepoint(32, -40, 
            FieldEdge.Left | FieldEdge.Right | FieldEdge.Top | FieldEdge.Bottom);

        Rotation = Utils.GetEdgeNormal(spawnEdge).Angle();

        return spawnPoint;
    }

    protected override void TickMain(float delta)
    {

        stateTimer -= delta;

        Rotation += rotationDirection * delta * rotateRate *
            (currentState == JellyState.Idle ? 1 : 0.4f);

        switch (currentState)
        {
            case JellyState.Spawning:
                warningIndicator.Visible = stateTimer % 0.3 > 0.15;
                if (stateTimer <= 0)
                {
                    // Immediately start dash sequence
                    currentState = JellyState.Idle;
                }
            break;
            case JellyState.Idle:
            leftLeg.Rotation = Utils.SCurve(0, legRotation, 1 - stateTimer / 0.5f);
            rightLeg.Rotation = -Utils.SCurve(0, legRotation, 1 - stateTimer / 0.5f);
            if (stateTimer <= 0)
            {
                if (dashCount == 0)
                    dashCount = Utils.RandRange(1, 4); // Between 1 and 3 dashes
    
                StartDash();
            }
            break;

            case JellyState.Dashing:
            // This isn't precise physics
            Position += facingDirection * delta * stateTimer * stateTimer * 40;
            leftLeg.Rotation = Mathf.Max(legRotation * (1 - (dashLength - stateTimer) * 3), 0);
            rightLeg.Rotation = -Mathf.Max(legRotation * (1 - (dashLength - stateTimer) * 3), 0);

            
            if (stateTimer <= 0)
            {
                dashCount--;
                currentState = JellyState.Idle;
                if (dashCount <= 0)
                {
                    stateTimer = idleLength;
                }
                else
                {
                    // Shorter idles during a dash chain
                    stateTimer = betweenLength;
                }
            }
            break;
        }
    }

    private void StartDash()
    {
        currentState = JellyState.Dashing;
        stateTimer = dashLength;
        facingDirection = Utils.AngleToVec(Rotation);

        if (Player.Instance != null)
            rotationDirection = Utils.MoveTowardsAngleDirection(Rotation, (Player.Instance.Position - Position).Angle());
    }


    public override void UpdateHitbox()
    {
        hitbox.center = Position;
    }

    public override Hitbox GetHitbox()
    {  
        return hitbox;
    }

}
