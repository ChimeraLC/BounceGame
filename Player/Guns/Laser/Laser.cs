using System;
using System.Collections.Generic;
using Godot;

public class Laser : Gun
{
    float remainingCharge;
    float minCharge = 0.5f;
    float maxChargeBase = 5;
    private bool isFiring = false;
    public Laser()
    {
        remainingCharge = GetMaxCharge();
        
        heldWeapon = true;
    }

    public override string GetName() { return "Laser"; }

    public override void TickGunPassive(float delta)
    {
        base.TickGunPassive(delta);
        
        remainingCharge = Mathf.Min(remainingCharge + delta, GetMaxCharge());
    }

    public override void TickGun(Player firingPlayer, Vector2 aimDirection, FakeGun fakeGun, float delta)
    {
        base.TickGun(firingPlayer, aimDirection, fakeGun, delta);
             
        if (!isFiring)
        {
            remainingCharge = Mathf.Min(remainingCharge + delta, GetMaxCharge());
            ParticleLayer.UpdateLaserParticles(new Vector2[]{});
        }
    }

    public override void Reload(Player player)
    {
        float reloadAmount = GetMaxCharge() / 2 * (1 + 
        player.upgradeTracker.GetUpgradeCount(Upgrade.Reload) * 0.5f);

        remainingCharge = Mathf.Min(remainingCharge + reloadAmount, GetMaxCharge());
    }

    public override void FullReload(Player player)
    {
        remainingCharge = GetMaxCharge();
    }

    public virtual float GetMaxCharge()
    {
        return maxChargeBase * (UpgradeTracker.StaticHasUpgrade(Upgrade.MoreAmmo) ? 1.5f : 1);
    }

    public override bool CanFire()
    {
        return (isFiring && remainingCharge > 0) || remainingCharge > minCharge;
    }

    public override void DrawPreview(Player player, Vector2 aimDirection)
    {
        if (CanFire())
        {
            Vector2 position = player.Position;
            Vector2 originalPosition = Vector2.Zero;
            for (int i = 0; i < (player.upgradeTracker.HasUpgrade(Upgrade.LaserBounce) ? 2 : 1); i++)
            {
                (float shotEnd, CollisionObstacle coll) = CollisionManager.GetFirstCollisionRayhit(position, aimDirection);

                Vector2 bounceAim = (coll is VertAxisCollision) ? new Vector2(-aimDirection.x, aimDirection.y) : new Vector2(aimDirection.x, -aimDirection.y); 

                if (!player.upgradeTracker.HasUpgrade(Upgrade.Pierce))
                {
                    (float secondHit, _, Hitbox hitbox) = CollisionManager.GetFirstHitboxRayhit(position, aimDirection, HitboxOwnerType.Enemy, BulletBlocking);
                    if (secondHit >= 0)
                    {
                        shotEnd = secondHit;
                        bounceAim = hitbox.GetNormal(position + aimDirection * secondHit);
                        bounceAim = aimDirection - 2 * aimDirection.Dot(bounceAim) * bounceAim;
                    }
                }

                player.DrawLine(originalPosition, position - player.Position + aimDirection * shotEnd, Consts.colorLight, isFiring ? 6 : 1);
                position += aimDirection * shotEnd;
                aimDirection = bounceAim;
                originalPosition = position - player.Position;
                position += aimDirection * 5; // Move slightly to prevent inhitting
            }
        }
    }

    public override void Fire(Player firingPlayer, Vector2 aimDirection, float delta)
    {
        isFiring = true;

        firingPlayer.ImpulseVelocity(aimDirection * -250 * delta);

        remainingCharge = Mathf.Max(0, remainingCharge - delta);

        List<Vector2> hitpositions = new List<Vector2>();

        Vector2 position = firingPlayer.Position;
        Vector2 originalPosition = Vector2.Zero;
        for (int i = 0; i < (firingPlayer.upgradeTracker.HasUpgrade(Upgrade.LaserBounce) ? 2 : 1); i++)
        {
            (float shotEnd, CollisionObstacle coll) = CollisionManager.GetFirstCollisionRayhit(position, aimDirection);
            bool hitWall = true;
            Vector2 bounceAim = (coll is VertAxisCollision) ? new Vector2(-aimDirection.x, aimDirection.y) : new Vector2(aimDirection.x, -aimDirection.y); 

            if (!firingPlayer.upgradeTracker.HasUpgrade(Upgrade.Pierce))
            {
                (float secondHit, _, Hitbox hitbox) = CollisionManager.GetFirstHitboxRayhit(position, aimDirection, HitboxOwnerType.Enemy, BulletBlocking);
                if (secondHit >= 0)
                {
                    hitWall = false;
                    shotEnd = secondHit;
                    bounceAim = hitbox.GetNormal(position + aimDirection * secondHit);
                    bounceAim = aimDirection - 2 * aimDirection.Dot(bounceAim) * bounceAim;
                }
            }

            CollisionManager.ForEachHitboxRayhit(position, aimDirection, HitboxOwnerType.Enemy,
                (distance, hitboxOwner) =>
            {
                if (distance <= shotEnd && hitboxOwner is Enemy hitEnemy )
                {
                    hitpositions.Add(firingPlayer.Position + aimDirection * distance);
                    hitEnemy.TakeDamage(1.0f * firingPlayer.GetDamageModifier() * delta);
                }
            });

            position += aimDirection * shotEnd;
            
            if (hitWall)
                hitpositions.Add(position);

            aimDirection = bounceAim;
            originalPosition = position - firingPlayer.Position;
            position += aimDirection * 5; // Move slightly to prevent inhitting
        }

        ParticleLayer.UpdateLaserParticles(hitpositions.ToArray());
    }
    
    public override void ReleaseFire()
    {
        isFiring = false;
    }


    private Vector2 bulletShape = new Vector2(60, 80);
    // TODO: Update display when having moreAmmo
    public override void DisplayAmmo(Control owner, Vector2 centerPosition)
    {
        owner.DrawRect(new Rect2(centerPosition - bulletShape / 2 +
            Vector2.Down * (bulletShape.y * (1 - remainingCharge / GetMaxCharge())), new Vector2(bulletShape.x, bulletShape.y * remainingCharge / GetMaxCharge())), Consts.colorDark);
    }
}