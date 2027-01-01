// Basic enemy that just latches onto the wall and damages if you hit it

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class TumorStaticEnemy : Enemy
{
    [Export]
    public Texture tumorTexture;
    CircleHitbox hitbox;
    Node2D tumorBody;

    protected enum TumorState
    {
        None,
        Spawning,
        Active,
    }

    protected int minHealth = 2;
    protected int maxHealth = 5;
    protected int chosenSize;
    protected float spriteSize;
    protected float age;

    protected Vector2 spawnDirection;
    protected List<Polygon2D> tumorNodes = new List<Polygon2D>();
    protected List<float> tumorOffsets = new List<float>();
    protected TumorState state = TumorState.Spawning;

    public override void _Ready()
    {
        base._Ready();

        chosenSize = Utils.RandRange(minHealth, maxHealth);   

        spriteSize = GetHitboxSize(chosenSize);

        tumorBody = GetNode<Node2D>("TumorBody");
        tumorBody.Modulate = Consts.colorEnemy;

        hitbox = new CircleHitbox(this, Position, spriteSize);
        hitbox.SetEnabled(false);

        Vector2 perp = new Vector2(-spawnDirection.y, spawnDirection.x);

        // Place pulsating health indicators
        for (int i = 0; i < chosenSize; i++)
        {
            Polygon2D newGon = new Polygon2D
            {
                Polygon = Consts.Hexagon,
                Color = Consts.colorDanger
            };
            tumorNodes.Add(newGon);
            AddChild(newGon);

            float horizontalPosition = -spriteSize + 2 * spriteSize * (i+1) / (chosenSize + 1);
            horizontalPosition += Utils.RandRange(-5, 5);
            float verticalPosition = Utils.RandRange(0, Utils.TriangleLeg(horizontalPosition, spriteSize) - 10);
            newGon.Position = spawnDirection * verticalPosition + perp * horizontalPosition;
            newGon.Scale = Vector2.Zero;

            tumorOffsets.Add(Utils.RandRange(0, 2 * Mathf.Pi));
        }

        // TODO: Maybe vary health with size?
        health = chosenSize + 1;
    }

    protected override void EnableHitflash(bool enabled)
    {
        tumorBody.Modulate = enabled ? Consts.colorLight : Consts.colorEnemy;
    }

    protected override void TickMain(float delta)
    {
    }
    protected override void TickAnimation(float delta)
    {
        age += delta * 2;
        switch (state)
        {
            case TumorState.Spawning:
                tumorBody.Scale = Utils.SCurve(0, spriteSize, age / 4) * Vector2.One;
                if (age >= 4)
                {
                    state = TumorState.Active;
                    hitbox.SetEnabled(true);
                }
                if (age >= 3)
                {
                    for (int i = 0; i < tumorNodes.Count; i++)
                    {
                        tumorNodes[i].Scale = (age - 3) * (0.4f + Mathf.Max(0, Mathf.Cos(age + tumorOffsets[i]) - 0.9f)) * 32 * Vector2.One;
                    }
                }
            break;
            case TumorState.Active:
                for (int i = 0; i < tumorNodes.Count; i++)
                {
                    tumorNodes[i].Scale = (0.4f + Mathf.Max(0, Mathf.Cos(age + tumorOffsets[i]) - 0.9f)) * 32 * Vector2.One;
                }
                tumorBody.Scale = spriteSize * (1 + Mathf.Max(0, Mathf.Cos(age) - 0.9f) / 2) * Vector2.One;
            break;
        }
    }

    private float GetHitboxSize(int size)
    {
        return size * 10 + 40;
    }

    public override Vector2 GetSpawnpoint()
    {
        (Vector2 position, FieldEdge edge) = Utils.GenerateRandomEdgepoint(48, -5, FieldEdge.Left | FieldEdge.Right | FieldEdge.Bottom);
        spawnDirection = Utils.GetEdgeNormal(edge);
        return position;
    }

    protected override void OnTakeDamage(float damage, DamageType damageType = DamageType.Ballistic)
    {
        while (tumorNodes.Count > health -1 && tumorNodes.Count > 0)
        {
            Polygon2D removedNode = tumorNodes.Last();
            ParticleLayer.RequestSpecificHitParticle(removedNode.GlobalPosition, 0.15f);
            tumorNodes.RemoveAt(tumorNodes.Count - 1);
            removedNode.QueueFree();
        }
    }

    public override void UpdateHitbox() {} // Doesn't move

    public override Hitbox GetHitbox()
    {
        return hitbox;
    }
    protected override void SpawnDeathParticles()
    {
        ParticleLayer.RequestSpecificHitParticle(GlobalPosition, 0.1f + 0.05f * chosenSize);
    }
}