using Godot;
using System;

public class MainUI : Control
{
    private Label centerLabel;
    private float centerLabelFade = 0;
    private ColorRect healthDisplay;
    private ColorRect xpDisplay;
    private const float hpWidth = 248;
    public override void _Ready()
    {
        GameManager.RegisterUIInstance(this);
    
        healthDisplay = GetNode<ColorRect>("HealthContainer/HealthDisplay");
        healthDisplay.Color = Consts.colorDanger;

        xpDisplay = GetNode<ColorRect>("HealthContainer/XPDisplay");
        xpDisplay.Color = Consts.colorXP;
        
        centerLabel = GetNode<Label>("CenterLabel");

        SetSize(new Vector2(Consts.ScreenWidth, Consts.ScreenHeight));
    }

    public void UpdateHealth(float healthPercentage)
    {
        healthDisplay.RectSize = new Vector2(healthPercentage * hpWidth, 32);
    }

    public void UpdateXP(float xpPercentage)
    {
        xpDisplay.RectSize = new Vector2(xpPercentage * hpWidth, 8);
    }

    public override void _Process(float delta)
    {
        // TODO: Only update when weapon or ammo changes
        Update();

        if (centerLabelFade > 0)
        {
            centerLabelFade = Mathf.Max(0, centerLabelFade - delta);
            centerLabel.Modulate = new Color(1, 1, 1, centerLabelFade);
        }
    }

    public override void _Draw()
    {
        if (Player.Instance != null)
            Player.Instance.GetCurrentGun().DisplayAmmo( this, Consts.ammoCenter);
    }

    public void DisplayCenterText(string text, float duration = 5)
    {
        centerLabel.Modulate = new Color(1, 1, 1, 1);
        centerLabel.Text = text;

        centerLabelFade = duration;

    }
}