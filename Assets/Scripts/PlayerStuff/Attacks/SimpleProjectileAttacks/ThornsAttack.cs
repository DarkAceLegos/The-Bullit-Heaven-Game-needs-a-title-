using Unity.Netcode;
using UnityEngine;

public class ThornsAttack : Attack
{
    [SerializeField] private GameObject proj;
    //[SerializeField] private Collider2D range;

    //[SerializeField] private List<EnemyHealth> enemyHealths;

    private BasicAttackData.LevelData levelData;
    private float lastCast;
    private bool hasPlayerItems = false;

    protected override void OnInitialize()
    {
        var basicAttackData = (BasicAttackData)data;

        //Debug.Log(basicAttackData);

        levelData = basicAttackData.GetLevelData(level);

        //range.transform.localScale = levelData.speed;

        transform.root.TryGetComponent<Player>(out Player player);

        if (level == basicAttackData.maxLevel)
        {
            UnlockLevels(player, basicAttackData);
        }

        if (level == 0)
        {
            AltProjFire360 onHitTester = new AltProjFire360();
            ThornProjOnHitEffect thornProjOnHitEffect = new ThornProjOnHitEffect();
            items.Add(new ItemList(onHitTester, onHitTester.GiveName(), 1));
            player.items.Add(new ItemList(thornProjOnHitEffect, thornProjOnHitEffect.GiveName(), 1));
        }
    }

    public override void Tick(NetworkObject player, int Direction = 0, bool skipCooldown = false)
    {
        //Debug.Log("in the tick");

        ulong playerId = player.OwnerClientId;

        PlayerHealth._allPlayers[playerId].transform.root.TryGetComponent<Player>(out var player1);

        /*if (enemyHealths.Count == 0)
        {
            return;
        }*/

        if (!hasPlayerItems)
        {
            foreach (ItemList item in player1.items)
            {
                items.Add(item);
            }
            hasPlayerItems = true;
        }

        BasicAttackData.LevelData usedLevelData = levelData;

        foreach (ItemList i in items)
        {
            usedLevelData = i.item.BasicAttackDataMod(player1, i.stacks, levelData); // need to add to rest
        }

        if (!skipCooldown)
        {
            if (lastCast + usedLevelData.cooldown > Time.time) { return; }
            lastCast = Time.time;
        }

        foreach (ItemList i in items)
        {
            i.item.OnCast(player1, i.stacks); // need to add to rest
        }

        for (int i = 0; i < (usedLevelData.projCount + player1.additiveProjectileModifier); i++)
        {
            Vector3 direction = Random.insideUnitSphere * 360;

            direction.x = 0;
            direction.y = 0;

            var startLocal = player.transform.position;

            foreach (ItemList j in items)
            {
                proj = j.item.AttackChangeProj(player1, j.stacks, proj);
                direction = j.item.AttackDirectionMod(player1, j.stacks, direction, usedLevelData.projCount + player1.additiveProjectileModifier, i);
                startLocal = j.item.AttackStartLocationMod(player1, j.stacks, startLocal, usedLevelData.projCount + player1.additiveProjectileModifier, i);
            }

            foreach (ItemList j in items)
            {
                j.item.AttackDirectionMod(player1, j.stacks, direction, usedLevelData.projCount + player1.additiveProjectileModifier, i);
            }

            NetworkObject enemyNetworkObject = NetworkObjectPool.Singleton.GetNetworkObject(proj, startLocal, Quaternion.Euler(direction));

            enemyNetworkObject.GetComponent<Proj>().Initialize(playerId, levelData.damage, levelData.speed, levelData.area, items);//*/
            enemyNetworkObject.GetComponent<Proj>().prefab = proj;

            enemyNetworkObject.Spawn(true);

            /*var proj1 = Instantiate(proj, player.transform.position, direction);
            proj1.GetComponent<NetworkObject>().Spawn(true);
            proj1.Initialize(playerId, levelData.damage, levelData.speed);//*/
        }
    }

    private void UnlockLevels(Player player, BasicAttackData basicAttackData)
    {
        foreach (SerializableAttackCard card in Player.LoaclInstance.playerMetas.attackCardDeck)
        {
            Debug.Log(card);

            if (card.attackId == basicAttackData.attackId)
            {
                foreach (string attackToAdd in card.addIfMax)
                {
                    GameManager.Instance.allAttacks.TryGetValue(attackToAdd, out AttackData attack);
                    player.allAttacksPlayerUnlocked.Add(attack);
                }
            }
        }
    }
}
