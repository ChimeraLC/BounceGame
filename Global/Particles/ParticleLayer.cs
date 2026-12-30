using System;
using System.Collections.Generic;
using Godot;

public partial class ParticleLayer : Node2D
{
    public static ParticleLayer Instance;

    // Gun tracers

    private List<GunTracerData> gunTracers = new List<GunTracerData>();

    // Hit particles pool
    [Export]
    public PackedScene hitParticleScene;
    private const int hitParticlePoolSize = 32;
    private List<CPUParticles2D> hitParticlePool = new List<CPUParticles2D>();
    private int hitParticleTicker = 0;

    public override void _Ready()
    {
        base._Ready();

        Instance = this;

        // Initialize pools
        for (int i = 0; i < hitParticlePoolSize; i++)
        {
            CPUParticles2D newParticles = hitParticleScene.Instance<CPUParticles2D>();
            newParticles.GlobalPosition = Consts.offScreen;
            hitParticlePool.Add(newParticles);
            AddChild(newParticles);
        }
    }

    public static void UpdateParticleTick(float tickRate) { if (Instance != null) Instance.UpdateParticleTickImpl(tickRate); }
    
    private void UpdateParticleTickImpl(float tickRate)
    {
        foreach (CPUParticles2D hitParticle in hitParticlePool)
        {
            hitParticle.SpeedScale = tickRate;
        }
    }
    

    private bool ShouldUpdate()
    {
        if (gunTracers.Count > 0)
            return true;
    
        return false;
    }

    public static void DrawGunTracer(Vector2 start, Vector2 end, float duration = .15f, float intensity = 60)
    {
        Instance.gunTracers.Add(new GunTracerData(start, end, intensity, duration));
    }

    public static void RequestHitParticle(Vector2 position)
    {
        Instance.RequestHitParticleImpl(position);
    }
    public static void RequestBigHitParticle(Vector2 position)
    {
        Instance.RequestHitParticleImpl(position, true);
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

        if (shouldUpdate)
            Update();
    }

    private void RequestHitParticleImpl(Vector2 position, bool big = false)
    {
        hitParticleTicker = (hitParticleTicker + 1) % hitParticlePoolSize;
        CPUParticles2D poolPart = hitParticlePool[hitParticleTicker];
        poolPart.GlobalPosition = position;
        poolPart.Emitting = true;
        poolPart.ScaleAmount = big ? 0.2f : 0.1f;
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