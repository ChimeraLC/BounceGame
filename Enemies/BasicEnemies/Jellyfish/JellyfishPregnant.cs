using Godot;

// Version of the jellyfish that spawns ticks on death
public class JellyfishPregnant : Jellyfish
{
    float age = 0;
    protected override void OnDeath()
    {
        base.OnDeath();

        int tickCount = Utils.RandRange(3, 5);

        float divideAngle = 2 * Mathf.Pi / tickCount;
        for (int i = 0; i < tickCount; i++)
        {
            Enemy newEnemy = EnemyManager.RequestEnemy(EnemyType.TickEnemy);
            if (newEnemy is TickEnemy newTick)
            {
                newTick.Initialize(Position, Utils.AngleToVec(
                    divideAngle * i + Utils.RandRange(0, Mathf.Pi)
                ));
            }
        }
    }

    protected override void TickAnimation(float delta)
    {
        base.TickAnimation(delta);
        age += delta * 3;
        bodyNode.Scale = 1.5f * (1 + Mathf.Max(0, Mathf.Cos(age) - 0.8f) / 2) * Vector2.One;
    }
}