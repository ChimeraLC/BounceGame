using System.Collections.Generic;
using Godot;

public enum Upgrade
{
    DamageUp, // Increases damage, repeatable
    JetControls, // Can use WASD to slightly control movement
    TimeSlow, // Can hold rmb to slow time
    Pierce, // Pierce through more enemies
    Reload, // Increases reload amount
    Shotgun, // Swaps to having a shotgun
    ShotgunBullets, // Increases number of bullets
    Lifesteal, // Gets health back every x kills
}

public struct UpgradeRequirement
{
    public bool unique;
    public Upgrade[] prereqs;

    public UpgradeRequirement(bool inUnique, Upgrade[] inPrereqs = null)
    {
        unique = inUnique;
        prereqs = inPrereqs == null ? new Upgrade[]{} : inPrereqs;
    }
}

public class UpgradeData
{
    public static Dictionary<Upgrade, (string name, string description)> Data =
        new Dictionary<Upgrade, (string name, string description)>
    {
        [Upgrade.DamageUp] = ("Damage Up", "Increases damage by 1"),
        [Upgrade.JetControls] = ("Jet Controls", "Use A and D to control in-air movement slightly"),
        [Upgrade.TimeSlow] = ("Time Slow", "Hold RMB to slow down time"),
        [Upgrade.Pierce] = ("Pierce", "Bullets pierce through one additional enemy"),
        [Upgrade.Reload] = ("Reload", "Reload 50% more bullets, rounded up"),
        [Upgrade.Shotgun] = ("Shotgun", "Swaps to a shotgun shooting multiple bullets"),
        [Upgrade.ShotgunBullets] = ("ShotgunBullets", "Increases number of shotgun bullets"),
        [Upgrade.Lifesteal] = ("Lifesteal", "Restore 1 hp every 8 kills"),
    };

    public static Dictionary<Upgrade, UpgradeRequirement> UpgradeReqs = 
        new Dictionary<Upgrade, UpgradeRequirement>
    {
        [Upgrade.DamageUp] = new UpgradeRequirement(false),
        [Upgrade.JetControls] = new UpgradeRequirement(true),
        [Upgrade.TimeSlow] = new UpgradeRequirement(true),  
        [Upgrade.Pierce] = new UpgradeRequirement(true),  
        [Upgrade.Reload] = new UpgradeRequirement(false),  
        [Upgrade.Shotgun] = new UpgradeRequirement(true),  
        [Upgrade.ShotgunBullets] = new UpgradeRequirement(false, new Upgrade[]{Upgrade.Shotgun}),
        [Upgrade.Lifesteal] = new UpgradeRequirement(true),
    };
    
    public static (string name, string description) GetData(Upgrade upgrade)
    {
        if (Data.ContainsKey(upgrade))
            return Data[upgrade];

        Logger.Log($"No upgrade data found for {upgrade}", LogLevel.error);
        return ("Missing Upgrade", "Missing Description");
    }

    // Returns if a given upgrade can be given TODO: Make this formulaic
    public static bool CanGiveUpgrade(Upgrade upgrade, UpgradeTracker tracker)
    {
        if (UpgradeReqs.ContainsKey(upgrade))
        {
            UpgradeRequirement requirement = UpgradeReqs[upgrade];
            // Unique requirement
            if (requirement.unique && tracker.HasUpgrade(upgrade))
            {
                return false;
            }
            foreach (Upgrade prereq in requirement.prereqs)
            {
                if (!tracker.HasUpgrade(prereq))
                    return false;
            }

            return true;
        }
        else
        {
            Logger.Log($"Upgrade {upgrade} has no requirement data", LogLevel.error);
            return false;
        }
    }
}

public class UpgradeTracker
{
    Dictionary<Upgrade, int> ownedUpgrades;

    public UpgradeTracker()
    {
        ownedUpgrades = new Dictionary<Upgrade, int>();
    }

    public bool HasUpgrade(Upgrade upgrade)
    {
        return ownedUpgrades.ContainsKey(upgrade) && ownedUpgrades[upgrade] > 0;
    }

    public int GetUpgradeCount(Upgrade upgrade)
    {
        if (ownedUpgrades.ContainsKey(upgrade))
            return ownedUpgrades[upgrade];
        return 0;
    }

    public bool AddUpgrade(Upgrade upgrade)
    {
        if (HasUpgrade(upgrade))
        {
            ownedUpgrades[upgrade]++;
            return false;
        }

        ownedUpgrades[upgrade] = 1;
        return true;
    }
}