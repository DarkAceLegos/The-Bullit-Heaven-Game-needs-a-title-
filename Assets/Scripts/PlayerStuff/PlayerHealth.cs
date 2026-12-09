using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Playables;

public class PlayerHealth : NetworkBehaviour
{
    private static readonly Dictionary<ulong, PlayerHealth> allPlayers = new();
    public static Dictionary<ulong, PlayerHealth> _allPlayers => allPlayers;

    //private static readonly Dictionary<ulong, PlayerHealth> serverAllPlayers = new();

    public event EventHandler<OnHeathChangeEventArgs> OnHeathChange;
    public class OnHeathChangeEventArgs :EventArgs
    {
        public int heathChange;
    }

    public event EventHandler<OnPlayerDied> onPlayerDied_Local;

    public class OnPlayerDied : EventArgs { public PlayerStateManager playerStateManager; }

    public static Action<ulong> onPlayerDied;

    [SerializeField] private int maxHeath = 100;
    [SerializeField] private int currentHeath = 100;
    private ulong playerId;

    private PlayerStateManager playerStateManager;

    [SerializeField] private float healthRegenCooldown = 10f;
    private float lastHealTime;

    public int GetMaxHeath() {  return maxHeath; }
    public int GetCurrentHeath() { return currentHeath; }
    public bool isDowned => currentHeath <= 0;

    [RuntimeInitializeOnLoadMethod]
    private static void Clear() {  allPlayers.Clear(); }

    private void Awake()
    {
        Player.OnAnyPlayerSpawned += Player_OnAnyPlayerSpawned;
    }

    private void Start()
    {
        Player.LoaclInstance.TryGetComponent<PlayerStateManager>(out PlayerStateManager playerState);

        Debug.Log(playerState.GetCurrentState());

        playerStateManager = playerState;
    }

    private void FixedUpdate()
    {
        if (!IsOwner) { return; }

        if(Time.time > healthRegenCooldown + lastHealTime)
        {
            changeHealth((int)(Player.LoaclInstance.playerHealthRegen * Player.LoaclInstance.percentagePlayerHealthRegen));

            lastHealTime = Time.time;
        }
    }

    private void Player_OnAnyPlayerSpawned(object sender, Player.OnAnyPlayerSpawnedEventArgs e)
    {
        AddPlayerHealthToThePlayerHealthListAllPlayersRpc(e.clientId);
        playerId = e.clientId;
    }

    [Rpc(SendTo.Server)]
    private void AddPlayerHealthToThePlayerHealthListAllPlayersRpc(ulong playerId) // could use ServerRpcParams serverRpcParams = default
    {
        allPlayers[playerId] = this; // playerId could be serverRpcParam.Receive.SenderClientId

        //Debug.Log("added " + playerId + " to the list");

        foreach (var player in allPlayers.ToArray()) 
        {
            player.Value.transform.parent.TryGetComponent<NetworkObject>(out NetworkObject component);

            SyncPlayerListRpc(player.Key, component);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SyncPlayerListRpc(ulong playerId, NetworkObjectReference playersHealth)
    {
        playersHealth.TryGet(out NetworkObject playerHealthObject);

        PlayerHealth playerHealth = playerHealthObject.GetComponentInChildren<PlayerHealth>();

        allPlayers[playerId] = playerHealth;

        //Debug.Log(allPlayers.Count);
    }

    public void changeHealth(int heathChange)
    {
        if(!IsOwner) return;
        if (maxHeath != (int)((100 + Player.LoaclInstance.additiveMaxHealthModifier) * Player.LoaclInstance.percentageMaxHealthModifier)) // find a better spot
        {
            maxHeath = (int)((maxHeath + Player.LoaclInstance.additiveMaxHealthModifier) * Player.LoaclInstance.percentageMaxHealthModifier);
            currentHeath = maxHeath;
        }


        currentHeath = Mathf.Clamp(currentHeath + heathChange, 0, maxHeath);

        HealthBar.Instance.HealthChange(currentHeath);

        OnHeathChange?.Invoke(this, new OnHeathChangeEventArgs
        {
            heathChange = currentHeath, //the event to have health bar lisin to
        });

        if (currentHeath == 0)
        {
            foreach (ItemList i in GetComponentInParent<Player>().items)
            {
                i.item.OnPlayerDie(GetComponentInParent<Player>(), i.stacks);
            }
        }

        ShowHeathChangeRpc(currentHeath);        

        //Debug.Log(currentHeath);

        if (currentHeath == 0)
        {
                Die();
        }
        //*/
    }

    private void Die()
    {
        onPlayerDied_Local?.Invoke(this, new OnPlayerDied
        {
            playerStateManager = playerStateManager
        });

        Debug.Log("You are down");
    }

    public void setHeath(int newHeath)
    {
        if(!IsOwner) { return; }

        currentHeath = newHeath;

        OnHeathChange?.Invoke(this, new OnHeathChangeEventArgs
        {
            heathChange = newHeath
        });

        ShowHeathChangeRpc(currentHeath);
    }

    [Rpc(SendTo.Everyone)]
    private void ShowHeathChangeRpc(int heath)
    {
        currentHeath = heath;

        if (currentHeath == 0)
        {
            onPlayerDied?.Invoke(playerId); //might not do
        }
    }

    public override void OnDestroy()
    {
        Player.OnAnyPlayerSpawned -= Player_OnAnyPlayerSpawned;
        if (IsOwner)
        {
            Clear();
        }
    }
}
