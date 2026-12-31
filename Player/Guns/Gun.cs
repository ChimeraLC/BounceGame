using Godot;
using System;

public enum DamageType
{
    Ballistic
}

public abstract class Gun
{
    protected int remainingAmmo;
    protected float reloadTime;
    protected int maxAmmoBase = 6;
    protected int ammoReload = 2;

    public bool heldWeapon {protected set; get; }
    public virtual bool CanFire() {return reloadTime <= 0 && remainingAmmo > 0;}

    public abstract void Fire( Player firingPlayer, Vector2 aimDirection, float delta );
    public virtual void ReleaseFire() {}

    public virtual string GetName() { return "Invalid"; }

    public virtual void TickGun( Player firingPlayer, Vector2 aimDirection, FakeGun fakeGun, float delta)
    {
        reloadTime = Mathf.Max(0, reloadTime - delta);

        if (aimDirection.x > 0)
        {
            fakeGun.Scale = Consts.scaleNormal;
            fakeGun.Rotation = Mathf.Atan(aimDirection.y / aimDirection.x);
        }
        else
        {
            fakeGun.Scale = Consts.scaleFlipX;
            fakeGun.Rotation = Mathf.Atan(aimDirection.y / aimDirection.x);
        }
    }

    public virtual int GetMaxAmmo()
    {
        return (int) (maxAmmoBase * (UpgradeTracker.StaticHasUpgrade(Upgrade.MoreAmmo) ? 1.5f : 1));
    }

    public virtual void Reload(Player player)
    {
        int reloadAmount = (int) Math.Ceiling(ammoReload * (1f + 
        player.upgradeTracker.GetUpgradeCount(Upgrade.Reload) * 0.5f));

        remainingAmmo = Mathf.Min(remainingAmmo + reloadAmount, GetMaxAmmo());
    }

    public virtual void FullReload(Player player) { remainingAmmo = GetMaxAmmo(); }

    protected virtual void FireBullet( Player firingPlayer, Vector2 aimDirection )
    {
        (float hitDist, bool hitWall) = GetShotEnd(firingPlayer, firingPlayer.Position, aimDirection);

        ParticleLayer.DrawGunTracer(firingPlayer.Position, firingPlayer.Position + hitDist * aimDirection);

        CollisionManager.ForEachHitboxRayhit(firingPlayer.Position, aimDirection, HitboxOwnerType.Enemy,
            (distance, hitboxOwner) =>
        {
            if (distance <= hitDist && hitboxOwner is Enemy hitEnemy )
            {
                ParticleLayer.RequestHitParticle(firingPlayer.Position + aimDirection * distance);
                hitEnemy.TakeDamage(1.0f * firingPlayer.GetDamageModifier());
            }
        });

        if (hitWall)
            ParticleLayer.RequestHitParticle(firingPlayer.Position + aimDirection * hitDist);
    }

    public virtual void TickGunPassive( float delta )
    {
        reloadTime = Mathf.Max(0, reloadTime - delta / 2);
    }

    public virtual void DrawPreview( Player player, Vector2 aimDirection )
    {
        if (CanFire())
        {
            DrawPreviewLine( player, player.Position, aimDirection);
        }
    }

    public bool BulletBlocking(HitboxOwner owner)
    {
        if (owner is Enemy enemy)
            return enemy.blocksBullets;
        return true;
    }

    // Gets endpoint of fired shot; true if it hit a wall
    protected virtual (float dist, bool hitWall) GetShotEnd(Player player, Vector2 position, Vector2 aimDirection)
    {
        (float firstHit, _) = CollisionManager.GetFirstCollisionRayhit(position, aimDirection);

        if (!player.upgradeTracker.HasUpgrade(Upgrade.Pierce))
        {
            (float secondHit, _, _) = CollisionManager.GetFirstHitboxRayhit(position, aimDirection, HitboxOwnerType.Enemy, BulletBlocking);
            if (secondHit >= 0)
                return (secondHit, false);
        }

        return (firstHit, true);
    }

    protected virtual void DrawPreviewLine( Player player, Vector2 position, Vector2 aimDirection, int width = 2)
    {
        float shotEnd = GetShotEnd(player, position, aimDirection).dist;
        player.DrawLine(Vector2.Zero, aimDirection * shotEnd, Consts.colorLight, width);        
    }

    public virtual void DisplayAmmo( Control owner, Vector2 centerPosition ) {}
}
