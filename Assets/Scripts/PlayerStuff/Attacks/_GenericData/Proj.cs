using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public abstract class Proj : NetworkBehaviour
{
    [SerializeField] protected float damage;
    [SerializeField] protected float speed;
    [SerializeField] protected float duration;
    [SerializeField] protected float area;
    [SerializeField] protected Rigidbody2D rb;    

    [SerializeField] protected float lifeTime;

    [SerializeField] public GameObject prefab;

    public List<ItemList> items = new List<ItemList>();
    public Player _player;

    private void Awake()
    {
        TryGetComponent(out rb);
    }

    //Need to get when it spawns
    public override void OnNetworkSpawn()
    {
        enabled = IsOwner;
    }

    public abstract void Initialize(ulong playerId, int damage1, float speed1, float area1, List<ItemList> _items, float duration1 = 1f);

    private void Update()
    {
        if (!IsOwner) { return; }

        lifeTime += Time.deltaTime;
        if (lifeTime >= duration)
        {
            Die();
        }
    }

    /*private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsOwner) return;

        if (!collision.transform.TryGetComponent(out EnemyHealth enemyHealth)) //|| !enemyHealth.IsOwner)
        { return; }

        foreach (ItemList i in items)
        {
            i.item.OnHit(_player, enemyHealth, prefab, i.stacks);
        }

        enemyHealth.DamageEnemy(damage);

        //hit enemy -> deal Damage 
    }*/

    private void Die()
    {
        foreach (ItemList i in items)
        {
            i.item.OnDestroyed(_player, i.stacks);
        }

        NetworkObject.Despawn(false);

        NetworkObjectPool.Singleton.ReturnNetworkObject(NetworkObject, prefab);
    }
}
