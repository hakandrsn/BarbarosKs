namespace BarbarosKs.WebAPI.Redis
{
    /// <summary>
    /// MMO oyunu için Redis key pattern'leri ve naming convention'ları
    /// Merkezi key yönetimi ile tutarlılık ve organizasyon sağlar
    /// </summary>
    public static class RedisKeyManager
    {
        #region Player & Session Keys
        
        /// <summary>
        /// Player session: player:session:{playerId}
        /// </summary>
        public static string GetPlayerSessionKey(Guid playerId) => $"player:session:{playerId}";
        
        /// <summary>
        /// Active players on server: server:players:{serverId}
        /// </summary>
        public static string GetServerPlayersKey(string serverId) => $"server:players:{serverId}";
        
        /// <summary>
        /// Player current location: player:location:{playerId}
        /// </summary>
        public static string GetPlayerLocationKey(Guid playerId) => $"player:location:{playerId}";
        
        /// <summary>
        /// Player active cannonball: player:active:cannonball:{playerId}
        /// </summary>
        public static string GetPlayerActiveCannonballKey(Guid playerId) => $"player:active:cannonball:{playerId}";
        
        /// <summary>
        /// Player cannonball inventory: player:cannonball:inventory:{playerId}
        /// </summary>
        public static string GetPlayerCannonballInventoryKey(Guid playerId) => $"player:cannonball:inventory:{playerId}";
        
        #endregion

        #region Ship Keys
        
        /// <summary>
        /// Ship calculated stats: ship:stats:{shipId}
        /// </summary>
        public static string GetShipStatsKey(Guid shipId) => $"ship:stats:{shipId}";
        
        /// <summary>
        /// Ship general state for spawn/init (position, rotation, basic state): ship:state:{shipId}
        /// </summary>
        public static string GetShipStateKey(Guid shipId) => $"ship:state:{shipId}";
        
        /// <summary>
        /// Ship current data (position, combat state): ship:data:{shipId}
        /// </summary>
        public static string GetShipCombatStateKey(Guid shipId) => $"ship:combat-state:{shipId}";
        
        /// <summary>
        /// Ship ammo state: ship:ammo:{shipId}
        /// </summary>
        public static string GetShipAmmoKey(Guid shipId) => $"ship:ammo:{shipId}";
        
        /// <summary>
        /// Ship abilities state: ship:abilities:{shipId}
        /// </summary>
        public static string GetShipAbilitiesKey(Guid shipId) => $"ship:abilities:{shipId}";
        
        /// <summary>
        /// Active ships in region: region:ships:{regionId}
        /// </summary>
        public static string GetRegionShipsKey(string regionId) => $"region:ships:{regionId}";
        
        #endregion

        #region Item & Equipment Keys
        
        /// <summary>
        /// All equipment items: items:equipment
        /// </summary>
        public static string GetEquipmentItemsKey() => "items:equipment";
        
        /// <summary>
        /// All consumable items: items:consumable
        /// </summary>
        public static string GetConsumableItemsKey() => "items:consumable";
        
        /// <summary>
        /// All quest items: items:quest
        /// </summary>
        public static string GetQuestItemsKey() => "items:quest";
        
        /// <summary>
        /// All trade items: items:trade
        /// </summary>
        public static string GetTradeItemsKey() => "items:trade";
        
        /// <summary>
        /// Specific item by code: item:{itemCode}
        /// </summary>
        public static string GetItemKey(int itemCode) => $"item:{itemCode}";
        
        #endregion

        #region Cannonball Keys
        
        /// <summary>
        /// All cannonball types: cannonballs:types
        /// </summary>
        public static string GetCannonballTypesKey() => "cannonballs:types";
        
        /// <summary>
        /// Cannonball stats by code: cannonball:stats:{cannonballCode}
        /// </summary>
        public static string GetCannonballStatsKey(int cannonballCode) => $"cannonball:stats:{cannonballCode}";
        
        /// <summary>
        /// Specific cannonball type: cannonball:{cannonballCode}
        /// </summary>
        public static string GetCannonballKey(int cannonballCode) => $"cannonball:{cannonballCode}";
        
        #endregion

        #region Crew Keys
        
        /// <summary>
        /// All crew types: crew:types
        /// </summary>
        public static string GetCrewTypesKey() => "crew:types";
        
        /// <summary>
        /// Specific crew type: crew:{crewTypeId}
        /// </summary>
        public static string GetCrewTypeKey(int crewTypeId) => $"crew:{crewTypeId}";
        
        #endregion

        #region World & NPC Keys
        
        /// <summary>
        /// NPCs in region: world:npcs:{regionId}
        /// </summary>
        public static string GetRegionNPCsKey(string regionId) => $"world:npcs:{regionId}";
        
        /// <summary>
        /// Monsters in region: world:monsters:{regionId}
        /// </summary>
        public static string GetRegionMonstersKey(string regionId) => $"world:monsters:{regionId}";
        
        /// <summary>
        /// Bosses in region: world:bosses:{regionId}
        /// </summary>
        public static string GetRegionBossesKey(string regionId) => $"world:bosses:{regionId}";
        
        /// <summary>
        /// World event data: world:events:{eventId}
        /// </summary>
        public static string GetWorldEventKey(Guid eventId) => $"world:events:{eventId}";
        
        #endregion

        #region Server & System Keys
        
        /// <summary>
        /// Server heartbeat: server:heartbeat:{serverId}
        /// </summary>
        public static string GetServerHeartbeatKey(string serverId) => $"server:heartbeat:{serverId}";
        
        /// <summary>
        /// Global game statistics: global:stats
        /// </summary>
        public static string GetGlobalStatsKey() => "global:stats";
        
        /// <summary>
        /// Active servers list: servers:active
        /// </summary>
        public static string GetActiveServersKey() => "servers:active";
        
        /// <summary>
        /// Combat state: combat:state:{combatId}
        /// </summary>
        public static string GetCombatStateKey(Guid combatId) => $"combat:state:{combatId}";
        
        #endregion

        #region Temporary Data Keys
        
        /// <summary>
        /// Temporary player action: temp:action:{playerId}
        /// </summary>
        public static string GetTempPlayerActionKey(Guid playerId) => $"temp:action:{playerId}";
        
        /// <summary>
        /// Temporary world sync data: temp:sync:{syncId}
        /// </summary>
        public static string GetTempSyncKey(Guid syncId) => $"temp:sync:{syncId}";
        
        #endregion

        #region Server Keys
        
        /// <summary>
        /// Server information: server:info:{serverId}
        /// </summary>
        public static string GetServerInfoKey(string serverId) => $"server:info:{serverId}";
        
        /// <summary>
        /// Server load balancing data: server:load:{serverId}
        /// </summary>
        public static string GetServerLoadKey(string serverId) => $"server:load:{serverId}";
        
        /// <summary>
        /// Server status: server:status:{serverId}
        /// </summary>
        public static string GetServerStatusKey(string serverId) => $"server:status:{serverId}";
        
        #endregion

        #region Channel Names
        
        /// <summary>
        /// Combat events channel
        /// </summary>
        public static string CombatEventsChannel => "channel:combat:events";
        
        /// <summary>
        /// Player actions channel
        /// </summary>
        public static string PlayerActionsChannel => "channel:player:actions";
        
        /// <summary>
        /// Ship position updates channel
        /// </summary>
        public static string ShipPositionChannel => "channel:ship:position";
        
        /// <summary>
        /// Server events channel
        /// </summary>
        public static string ServerEventsChannel => "channel:server:events";
        
        /// <summary>
        /// World events channel
        /// </summary>
        public static string WorldEventsChannel => "channel:world:events";
        
        #endregion

        #region Utility Methods
        
        /// <summary>
        /// Tüm ship ile ilgili key'leri getirir
        /// </summary>
        public static string[] GetAllShipKeys(Guid shipId)
        {
            return
            [
                GetShipStatsKey(shipId),
                GetShipStateKey(shipId),
                GetShipCombatStateKey(shipId),
                GetShipAmmoKey(shipId),
                GetShipAbilitiesKey(shipId)
            ];
        }
        
        /// <summary>
        /// Tüm player ile ilgili key'leri getirir
        /// </summary>
        public static string[] GetAllPlayerKeys(Guid playerId)
        {
            return
            [
                GetPlayerSessionKey(playerId),
                GetPlayerLocationKey(playerId),
                GetPlayerActiveCannonballKey(playerId),
                GetPlayerCannonballInventoryKey(playerId),
                GetTempPlayerActionKey(playerId)
            ];
        }
        
        /// <summary>
        /// Region ile ilgili tüm key'leri getirir
        /// </summary>
        public static string[] GetAllRegionKeys(string regionId)
        {
            return
            [
                GetRegionShipsKey(regionId),
                GetRegionNPCsKey(regionId),
                GetRegionMonstersKey(regionId),
                GetRegionBossesKey(regionId)
            ];
        }
        
        #endregion
    }
} 