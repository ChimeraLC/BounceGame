using System;
using System.Collections.Generic;
using Godot;

public partial class ParticleLayer : Node2D
{
    public static ParticleLayer Instance;
    
    private static Random rand = new Random();

    // Screenshake
    private Node2D field;
    private Vector2 shakeMax = new Vector2(10, 6);
    private float shakeTimer = 0;
    private float shakeMaxIntensity = 1f;

    // Gun tracers

    private List<GunTracerData> gunTracers = new List<GunTracerData>();

    // Hit particles pool
    [Export]
    public PackedScene hitParticleScene;
    private const int hitParticlePoolSize = 32;
    private List<CPUParticles2D> hitParticlePool = new List<CPUParticles2D>();
    private int hitParticleTicker = 0;

    // Laser tracers
    [Export]
    public PackedScene laserParticleScene;
    private const int laserParticlePoolSize = 8;
    private List<CPUParticles2D> laserParticlePool = new List<CPUParticles2D>();

    public override void _Ready()
    {
        base._Ready();

        Instance = this;

        // Initialize pools
        for (int i = 0; i < hitParticlePoolSize; i++)
        {
            CPUParticles2D newParticles = hitParticleScene.Instance<CPUParticles2D>();
            newParticles.GlobalPosition = Consts.offScreen;
            newParticles.Emitting = false;
            hitParticlePool.Add(newParticles);
            AddChild(newParticles);
        }

        for (int i = 0; i < laserParticlePoolSize; i++)
        {
            CPUParticles2D newParticles = laserParticleScene.Instance<CPUParticles2D>();
            newParticles.GlobalPosition = Consts.offScreen;
            newParticles.Emitting = false;
            laserParticlePool.Add(newParticles);
            AddChild(newParticles);

        }

        field = GetTree().Root.GetNode<Node2D>("World/ViewportContainer/Viewport/WorldRoot/Field");
    }

    public static void UpdateParticleTick(float tickRate) { if (Instance != null) Instance.UpdateParticleTickImpl(tickRate); }
    
    private void UpdateParticleTickImpl(float tickRate)
    {
        foreach (CPUParticles2D hitParticle in hitParticlePool)
        {
            hitParticle.SpeedScale = tickRate;
        }

        foreach (CPUParticles2D laserParticle in laserParticlePool)
        {
            laserParticle.SpeedScale = tickRate;
        }
    }
    

    private bool ShouldUpdate()
    {
        if (gunTracers.Count > 0)
            return true;
    
        return false;
    }

    public static void DrawGunTracer(Vector2 start, Vector2 end, float duration = .15f, float intensity = 120)
    {
        Instance.gunTracers.Add(new GunTracerData(start, end, intensity, duration));
    }

    public static void RequestHitParticle(Vector2 position)
    {
        Instance.RequestHitParticleImpl(position);
    }
    public static void RequestSpecificHitParticle(Vector2 position, float size)
    {
        Instance.RequestHitParticleImpl(position, size);
    }

    public static void RequestScreenshake(float duration) { 
        Instance.shakeTimer = Math.Max(Instance.shakeTimer, duration); 
    }

    public static void UpdateLaserParticles(Vector2[] positions)
    {
        Instance.UpdateLaserParticlesImpl(positions);
    }

    public virtual void Tick(float delta)
    {
        bool shouldUpdate = ShouldUpdate(); // Done at the start, to properly delete leaving things

        // Gun tracers
        for (int i = gunTracers.Count - 1; i >= 0; i--)
        {
            GunTracerData tracerData = gunTracers[i];
            tracerData.Width = Math.Max(0, tracerData.Intensity * (tracerData.Duration - tracerData.Age));
            tracerData.Age += delta;
            if (tracerData.Age > tracerData.Duration)
            {
                gunTracers.RemoveAt(i);
            }
            else
            {
                gunTracers[i] = tracerData;
            }
        }

        // Screenshake
        if (shakeTimer > 0)
        {
            float shakeAmount = Math.Min(shakeTimer, shakeMaxIntensity);
            shakeAmount *= shakeAmount;
            Vector2 newPosition = shakeAmount * new Vector2(
                shakeMax.x * Utils.RandRange(-1f, 1f),
                shakeMax.y * Utils.RandRange(-1f, 1f)
            );
            field.Position = newPosition;
            shakeTimer = Math.Max(0, shakeTimer - delta);
        }
        else
        {
            field.Position = Vector2.Zero;
        }

        if (shouldUpdate)
            Update();
    }

    private void RequestHitParticleImpl(Vector2 position, float size = 0.1f)
    {
        hitParticleTicker = (hitParticleTicker + 1) % hitParticlePoolSize;
        CPUParticles2D poolPart = hitParticlePool[hitParticleTicker];
        poolPart.GlobalPosition = position;
        poolPart.Emitting = true;
        poolPart.ScaleAmount = size;
        poolPart.Lifetime = 1 + 2 * size;
    }

    private void UpdateLaserParticlesImpl(Vector2[] positions)
    {
        for (int i = 0; i < laserParticlePoolSize; i++)
        {
            if (i < positions.Length)
            {
                laserParticlePool[i].GlobalPosition = positions[i];
                laserParticlePool[i].Emitting = true;
            }
            else
            {
                laserParticlePool[i].Emitting = false;
            }
        }
    }

    public override void _Draw()
    {
        // Tracers
        foreach (GunTracerData maybeIllBeTracer in gunTracers)
        {
            DrawLine(maybeIllBeTracer.Start, maybeIllBeTracer.End, Consts.colorLight, maybeIllBeTracer.Width);
        }
    }
}