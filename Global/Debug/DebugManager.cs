using System.Collections.Generic;
using Godot;

public partial class DebugManager: Control
{
    public static DebugManager Instance { get; private set; }
    private RichTextLabel leftTopLabel;
    private RichTextLabel leftMiddleLabel;
    private RichTextLabel rightTopLabel;
    private Label centerLabel;
    public TextEdit console;
    
    public static bool Ghosting;
    public override void _Ready()
    {   
        Instance = this;

        centerLabel = GetNode<Label>("CenterLabel");
        leftTopLabel = GetNode<RichTextLabel>("LeftTopLabel");
        leftMiddleLabel = GetNode<RichTextLabel>("LeftMiddleLabel");
        rightTopLabel = GetNode<RichTextLabel>("RightTopLabel");
        console = GetNode<TextEdit>("Console");
    }

    public static void Tick(float delta)
    {
#if DEBUG
        if (Instance != null)
            Instance.Update();
#endif // #if DEBUG
    
    }

#if DEBUG
    // Console stuff should work whenever; separate from tick
    public override void _Process(float delta)
    {
        if (Input.IsActionJustPressed("debug_console"))
        {
            if (console.Visible)
            {
                console.ReleaseFocus();
                console.Visible = false;
            }
            else
            {
                console.Text = "";
                console.Visible = true;
                console.GrabFocus();
            }
        }

        if (Input.IsActionJustPressed("debug_enter"))
        {
            if (console.Visible)
            {
                RunCommand(console.Text);
                console.ReleaseFocus();
                console.Visible = false;
                console.Text = "";
            }
        }
    }

    private void RunCommand(string command)
    {
        Logger.Log($"Running command: {command}", LogLevel.info);

        command = command.ToLower();

        string[] parsed = command.StripEdges().Split(" ");
        if (parsed.Length == 0)
            Logger.Log("Recieved empty command", LogLevel.warn);

        switch (parsed[0])
        {
            case "showupgrades":
                UpgradeManager.Instance.ShowUpgrades();
            break;
            case "giveupgrade":
                if (parsed.Length > 1)
                    UpgradeManager.Instance.ConsoleGiveUpgrade(parsed[1]);
                else
                    Logger.Log($"No upgrade named for GiveUpgrade", LogLevel.warn);
            break;
            case "spawnenemy":
                if (parsed.Length > 1)
                    EnemyManager.Instance.ConsoleSpawnEnemy(parsed[1]);
                else
                    Logger.Log($"No enemy named for SpawnEnemy", LogLevel.warn);
            break;
            case "heal":
                Player.Instance.Heal(1000);
            break;
            case "takedamage":
                Player.Instance.TakeDamage(1);
            break;
            case "suicide":
                Player.Instance.TakeDamage(1000);
            break;
            case "givexp":
                if (parsed.Length > 1)
                {
                    if (int.TryParse(parsed[1], out int result) && result >= 0)
                    {
                        Player.Instance.AddXP(result);
                    }
                    else
                    {
                        Logger.Log($"{parsed[1]} not a valid xp amount", LogLevel.warn);
                    }
                }
                else
                {
                    Player.Instance.LevelUp();
                }
            break;
            case "resetgame":
                GameManager.Instance.Reset();
            break;
            default:
                Logger.Log($"No command {parsed[0]}", LogLevel.warn);
            break;
        }
    }
#endif // #if DEBUG

    public static void DebugStringCenter(string message)
    {
        Instance.centerLabel.Text = message;
    }

    public static void DebugStringTop(string message)
    {
        Instance.leftTopLabel.Text = message;
    }

    public static void DebugStringMiddle(string message)
    {
        Instance.leftMiddleLabel.Text = message;
    }

    public static void DebugStringRight(string message)
    {
        Instance.rightTopLabel.Text = message;
    }

    public override void _Draw()
    {
        if (CheckFlag(DebugFlag.DrawUnitHitboxes))
        {
            CollisionManager.DrawHitboxes(this);
        }
    }
}
