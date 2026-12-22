using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ThornsAttackProj : Proj
{
    public override void Initialize(ulong playerId, int damage1, float speed1, float area1, List<ItemList> _items, float duration1 = 1)
    {
        lifeTime = 0;
        transform.localScale = Vector3.one;

        PlayerHealth._allPlayers[playerId].transform.root.TryGetComponent<Player>(out var player);
        _player = player;

        damage = (float)((damage1 + player.additiveDamageModifier) * player.percentageDamageModifier);
        speed = (speed1 + (speed1 * player.additiveProjectileSpeed)) * player.percentageProjectileSpeed;
        duration = (duration1 + (duration1 * player.additiveDuration)) * player.percentageDuration;
        //area = (area1 + (area1 * player.additiveAreaModifier)) * player.percentageAreaModifier;
        //attackInterval = .5f / player.percentageCooldownModifier;
        //transform.localScale = transform.localScale * area;
        //rb.linearVelocity = Random.insideUnitCircle * speed;
        //Debug.Log(transform.localScale);

        rb.linearVelocity = speed * transform.up;
    }
}
