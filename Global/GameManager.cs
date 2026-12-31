using Godot;
using System;
using System.Runtime.CompilerServices;

/// <summary>
/// Global manager for all game logic. Tick is run through this
/// </summary>
public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; }

    public bool paused { get; private set; }
    public static bool gameActive = false;

    public static bool mouseK { get; private set; }

    private CollisionManager collisionManager;
    private LatentManager latentManager;
    public EnemyManager enemyManager;
    public static int CurrentFrame;
    public static Node2D WorldRoot;
    private float gameTime;


    private float lastTimeDilation;

    public override void _Ready()
    {
        Instance = this;

        // Read config file
        SetupDebugConfigs();

        Logger.Log("Game Manager Start", LogLevel.info);

        // Set initial values
        paused = false;
        mouseK = true;
        CurrentFrame = 0;
        gameTime = 0;
        gameActive = true;

        // TODO: Clean this up
        WorldRoot = GetTree().Root.GetNode<Node2D>("World/ViewportContainer/Viewport/WorldRoot");

        SetupScreenShader();
        
        // Create collision manager
        Logger.Log("Creating Collsion Manager", LogLevel.info);
        collisionManager = new CollisionManager();

        Logger.Log("Creating Enemy Manager", LogLevel.info);
        enemyManager = new EnemyManager();

        Logger.Log("Creating Latent Manager", LogLevel.info);
        latentManager = new LatentManager();

#if DEBUG
        enemyManager.VerifyData();
#endif // #if DEBUG
    }

    public void Reset()
    {
        Logger.Log("Resetting game", LogLevel.info);

        Player.Instance = null;
        UpgradeManager.Instance = null;
        ParticleLayer.Instance = null;
        GetTree().ReloadCurrentScene();

        WorldRoot = GetTree().Root.GetNode<Node2D>("World/ViewportContainer/Viewport/WorldRoot");

        CurrentFrame = 0;
        gameTime = 0;
        gameActive = true;
        paused = false;

        collisionManager = new CollisionManager();
        enemyManager = new EnemyManager();
        latentManager = new LatentManager();
    }

    public static void GameOver()
    {
        Instance.GameOverImpl();
        DebugManager.DebugStringCenter("Game Over\nPress 1 to restart\nPress 2 to continue"); 
    }

    private void GameOverImpl()
    {
        gameActive = false;

    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(float delta)
    {
        if (paused)
        {
            
        }
        else
        {
            float trueTime = delta * GetTimeDilation();
            
            UITick(delta); // UI Should always tick at normal speed
            
            // Only run tick if not paused
            if (trueTime > 0)
            {
                GameTick(trueTime);
                gameTime += trueTime;
                CurrentFrame++;
            }
        }

#if DEBUG
        TickDebug(delta);
#endif
    }

    public static float GetGameTime()
    {
        return Instance.gameTime;
    }

    private float GetTimeDilation()
    {
        float baseDilation = 1;

        // Pause while upgrades shown
        if (UpgradeManager.IsActive())
            baseDilation = 0;

        // If player has time effecting upgrades
        if (Player.Instance != null)
            baseDilation *= Player.Instance.GetTimeDilation();

        if (baseDilation != lastTimeDilation)
            ParticleLayer.UpdateParticleTick(baseDilation);
        lastTimeDilation = baseDilation;

        return baseDilation;
    }

    public static void EndGame()
    {
		Instance.GetTree().Quit();
    }

    // Tick for game related logic; Is affected by time dilations
    private void GameTick(float delta)
    {
        if (Player.Instance != null)
        {
            if (gameActive)
            {
                Player.Instance.Tick(delta);
            }   
            else
            {
                if (Input.IsActionJustPressed("key_1"))
                {
                    Reset();
                    DebugManager.DebugStringCenter(""); 
                }

                if (Input.IsActionJustPressed("key_2"))
                {
                    Player.Instance.Revive();
                    gameActive = true;
                    DebugManager.DebugStringCenter(""); 
                }
            }
        }

        if (ParticleLayer.Instance != null)
            ParticleLayer.Instance.Tick(delta);

        enemyManager.Tick(delta);
    }

    // Tick for ui logic; always ticks at the same speed
    private void UITick(float delta)
    {
        DebugManager.Tick(delta);

        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.Tick(delta);
    }

    private void TickDebug(float delta)
    {
        // Disabled while console is up
        if (!DebugManager.Instance.console.Visible)
        {
            if (Input.IsActionJustPressed("debug_ghost"))
            {
                DebugManager.Ghosting = !DebugManager.Ghosting;
                DebugManager.DebugStringMiddle(DebugManager.Ghosting ?
                    "GHOSTING" : "");
            }

            if (Input.IsActionJustPressed("debug_hitbox"))
            {
                DebugManager.ToggleFlag(DebugFlag.DrawUnitHitboxes);
            }

            if (Input.IsActionJustPressed("debug_pause"))
            {
                SetPaused(!paused);
            }
        }
    }

    private void SetPaused(bool isPaused)
    {
        if (gameActive)
        {
            paused = isPaused;
            DebugManager.DebugStringCenter(paused ? "PAUSED" : ""); 

            // Update particle speed
            ParticleLayer.UpdateParticleTick(isPaused ? 0 : lastTimeDilation);
        }
    }

    private static void SetupDebugConfigs()
    {
        File fileReader = new File();
        if (fileReader.Open("res://configs.txt", File.ModeFlags.Read) == Error.Ok)
        {
            string content = fileReader.GetLine();
            while (content != "")
            {
                // Set debugs
                string[] splits = content.Split(" ");
                bool valid = false;
                if (splits.Length == 2 && splits[0].Length > 0)
                {
                    if (int.TryParse(splits[1], out int value))
                    {
                        valid = true;
                        DebugFlag outflag;
                        if (Enum.TryParse<DebugFlag>(splits[0], out outflag))
                        {
                            DebugManager.SetFlag(outflag, value);   
                        }
                        else
                        {
                            Logger.Log($"Configs has invalid flag: \"{splits[0]}\"", LogLevel.warn);
                        }
                    }                    
                }

                if (!valid)
                    Logger.Log($"Configs has invalid line: \"{content}\"", LogLevel.warn);

                content = fileReader.GetLine();
            }
        }
    }

    private void SetupScreenShader()
    {
        ViewportContainer viewCont = Instance.GetTree().Root.GetNode<ViewportContainer>("World/ViewportContainer");
        ShaderMaterial shaderMat = viewCont.Material as ShaderMaterial;
        shaderMat.SetShaderParam("enabled", DebugManager.GetFlag(DebugFlag.EnableScreenShader));
    }
}