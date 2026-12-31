using System;
using System.Collections.Generic;
using Godot;

public enum EnemyType
{
    TumorStatic,
    TumorShooter,
    ChaserBase,
    ChaserExplode,
    BurrowerBasic,
    CrawlerBasic,
    JellyfishBasic,
    JellyfishPregnant,
    TickEnemy,
    UpgradeOrb,



    TeethBoss,
    IntestinesBoss,
}


public class EnemyManager
{
    public static bool BossActive; // Only one boss active at a time
    public static EnemyManager Instance {get; private set;}
    private HashSet<Enemy> enemies = new HashSet<Enemy>();
    private HashSet<Enemy> queuedEnemies = new HashSet<Enemy>();
    private HashSet<Enemy> garbageEnemies = new HashSet<Enemy>();
    private Dictionary<EnemyType, PackedScene> enemyPrefabs = new Dictionary<EnemyType, PackedScene>();
    private static Dictionary<EnemyType, string> prefabPaths = new Dictionary<EnemyType, string>()
    {
        // Enemies
        [EnemyType.ChaserBase] = "res://Enemies/BasicEnemies/Chaser/ChaserEnemy.tscn",
        [EnemyType.ChaserExplode] = "res://Enemies/BasicEnemies/Chaser/ChaserBombEnemy.tscn",
        [EnemyType.TumorStatic] = "res://Enemies/BasicEnemies/Tumor/TumorStaticEnemy.tscn",
        [EnemyType.TumorShooter] = "res://Enemies/BasicEnemies/Tumor/TumorShooterEnemy.tscn",
        [EnemyType.UpgradeOrb] = "res://Player/Upgrades/UpgradeOrb.tscn",
        [EnemyType.BurrowerBasic] = "res://Enemies/BasicEnemies/Burrower/BurrowerEnemy.tscn",
        [EnemyType.CrawlerBasic] = "res://Enemies/BasicEnemies/Crawler/CrawlerEnemy.tscn",
        [EnemyType.TickEnemy] = "res://Enemies/BasicEnemies/Tick/TickEnemy.tscn",
        [EnemyType.JellyfishBasic] = "res://Enemies/BasicEnemies/Jellyfish/JellyfishEnemy.tscn",
        [EnemyType.JellyfishPregnant] = "res://Enemies/BasicEnemies/Jellyfish/JellyfishPregnant.tscn",

        // Bosses
        [EnemyType.TeethBoss] = "res://Enemies/Bosses/Teeth/TeethBoss.tscn",
        [EnemyType.IntestinesBoss] = "res://Enemies/Bosses/Intestines/IntestineMain.tscn",
    };

    public EnemyManager()
    {
        Instance = this;
    }

    private static Dictionary<EnemyType, int> xpValues = new Dictionary<EnemyType, int>()
    {
        [EnemyType.ChaserBase] = 2,
        [EnemyType.ChaserExplode] = 1,
        [EnemyType.TumorStatic] = 1,
        [EnemyType.TumorShooter] = 2,
        [EnemyType.UpgradeOrb] = 0,
        [EnemyType.BurrowerBasic] = 2,
        [EnemyType.CrawlerBasic] = 3,
        [EnemyType.TickEnemy] = 0,
        [EnemyType.JellyfishBasic] = 2,
        [EnemyType.JellyfishPregnant] = 3,


        // Set to 0, since bosses always give a levelup
        [EnemyType.TeethBoss] = 0,
        [EnemyType.IntestinesBoss] = 0,
    };

    // MARK: Wave Spawning
    int waveCount = 1;
    private int intensity = 5;
    private int intensityRamping = 4;
    private float timeSinceLastWave = 0;
    private const float waveSpacing = 20;
    private const float waveSpacingForced = 35;
    private Random rand = new Random();
    private const int minIntensity = 5;
    
    // Intensity cost, followed by min wave
    private static Dictionary<EnemyType, (int value, int minWave)> spawnValues = new Dictionary<EnemyType, (int value, int minWave)>()
    {
        [EnemyType.ChaserBase] = (5, 0),
        [EnemyType.ChaserExplode] = (4, 5),
        [EnemyType.TumorStatic] = (8, 4),
        [EnemyType.TumorShooter] = (8, 6),
        [EnemyType.BurrowerBasic] = (8, 12),
        [EnemyType.CrawlerBasic] = (15, 13),
        [EnemyType.JellyfishBasic] = (8, 12),
        [EnemyType.JellyfishPregnant] = (12, 17),

        // TODO: add 'groupings'
    };

    private static List<EnemyType> bossEnemies = new List<EnemyType>
    {
      EnemyType.IntestinesBoss,
      EnemyType.TeethBoss,  
    };

    public void RegisterEnemy(Enemy newEnemy)
    {
        // Queues the enemy registering in case one is spawned during a tick
        queuedEnemies.Add(newEnemy);
    }

    public void Tick(float delta)
    {
        TickSpawning(delta);
        TickEnemies(delta);
    }

    private bool ShouldSpawn()
    {
        return enemies.Count == 0 || (timeSinceLastWave >= waveSpacing && enemies.Count <= 2 && !BossActive) ||
            (timeSinceLastWave >= waveSpacingForced);
    }

    private void TickSpawning(float delta)
    {
        if (DebugManager.CheckFlag(DebugFlag.EnableWaveSpawning)
            && GameManager.gameActive)
        {
            timeSinceLastWave += delta;
            if (ShouldSpawn())
            {
                Logger.Log($"Spawning wave {waveCount}", LogLevel.info);
                int remainingInt = intensity;

                if (waveCount >= 10 && waveCount % 5 == 0)
                {
                    remainingInt -= intensityRamping * waveCount;
                    SpawnRandomBoss();
                    Logger.Log($"Spawning boss wave", LogLevel.info);
                }

                List<EnemyType> spawnable = new List<EnemyType>();
                foreach (EnemyType enemy in spawnValues.Keys)
                {
                    if (spawnValues[enemy].minWave <= waveCount && spawnValues[enemy].value <= remainingInt)
                    {
                        // Force a spawn if it's their intro wave
                        if (spawnValues[enemy].minWave == waveCount)
                        {
                            SpawnEnemy(enemy);
                            remainingInt -= spawnValues[enemy].value;    
                        }

                        spawnable.Add(enemy);
                    }
                }

                while (remainingInt >= minIntensity && spawnable.Count > 0) // This must be min value of spawn values
                {
                    int index = rand.Next() % spawnable.Count;
                    EnemyType candidate = spawnable[index];
                    if (spawnValues[candidate].value <= remainingInt)
                    {
                        SpawnEnemy(candidate);
                        remainingInt -= spawnValues[candidate].value;
                    }
                    else
                    {
                        spawnable.RemoveAt(index);
                    }
                }

                intensity += intensityRamping;
                waveCount++;
                timeSinceLastWave = 0;
            }
        }


// #if DEBUG
//         if (Input.IsActionJustPressed("debug_1"))
//             SpawnEnemy(EnemyType.ChaserBase);
    
//         if (Input.IsActionJustPressed("debug_2"))
//             SpawnEnemy(EnemyType.CrawlerBasic);
            
//         if (Input.IsActionJustPressed("debug_3"))
//             SpawnEnemy(EnemyType.TumorStatic);

//         if (Input.IsActionJustPressed("debug_4"))
//             SpawnEnemy(EnemyType.JellyfishPregnant);
// #endif // #if DEBUG
    }

    private void TickEnemies(float delta)
    {
        // Add in queued enemies
        enemies.UnionWith(queuedEnemies);
        queuedEnemies.Clear();
        
        foreach (Enemy enemy in enemies)
        {
            enemy.Tick(delta);
        }

        // Cleanup of dead enemies
        garbageEnemies.Clear();
        foreach (Enemy enemy in enemies)
        {
            enemy.CheckDead();

            if (!enemy.InPlay())
            {
                garbageEnemies.Add(enemy);
            }
        }
        foreach (Enemy garbageEnemy in garbageEnemies)
        {
            enemies.Remove(garbageEnemy);
            garbageEnemy.QueueFree();
        }
    }

    // TODO: Have some legality checks
    public static Enemy RequestEnemy(EnemyType enemyType)
    {
        if (Instance != null)
            return Instance.SpawnEnemy(enemyType);
        return null;
    }

    private Enemy SpawnEnemy(EnemyType enemyType)
    {
        PackedScene scene = GetPrefab(enemyType);
        if (scene != null)
        {
            Enemy newEnemy = scene.Instance<Enemy>();
            newEnemy.GlobalPosition = newEnemy.GetSpawnpoint();
            newEnemy.xpWorth = GetXPWorth(enemyType);
            GameManager.WorldRoot.AddChild(newEnemy);

            return newEnemy;
        }

        return null;
    }

    private Enemy SpawnRandomBoss()
    {
        EnemyType bossType = bossEnemies[rand.Next() % bossEnemies.Count];
        return SpawnEnemy(bossType);
    }

    public void ConsoleSpawnEnemy(string enemyName)
    {
        if (Enum.TryParse<EnemyType>(enemyName, true, out EnemyType result))
        {
            SpawnEnemy(result);
            Logger.Log($"Spawned enemy {enemyName}", LogLevel.info);
        }
        else
        {
            Logger.Log($"No enemy named {enemyName}", LogLevel.warn);
        }
    }

    private PackedScene GetPrefab(EnemyType enemyType)
    {
        if (enemyPrefabs.ContainsKey(enemyType))
            return enemyPrefabs[enemyType];

        if (prefabPaths.ContainsKey(enemyType))
        {
            PackedScene scene = GD.Load<PackedScene>(prefabPaths[enemyType]);
            if (scene != null)
            {
                enemyPrefabs[enemyType] = scene;
                return scene;
            }
        }

        Logger.Log($"Enemy type {enemyType} has no set prefabs", LogLevel.error);
        return null;
    }

    private int GetXPWorth(EnemyType enemyType)
    {
        if (xpValues.ContainsKey(enemyType))
            return xpValues[enemyType];

        Logger.Log($"Enemy type {enemyType} has no xp data", LogLevel.error);
        return 0;
    }

    // Checks that xp and prefabs are all valid
    public void VerifyData()
    {
        foreach (EnemyType enemyType in Enum.GetValues(typeof(EnemyType)))
        {
            GetPrefab(enemyType);

            if (!xpValues.ContainsKey(enemyType))
                Logger.Log($"Enemy type {enemyType} missing xp value.", LogLevel.error);
        }

        int minVal = int.MaxValue;
        foreach (EnemyType enemyType in spawnValues.Keys)
        {
            minVal = Math.Min(spawnValues[enemyType].value, minIntensity);

        }

        if (minVal > minIntensity)
            Logger.Log($"minIntensity is set to {minIntensity}, but min value is {minVal}");
    }
}