using Godot;
using System;

public class Pistol : Gun
{
    public Pistol()
    {
        remainingAmmo = 6;
        ammoReload = 2;
        maxAmmoBase = 6;
    }
    public override string GetName() { return "Revolver"; }

    public override void Fire( Player firingPlayer, Vector2 aimDirection, float delta )
    {
        firingPlayer.ImpulseVelocity(aimDirection * -250);

        remainingAmmo -= 1;
        reloadTime = 0.5f;
        if (remainingAmmo <= 0)
        {
            
        }

        // Deal damage
        FireBullet(firingPlayer, aimDirection);
    }

    private Vector2 bulletSize = new Vector2(16, 16);

    public override void DisplayAmmo(Control owner, Vector2 centerPosition)
    {
        for (int i = 0; i < remainingAmmo; i++)
        {
            float angle = i * 2 * Mathf.Pi / GetMaxAmmo() - Mathf.Pi / 2 ;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 30;

            owner.DrawRect(new Rect2(centerPosition + offset - bulletSize / 2, bulletSize), Consts.colorDark);
        }
    }
}