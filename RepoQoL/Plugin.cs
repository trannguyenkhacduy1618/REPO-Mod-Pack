using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RepoQoL
{
    [BepInPlugin("dev.repoqol", "RepoQoL", "3.9.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal static ManualLogSource Log;

        // ---- Combat ------------------------------------------------------
        public static ConfigEntry<bool> InfiniteAmmo;
        public static ConfigEntry<bool> InfiniteBattery;
        public static ConfigEntry<bool> InfiniteEnergy;
        public static ConfigEntry<int> ShotgunMultiplier;
        public static ConfigEntry<bool> ShotgunOneShot;

        // ---- Shop --------------------------------------------------------
        public static ConfigEntry<bool> MoreShopItems;
        public static ConfigEntry<int> ShopItems;
        public static ConfigEntry<int> ShopConsumables;
        public static ConfigEntry<int> ShopUpgrades;
        public static ConfigEntry<int> ShopHealthPacks;

        // ---- Enemies -----------------------------------------------------
        public static ConfigEntry<bool> MonsterHealthBars;
        public static ConfigEntry<bool> DropAnyItem;
        public static ConfigEntry<int> DropChance;
        public static ConfigEntry<bool> SpawnGuard;
        public static ConfigEntry<int> MinTruckDistance;
        public static ConfigEntry<bool> NoPlayerRoomSpawn;

        // ---- Orbs --------------------------------------------------------
        public static ConfigEntry<bool> NoOrbLimit;
        public static ConfigEntry<bool> NoOrbExplosion;

        // ---- Cosmetics (coin boxes for skin pieces) ----------------------
        public static ConfigEntry<bool> MoreCosmeticBoxes;
        public static ConfigEntry<int> CosmeticBoxMultiplier;
        public static ConfigEntry<int> CosmeticTokenMultiplier;
        public static ConfigEntry<bool> ShowCosmeticMarkers;
        public static ConfigEntry<bool> ShowCosmeticMapMarkers;

        // ---- Team buffs --------------------------------------------------
        public static ConfigEntry<bool> ShareUpgrades;
        public static ConfigEntry<bool> TeamInfiniteAmmo;

        // ---- HUD ---------------------------------------------------------
        public static ConfigEntry<bool> ShowLoadout;
        public static ConfigEntry<bool> LoadoutShowHp;
        public static ConfigEntry<KeyCode> EnemyBarKey;
        public static ConfigEntry<float> AlwaysMapScanInterval;

        // ---- Menu --------------------------------------------------------
        public static ConfigEntry<bool> ShowMenu;
        public static ConfigEntry<KeyCode> MenuKey;

        private bool menuVisible;
        private Rect windowRect = new Rect(24f, 110f, 450f, 520f);

        private static Texture2D whiteTex;
        private static GUIStyle barLabel;
        private static GUIStyle loadoutStyle;
        private static GUIStyle loadoutHeader;
        internal static readonly List<EnemyHealth> Enemies = new List<EnemyHealth>();
        internal static int CosmeticSpawned;
        internal static readonly List<SemiFunc.Rarity> CosmeticPlan = new List<SemiFunc.Rarity>();
        internal static int CosmeticPlanIndex;
        private static int _fallbackMapId;
        private static bool _fallbackDone;
        internal static readonly HashSet<int> DropDone = new HashSet<int>();
        internal static readonly List<Vector3> RecentDropPos = new List<Vector3>();
        internal static readonly AccessTools.FieldRef<EnemyHealth, int> HpRef =
            AccessTools.FieldRefAccess<EnemyHealth, int>("healthCurrent");
        internal static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHpRef =
            AccessTools.FieldRefAccess<PlayerHealth, int>("health");
        internal static readonly AccessTools.FieldRef<ItemEquippable, int> SpotIndexRef =
            AccessTools.FieldRefAccess<ItemEquippable, int>("inventorySpotIndex");

        // ---- mod-set fingerprint (host vs client must be identical) --------
        internal static string Fingerprint = "?";
        internal static int PluginCount;
        internal static string MismatchWarning;
        internal static int HostTokenMultiplier;
        private static GUIStyle warnStyle;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            InfiniteAmmo = Config.Bind("1. Combat", "Infinite ammo (guns)", false,
                "Gun battery refill. OFF by default because the real InfiniteAmmo mod is installed.");
            InfiniteBattery = Config.Bind("1. Combat", "Infinite tool battery", false,
                "Flashlight / tools keep 100% charge. Client-side.");
            InfiniteEnergy = Config.Bind("2. Stamina", "Infinite stamina", false,
                "Sprint never drains stamina. Client-side.");
            ShotgunMultiplier = Config.Bind("1. Combat", "Shotgun damage multiplier (host)", 2,
                "ONLY the shotgun's pellets are multiplied by this. Every other weapon (handgun, tranq, melee, grenades...) stays 100% vanilla. Host / singleplayer only.");
            ShotgunOneShot = Config.Bind("1. Combat", "Shotgun one-shot (all difficulties)", true,
                "Shotgun pellets instantly kill any enemy, including Super Moon (sets enemyKill + huge damage on shotgun bullets). Host / singleplayer only.");

            MoreShopItems = Config.Bind("3. Shop", "More shop items (host)", false,
                "Increase how many items the shop places. OFF by default because MoreShopItems mod is installed.");
            ShopItems = Config.Bind("3. Shop", "Item count", 20, "Default game value: 8");
            ShopConsumables = Config.Bind("3. Shop", "Consumable count", 12, "Default game value: 6");
            ShopUpgrades = Config.Bind("3. Shop", "Upgrade count", 8, "Default game value: 3");
            ShopHealthPacks = Config.Bind("3. Shop", "Health pack count", 5, "Default game value: 3");

            MonsterHealthBars = Config.Bind("4. Enemies", "Monster health bars (built-in)", false,
                "Draw the built-in HP bars. OFF by default because MonsterHealthBars mod is installed.");
            DropAnyItem = Config.Bind("4. Enemies", "Enemy drops a random item (host)", true,
                "On death a monster drops a RANDOM item from the game item list (gun, upgrade, health pack, tool...). Host only.");
            DropChance = Config.Bind("4. Enemies", "Drop chance %", 100, "0-100. Chance that a killed monster drops an item. 100 = every kill drops exactly one.");
            SpawnGuard = Config.Bind("4. Enemies", "Spawn guard (host)", true,
                "Keep monsters away from the truck and out of the room a player is standing in. Host only.");
            MinTruckDistance = Config.Bind("4. Enemies", "Min distance from truck (m)", 15,
                "Monsters will not spawn closer than this to the truck.");
            NoPlayerRoomSpawn = Config.Bind("4. Enemies", "No spawn in player room", true,
                "Reject spawn points that are inside the room a player currently occupies.");

            NoOrbLimit = Config.Bind("5. Orbs", "Orb never runs out (built-in)", false,
                "Keep orb battery full. OFF by default because NoOrbLimit mod is installed.");
            NoOrbExplosion = Config.Bind("5. Orbs", "Orbs never explode", true,
                "The valuable orb dropped by a dead monster explodes on moon level 4+. This turns the explosion off: the orb still drops, still has its sparkle, but never blows up.");

            MoreCosmeticBoxes = Config.Bind("6. Cosmetics", "More cosmetic boxes (host)", true,
                "Spawn cosmetic token boxes (trade for skin pieces) on every level. Host / singleplayer only.");
            CosmeticBoxMultiplier = Config.Bind("6. Cosmetics", "Boxes per level", 20,
                "Target number of cosmetic boxes spawned per level (1-20). Plan guarantees at least 4 UltraRare.");
            CosmeticTokenMultiplier = Config.Bind("6. Cosmetics", "Token multiplier", 5,
                "Multiply tokens received from each extracted box at the result screen (5 = x5). Client-side.");
            ShowCosmeticMarkers = Config.Bind("6. Cosmetics", "Show cosmetic box markers", false,
                "Draw a colored marker + distance on screen for cosmetic boxes that are in front of you. OFF: boxes only show on the minimap / full map (M).");
            ShowCosmeticMapMarkers = Config.Bind("6. Cosmetics", "Show cosmetic boxes on map", true,
                "Draw a colored diamond for every cosmetic box on the AlwaysMap minimap and full map.");

            ShareUpgrades = Config.Bind("9. Team buffs", "Team shares host upgrades (host)", true,
                "Every 2 seconds the host copies the highest upgrade level anyone on the team has (health, stamina, speed, strength, jumps...) to all players, so the whole team gets the host's buffs.");
            TeamInfiniteAmmo = Config.Bind("9. Team buffs", "Team infinite ammo/battery (host)", true,
                "Host keeps every gun/tool battery full and syncs it to all players. Works even for players who did NOT install the mod.");

            ShowMenu = Config.Bind("7. Menu", "Show settings button", false, "Show the REPO QoL button at the top-right corner. F6 always opens the menu.");
            MenuKey = Config.Bind("7. Menu", "Menu key", KeyCode.F6, "Key that opens this window.");

            ShowLoadout = Config.Bind("8. HUD", "Team loadout panel", false,
                "Right side panel: every player, their HP and the tools/items in their 3 slots. OFF by default so the minimap stays clean.");
            LoadoutShowHp = Config.Bind("8. HUD", "Show HP in loadout", true,
                "Print the HP number next to each player name.");
            EnemyBarKey = Config.Bind("8. HUD", "Enemy bar toggle key", KeyCode.F7,
                "Each player can press this key to show/hide the InfoKit enemy list on the right side. Client-side, saved to InfoKit config.");
            AlwaysMapScanInterval = Config.Bind("10. Performance", "AlwaysMap scan interval (s)", 4f,
                new ConfigDescription("AlwaysMap scans all items/carts on the map every second by default, which causes periodic stutter. RepoQoL throttles that heavy scan to this interval (2-15 seconds). Entity dots still move every frame; only the item/cart list refresh is slower.", new AcceptableValueRange<float>(2f, 15f)));

            new Harmony("dev.repoqol").PatchAll();
            PatchAlwaysMapScanThrottle();
            BuildFingerprint();
            gameObject.AddComponent<NetWatch>();
            Watchdog.Start();
            Watchdog.Mark("plugin.awake done");
            Logger.LogInfo("RepoQoL 3.9.0 loaded: drops 100% / shotgun x" + ShotgunMultiplier.Value + " only / no orb explosion / cosmetic boxes " + CosmeticBoxMultiplier.Value + " (>=4 UltraRare, tokens x" + CosmeticTokenMultiplier.Value + ") + map markers / shared team buffs. Menu key: " + MenuKey.Value);
        }

        // A short hash of every plugin folder + the size of its DLLs. Host and client
        // must print the SAME value, otherwise the client is missing/extra content and
        // Photon will kick it as soon as the host starts spawning modded objects.
        private static readonly AccessTools.FieldRef<PlayerAvatar, string> AvatarSteamID =
            AccessTools.FieldRefAccess<PlayerAvatar, string>("steamID");
        private static readonly int[] SharedLevels = new int[13];

        internal static void SyncTeamUpgrades()
        {
            try
            {
                if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
                StatsManager sm = StatsManager.instance;
                PunManager pm = PunManager.instance;
                GameDirector gd = GameDirector.instance;
                if (sm == null || pm == null || gd == null || gd.PlayerList == null) return;

                List<string> ids = new List<string>();
                for (int i = 0; i < gd.PlayerList.Count; i++)
                {
                    PlayerAvatar av = gd.PlayerList[i];
                    if (av == null) continue;
                    string id = null;
                    try { id = AvatarSteamID(av); } catch { }
                    if (!string.IsNullOrEmpty(id) && !ids.Contains(id)) ids.Add(id);
                }
                if (ids.Count < 2) return;

                Func<StatsManager, Dictionary<string, int>>[] dicts = new Func<StatsManager, Dictionary<string, int>>[]
                {
                    x => x.playerUpgradeHealth, x => x.playerUpgradeStamina, x => x.playerUpgradeSpeed,
                    x => x.playerUpgradeExtraJump, x => x.playerUpgradeStrength, x => x.playerUpgradeRange,
                    x => x.playerUpgradeThrow, x => x.playerUpgradeLaunch, x => x.playerUpgradeTumbleClimb,
                    x => x.playerUpgradeTumbleWings, x => x.playerUpgradeCrouchRest,
                    x => x.playerUpgradeDeathHeadBattery, x => x.playerUpgradeMapPlayerCount
                };
                Action<PunManager, string, int>[] apply = new Action<PunManager, string, int>[]
                {
                    (p, id, n) => p.UpgradePlayerHealth(id, n),
                    (p, id, n) => p.UpgradePlayerEnergy(id, n),
                    (p, id, n) => p.UpgradePlayerSprintSpeed(id, n),
                    (p, id, n) => p.UpgradePlayerExtraJump(id, n),
                    (p, id, n) => p.UpgradePlayerGrabStrength(id, n),
                    (p, id, n) => p.UpgradePlayerGrabRange(id, n),
                    (p, id, n) => p.UpgradePlayerThrowStrength(id, n),
                    (p, id, n) => p.UpgradePlayerTumbleLaunch(id, n),
                    (p, id, n) => p.UpgradePlayerTumbleClimb(id, n),
                    (p, id, n) => p.UpgradePlayerTumbleWings(id, n),
                    (p, id, n) => p.UpgradePlayerCrouchRest(id, n),
                    (p, id, n) => p.UpgradeDeathHeadBattery(id, n),
                    (p, id, n) => p.UpgradeMapPlayerCount(id, n)
                };
                string[] names = { "health", "stamina", "speed", "extraJump", "strength", "range", "throw",
                                   "launch", "climb", "wings", "crouchRest", "headBattery", "mapPlayers" };

                for (int k = 0; k < dicts.Length; k++)
                {
                    Dictionary<string, int> dict = null;
                    try { dict = dicts[k](sm); } catch { }
                    if (dict == null) continue;
                    int max = 0;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        int lv;
                        if (dict.TryGetValue(ids[i], out lv) && lv > max) max = lv;
                    }
                    if (max <= 0) continue;
                    int changed = 0;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        int cur;
                        dict.TryGetValue(ids[i], out cur);
                        int guard = 0;
                        while (cur < max && guard++ < 30)
                        {
                            try { apply[k](pm, ids[i], 1); } catch (Exception e)
                            { Plugin.Log?.LogWarning("Team buffs " + names[k] + " failed: " + e.Message); break; }
                            int nw;
                            dict.TryGetValue(ids[i], out nw);
                            if (nw <= cur) break;
                            cur = nw;
                            changed++;
                        }
                    }
                    if (changed > 0 || SharedLevels[k] != max)
                    {
                        SharedLevels[k] = max;
                        Plugin.Log?.LogInfo("Team buffs: " + names[k] + " -> level " + max + " for " + ids.Count + " players (" + changed + " upgrades sent)");
                    }
                }
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Team buffs sync failed: " + e.Message); }
        }

        private static void PatchAlwaysMapScanThrottle()
        {
            try
            {
                var h = new Harmony("dev.repoqol.alwaysmap");
                Type t1 = AccessTools.TypeByName("AlwaysMap.MapExtras");
                MethodInfo m1 = t1 != null ? AccessTools.Method(t1, "Scan") : null;
                if (m1 != null)
                    h.Patch(m1, prefix: new HarmonyMethod(typeof(AlwaysMapScanThrottle), nameof(AlwaysMapScanThrottle.Prefix)));
                Type t2 = AccessTools.TypeByName("AlwaysMap.VanillaMapRenderer");
                MethodInfo m2 = t2 != null ? AccessTools.Method(t2, "Scan") : null;
                if (m2 != null)
                    h.Patch(m2, prefix: new HarmonyMethod(typeof(AlwaysMapRenderScanThrottle), nameof(AlwaysMapRenderScanThrottle.Prefix)));
                if (Log != null) Log.LogInfo("AlwaysMap heavy scans throttled to every " + AlwaysMapScanInterval.Value + "s (item/cart scan + map renderer scan).");
            }
            catch (Exception e) { Log?.LogWarning("AlwaysMap throttle patch failed: " + e.Message); }
        }

        private static void BuildFingerprint()
        {
            try
            {
                string root = Paths.PluginPath;
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) { Fingerprint = "none"; return; }

                List<string> parts = new List<string>();
                foreach (string dir in Directory.GetDirectories(root))
                {
                    // Sum EVERY file, not just DLLs: level mods like Tolian_Levels ship only
                    // .repobundle assets, and a different bundle breaks the join just as hard.
                    long size = 0;
                    try
                    {
                        foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                            size += new FileInfo(file).Length;
                    }
                    catch { }
                    parts.Add(Path.GetFileName(dir) + ":" + size);
                }
                parts.Sort(StringComparer.Ordinal);
                PluginCount = parts.Count;

                using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("|", parts)));
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    for (int i = 0; i < 6; i++) sb.Append(hash[i].ToString("x2"));
                    Fingerprint = sb.ToString().ToUpperInvariant();
                }

                if (Log != null)
                {
                    Log.LogInfo("Content fingerprint: " + Fingerprint + "  (" + PluginCount + " plugin folders)");
                    Log.LogInfo("Plugins: " + string.Join(", ", parts.ToArray()));
                }
            }
            catch (Exception e)
            {
                Fingerprint = "error";
                if (Log != null) Log.LogWarning("Fingerprint failed: " + e.Message);
            }
        }

        private void Update()
        {
            Watchdog.Tick();
            if (MenuKey.Value != KeyCode.None && Input.GetKeyDown(MenuKey.Value)) ToggleMenu();
            if (EnemyBarKey.Value != KeyCode.None && Input.GetKeyDown(EnemyBarKey.Value)) ToggleEnemyBar();
            if (ShowLoadout.Value) RefreshLoadout();
            if ((ShowCosmeticMarkers.Value || ShowCosmeticMapMarkers.Value) && Time.unscaledTime >= _nextCosmeticScan)
            {
                _nextCosmeticScan = Time.unscaledTime + 1f;
                try
                {
                    CosmeticBoxes.Clear();
                    CosmeticBoxes.AddRange(FindObjectsByType<CosmeticWorldObject>(FindObjectsSortMode.None));
                }
                catch { }
            }
            // Fallback: maps / map mods that have too few free ValuableVolumes (or no cosmetic
            // setups at all) still get the full 12 boxes with at least 4 UltraRare.
            if (MoreCosmeticBoxes.Value && SemiFunc.RunIsLevel() && SemiFunc.IsMasterClientOrSingleplayer())
            {
                try
                {
                    Map map = Map.Instance;
                    if (map != null)
                    {
                        int mid = map.GetInstanceID();
                        if (mid != _fallbackMapId) { _fallbackMapId = mid; _fallbackDone = false; }
                        if (!_fallbackDone && LevelGenerator.Instance != null && LevelGenerator.Instance.Generated &&
                            ValuableDirector.instance != null && Refs.SetupComplete(ValuableDirector.instance))
                        {
                            _fallbackDone = true;
                            SpawnMissingCosmeticBoxes();
                        }
                    }
                }
                catch { }
            }
        }

        internal static string DefaultCosmeticPath(SemiFunc.Rarity rarity)
        {
            switch (rarity)
            {
                case SemiFunc.Rarity.Common: return "Cosmetic World Object - Common";
                case SemiFunc.Rarity.Uncommon: return "Cosmetic World Object - Uncommon";
                case SemiFunc.Rarity.Rare: return "Cosmetic World Object - Rare";
                default: return "Cosmetic World Object - Ultra Rare";
            }
        }

        internal static bool SpawnCosmeticPrefab(SemiFunc.Rarity rarity, Vector3 pos, Quaternion rot)
        {
            try
            {
                string path = null;
                ValuableDirector vd = ValuableDirector.instance;
                if (vd != null && vd.cosmeticWorldObjectSetups != null)
                {
                    int idx = (int)rarity;
                    if (idx >= 0 && idx < vd.cosmeticWorldObjectSetups.Count)
                    {
                        ValuableDirector.CosmeticWorldObjectSetup setup = vd.cosmeticWorldObjectSetups[idx];
                        if (setup != null && setup.prefab != null && setup.prefab.IsValid())
                            path = setup.prefab.ResourcePath;
                    }
                }
                if (string.IsNullOrEmpty(path)) path = DefaultCosmeticPath(rarity);

                GameObject go = null;
                if (GameManager.Multiplayer())
                {
                    go = PhotonNetwork.InstantiateRoomObject(path, pos, rot, 0);
                }
                else
                {
                    GameObject prefab = Resources.Load<GameObject>(path);
                    if (prefab == null) prefab = Resources.Load<GameObject>(DefaultCosmeticPath(rarity));
                    if (prefab != null) go = UnityEngine.Object.Instantiate(prefab, pos, rot);
                }
                if (go == null)
                {
                    if (Log != null) Log.LogWarning("Cosmetic fallback spawn failed: " + path + " (" + rarity + ")");
                    return false;
                }
                CosmeticWorldObject c = go.GetComponent<CosmeticWorldObject>();
                if (c != null)
                {
                    try { c.rarity = rarity; } catch { }
                }
                if (Log != null) Log.LogInfo("Cosmetic fallback spawned: " + rarity + " (" + path + ")");
                return true;
            }
            catch (Exception e)
            {
                if (Log != null) Log.LogWarning("Cosmetic fallback failed: " + e.Message);
                return false;
            }
        }

        private static void SpawnMissingCosmeticBoxes()
        {
            try
            {
                int target = Mathf.Clamp(CosmeticBoxMultiplier.Value, 1, 20);
                if (CosmeticPlan.Count == 0)
                {
                    // Build a default plan if the director patch never ran (custom map).
                    int ultra = Mathf.Min(4, target);
                    for (int i = 0; i < ultra; i++) CosmeticPlan.Add(SemiFunc.Rarity.UltraRare);
                    for (int r = 0; r < 3 && CosmeticPlan.Count < target; r++) CosmeticPlan.Add((SemiFunc.Rarity)r);
                    while (CosmeticPlan.Count < target) CosmeticPlan.Add((SemiFunc.Rarity)UnityEngine.Random.Range(0, 4));
                }

                int[] want = new int[4];
                for (int i = 0; i < CosmeticPlan.Count; i++)
                {
                    int r = (int)CosmeticPlan[i];
                    if (r >= 0 && r < 4) want[r]++;
                }

                CosmeticWorldObject[] existing = FindObjectsByType<CosmeticWorldObject>(FindObjectsSortMode.None);
                int[] have = new int[4];
                int totalExisting = 0;
                for (int i = 0; i < existing.Length; i++)
                {
                    CosmeticWorldObject c = existing[i];
                    if (c == null || !c.isActiveAndEnabled) continue;
                    totalExisting++;
                    int r = (int)c.rarity;
                    if (r >= 0 && r < 4) have[r]++;
                }

                List<SemiFunc.Rarity> need = new List<SemiFunc.Rarity>();
                for (int r = 3; r >= 0; r--)   // UltraRare first so the >=4 guarantee wins
                {
                    int d = want[r] - have[r];
                    for (int k = 0; k < d; k++) need.Add((SemiFunc.Rarity)r);
                }
                while (totalExisting + need.Count < target)
                    need.Add((SemiFunc.Rarity)UnityEngine.Random.Range(0, 4));
                int room = Mathf.Max(0, target - totalExisting);
                if (room <= 0 || need.Count == 0) return;

                List<ValuableVolume> spots = CollectFreeVolumes(need.Count);
                int spawned = 0;
                int si = 0;
                for (int i = 0; i < need.Count && spawned < room; i++)
                {
                    if (si >= spots.Count) break;
                    ValuableVolume v = spots[si++];
                    if (SpawnCosmeticPrefab(need[i], v.transform.position, v.transform.rotation)) spawned++;
                }
                // Still missing (map with almost no free volumes): use safe level points.
                if (spawned < room && si >= spots.Count)
                {
                    List<LevelPoint> points = SemiFunc.LevelPointsGetAll();
                    if (points != null)
                    {
                        for (int i = 0; i < points.Count && spawned < room; i++)
                        {
                            LevelPoint p = points[i];
                            if (p == null || p.Truck) continue;
                            Vector3 pos = p.transform.position;
                            RaycastHit hit;
                            if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out hit, 12f, LayerMask.GetMask("Default")))
                                pos = hit.point + Vector3.up * 0.05f;
                            if (NearExistingCosmeticOrValuable(pos, 2f)) continue;
                            SemiFunc.Rarity r = need[Mathf.Min(spawned, need.Count - 1)];
                            if (SpawnCosmeticPrefab(r, pos, Quaternion.identity)) spawned++;
                        }
                    }
                }
                if (Log != null)
                    Log.LogInfo("Cosmetic fallback: existing " + totalExisting + "/" + target + ", spawned +" + spawned +
                                " (UltraRare target " + Mathf.Max(4, want[3]) + ", now " + (have[3] + CountSpawnedUltra(need, spawned)) + ")");
            }
            catch (Exception e)
            {
                if (Log != null) Log.LogWarning("Cosmetic fallback scan failed: " + e.Message);
            }
        }

        private static int CountSpawnedUltra(List<SemiFunc.Rarity> need, int spawned)
        {
            int n = 0;
            for (int i = 0; i < need.Count && i < spawned; i++)
                if (need[i] == SemiFunc.Rarity.UltraRare) n++;
            return n;
        }

        private static bool NearExistingCosmeticOrValuable(Vector3 pos, float radius)
        {
            float r2 = radius * radius;
            CosmeticWorldObject[] cs = FindObjectsByType<CosmeticWorldObject>(FindObjectsSortMode.None);
            for (int i = 0; i < cs.Length; i++)
                if (cs[i] != null && (cs[i].transform.position - pos).sqrMagnitude < r2) return true;
            ValuableObject[] vs = FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
            for (int i = 0; i < vs.Length; i++)
                if (vs[i] != null && (vs[i].transform.position - pos).sqrMagnitude < r2) return true;
            return false;
        }

        private static List<ValuableVolume> CollectFreeVolumes(int wantCount)
        {
            List<ValuableVolume> list = new List<ValuableVolume>();
            try
            {
                ValuableVolume[] vols = FindObjectsByType<ValuableVolume>(FindObjectsSortMode.None);
                List<ValuableVolume> candidates = new List<ValuableVolume>();
                for (int i = 0; i < vols.Length; i++)
                {
                    ValuableVolume v = vols[i];
                    if (v != null && v.isActiveAndEnabled && v.gameObject.activeInHierarchy)
                        candidates.Add(v);
                }
                // shuffle
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    ValuableVolume t = candidates[i]; candidates[i] = candidates[j]; candidates[j] = t;
                }
                List<Vector3> occupied = new List<Vector3>();
                ValuableObject[] vs = FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
                for (int i = 0; i < vs.Length; i++)
                    if (vs[i] != null) occupied.Add(vs[i].transform.position);
                CosmeticWorldObject[] cs = FindObjectsByType<CosmeticWorldObject>(FindObjectsSortMode.None);
                for (int i = 0; i < cs.Length; i++)
                    if (cs[i] != null) occupied.Add(cs[i].transform.position);
                List<PlayerAvatar> players = SemiFunc.PlayerGetList();
                if (players != null)
                    for (int i = 0; i < players.Count; i++)
                        if (players[i] != null) occupied.Add(players[i].transform.position);
                for (int i = 0; i < candidates.Count && list.Count < wantCount; i++)
                {
                    ValuableVolume v = candidates[i];
                    Vector3 p = v.transform.position;
                    bool clash = false;
                    for (int k = 0; k < occupied.Count; k++)
                    {
                        if ((occupied[k] - p).sqrMagnitude < 1.5f * 1.5f) { clash = true; break; }
                    }
                    if (clash) continue;
                    list.Add(v);
                    occupied.Add(p);
                }
            }
            catch { }
            return list;
        }

        // ---- Per-player toggle for InfoKit's right-side enemy list (F7) ----
        private static ConfigEntry<bool> _ikEnemyBar;
        private static Component _ikPlugin;
        private static float _nextIkLookup;
        private static float _enemyBarToastUntil;
        private static string _enemyBarToast;

        private static void EnsureInfoKitRefs()
        {
            if (_ikEnemyBar != null) return;
            if (Time.unscaledTime < _nextIkLookup) return;
            _nextIkLookup = Time.unscaledTime + 2f;
            try
            {
                Type t = AccessTools.TypeByName("InfoKit.Plugin");
                if (t == null) return;
                FieldInfo f = t.GetField("EnemyBarEnabled", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (f != null) _ikEnemyBar = f.GetValue(null) as ConfigEntry<bool>;
                if (_ikPlugin == null)
                {
                    UnityEngine.Object o = UnityEngine.Object.FindFirstObjectByType(t);
                    _ikPlugin = o as Component;
                }
            }
            catch { }
        }

        private static void SetEnemyBar(bool on)
        {
            EnsureInfoKitRefs();
            if (_ikEnemyBar == null)
            {
                if (Log != null) Log.LogWarning("InfoKit enemy bar not found (is REPOInfoKit installed?)");
                return;
            }
            if (_ikEnemyBar.Value == on) return;
            _ikEnemyBar.Value = on;
            try
            {
                if (_ikPlugin != null)
                {
                    PropertyInfo cp = _ikPlugin.GetType().GetProperty("Config");
                    object cfg = cp != null ? cp.GetValue(_ikPlugin, null) : null;
                    if (cfg != null)
                    {
                        MethodInfo save = cfg.GetType().GetMethod("Save");
                        if (save != null) save.Invoke(cfg, null);
                    }
                }
            }
            catch { }
            _enemyBarToast = "Enemy bar (right): " + (on ? "ON" : "OFF");
            _enemyBarToastUntil = Time.unscaledTime + 1.8f;
            if (Log != null) Log.LogInfo(_enemyBarToast);
        }

        private static void ToggleEnemyBar()
        {
            EnsureInfoKitRefs();
            if (_ikEnemyBar == null)
            {
                if (Log != null) Log.LogWarning("InfoKit enemy bar not found (is REPOInfoKit installed?)");
                return;
            }
            SetEnemyBar(!_ikEnemyBar.Value);
        }

        private void ToggleMenu()
        {
            menuVisible = !menuVisible;
            if (!menuVisible) return;
            float w = 450f;
            float h = 540f;
            float x = Mathf.Max(8f, Screen.width - w - 24f);
            float y = Mathf.Clamp(Screen.height * 0.08f, 8f, Mathf.Max(8f, Screen.height - h - 8f));
            windowRect = new Rect(x, y, w, h);
        }

        internal static readonly List<CosmeticWorldObject> CosmeticBoxes = new List<CosmeticWorldObject>();
        private static float _nextCosmeticScan;
        private static GUIStyle markerStyle;

        private void DrawCosmeticMarkers()
        {
            if (CosmeticBoxes.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }
            if (markerStyle == null)
                markerStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };

            Color old = GUI.color;
            for (int i = CosmeticBoxes.Count - 1; i >= 0; i--)
            {
                CosmeticWorldObject c = CosmeticBoxes[i];
                if (c == null) { CosmeticBoxes.RemoveAt(i); continue; }
                if (!c.isActiveAndEnabled) continue;
                Vector3 world = c.transform.position + Vector3.up * 0.5f;
                Vector3 sp = cam.WorldToScreenPoint(world);
                // Only draw boxes that are actually on screen - never clamp labels to the
                // screen corners (that used to leave stray text in the top-left corner).
                if (sp.z <= 0f) continue;
                if (sp.x < 0f || sp.x > Screen.width || sp.y < 0f || sp.y > Screen.height) continue;
                float gx = sp.x;
                float gy = Screen.height - sp.y;
                float dist = Vector3.Distance(cam.transform.position, world);
                Color col = CosmeticColor(c);
                string rn = "";
                try { rn = c.rarity.ToString(); } catch { }
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(gx - 7f, gy - 7f, 14f, 14f), whiteTex);
                GUI.color = col;
                GUI.DrawTexture(new Rect(gx - 5f, gy - 5f, 10f, 10f), whiteTex);
                GUI.color = Color.white;
                GUI.Label(new Rect(gx + 9f, gy - 9f, 190f, 18f),
                    "Cosmetic " + rn + " " + Mathf.RoundToInt(dist) + "m", markerStyle);
            }
            GUI.color = old;
        }

        // ================= AlwaysMap overlay (cosmetic boxes on the map) =================
        // AlwaysMap 1.5.2 does not know about CosmeticWorldObject, so we reflect into its
        // live instance and draw our diamonds in the same projection. Nothing is patched
        // inside AlwaysMap; if it is missing or updated, this simply does nothing.
        private static Component _amPlugin;
        private static float _nextAmLookup;
        private static FieldInfo _amVisibleField, _amMapRectField, _amFullOpenField, _amFullRectField,
                                _amFullFloorField, _amFullReadyField, _amFullRendererField, _amVanillaField,
                                _amNamesField, _amFrameReadyField;
        private static MethodInfo _amVanillaProject, _amFullProject;
        private static object _amVanillaObj, _amFullRendererObj;

        private static void EnsureAlwaysMapRefs()
        {
            if (_amPlugin != null && _amVanillaObj != null && _amVanillaProject != null &&
                _amFullRendererObj != null && _amFullProject != null) return;
            if (Time.unscaledTime < _nextAmLookup) return;
            _nextAmLookup = Time.unscaledTime + 1f;
            try
            {
                Type t = AccessTools.TypeByName("AlwaysMap.Plugin");
                if (t == null) return;
                UnityEngine.Object o = UnityEngine.Object.FindFirstObjectByType(t);
                if (o == null) return;
                _amPlugin = o as Component;
                const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                if (_amVisibleField == null) _amVisibleField = t.GetField("visible", F);
                if (_amMapRectField == null) _amMapRectField = t.GetField("currentMapRect", F);
                if (_amFullOpenField == null) _amFullOpenField = t.GetField("fullOpen", F);
                if (_amFullRectField == null) _amFullRectField = t.GetField("fullMapRect", F);
                if (_amFullFloorField == null) _amFullFloorField = t.GetField("fullFloor", F);
                if (_amFullReadyField == null) _amFullReadyField = t.GetField("fullFrameReady", F);
                if (_amFullRendererField == null) _amFullRendererField = t.GetField("fullRenderer", F);
                if (_amVanillaField == null) _amVanillaField = t.GetField("vanilla", F);
                if (_amNamesField == null) _amNamesField = t.GetField("namesOn", F);
                if (_amFrameReadyField == null) _amFrameReadyField = t.GetField("frameReady", F);
                if (_amVanillaField != null) _amVanillaObj = _amVanillaField.GetValue(_amPlugin);
                if (_amVanillaObj != null && _amVanillaProject == null)
                    _amVanillaProject = _amVanillaObj.GetType().GetMethod("Project", new[] { typeof(Vector3) });
                if (_amFullRendererField != null)
                {
                    _amFullRendererObj = _amFullRendererField.GetValue(_amPlugin);
                    if (_amFullRendererObj != null && _amFullProject == null)
                        _amFullProject = _amFullRendererObj.GetType().GetMethod("Project", new[] { typeof(Vector3) });
                }
            }
            catch { }
        }

        private static int AmFloor(float y) { return Mathf.FloorToInt((y + 0.1f) / 4f); }

        private static Color CosmeticColor(CosmeticWorldObject c)
        {
            try
            {
                switch (c.rarity)
                {
                    case SemiFunc.Rarity.Common: return new Color(0.95f, 0.95f, 0.95f, 0.98f);
                    case SemiFunc.Rarity.Uncommon: return new Color(0.25f, 0.95f, 0.45f, 0.98f);
                    case SemiFunc.Rarity.Rare: return new Color(0.25f, 0.7f, 1f, 0.98f);
                    default: return new Color(1f, 0.35f, 0.95f, 0.98f);
                }
            }
            catch { return Color.white; }
        }

        private static void DrawDiamond(float cx, float cy, Color col, float half)
        {
            Texture2D tex = WhiteTex();
            Color old = GUI.color;
            Matrix4x4 m = GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
                GUI.color = new Color(0f, 0f, 0f, 0.9f);
                GUI.DrawTexture(new Rect(cx - half - 1.5f, cy - half - 1.5f, (half + 1.5f) * 2f, (half + 1.5f) * 2f), tex);
                GUI.color = col;
                GUI.DrawTexture(new Rect(cx - half, cy - half, half * 2f, half * 2f), tex);
            }
            finally
            {
                GUI.matrix = m;
                GUI.color = old;
            }
        }

        private void DrawCosmeticOnAlwaysMap()
        {
            if (CosmeticBoxes.Count == 0) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (!SemiFunc.RunIsLevel()) return;
            EnsureAlwaysMapRefs();
            if (_amPlugin == null || _amVanillaObj == null || _amVanillaProject == null) return;
            try
            {
                bool fullOpen = _amFullOpenField != null && (bool)_amFullOpenField.GetValue(_amPlugin);
                if (fullOpen)
                {
                    if (_amFullRendererField != null)
                    {
                        object fr = _amFullRendererField.GetValue(_amPlugin);
                        if (fr != null)
                        {
                            _amFullRendererObj = fr;
                            if (_amFullProject == null)
                                _amFullProject = fr.GetType().GetMethod("Project", new[] { typeof(Vector3) });
                        }
                    }
                    if (_amFullRectField == null || _amFullFloorField == null || _amFullRendererObj == null || _amFullProject == null) return;
                    if (_amFullReadyField != null && !(bool)_amFullReadyField.GetValue(_amPlugin)) return;
                    Rect rect = (Rect)_amFullRectField.GetValue(_amPlugin);
                    int floor = (int)_amFullFloorField.GetValue(_amPlugin);
                    bool names = false;
                    try
                    {
                        if (_amNamesField != null)
                        {
                            ConfigEntry<bool> ce = _amNamesField.GetValue(_amPlugin) as ConfigEntry<bool>;
                            if (ce != null) names = ce.Value;
                        }
                    }
                    catch { }
                    for (int i = 0; i < CosmeticBoxes.Count; i++)
                    {
                        CosmeticWorldObject c = CosmeticBoxes[i];
                        if (c == null || !c.isActiveAndEnabled) continue;
                        Vector3 wpos = c.transform.position;
                        if (AmFloor(wpos.y) != floor) continue;
                        Vector2 p = (Vector2)_amFullProject.Invoke(_amFullRendererObj, new object[] { wpos });
                        if (p.x < -20f || p.y < -20f || p.x > rect.width + 20f || p.y > rect.height + 20f) continue;
                        float sx = rect.x + p.x, sy = rect.y + p.y;
                        DrawDiamond(sx, sy, CosmeticColor(c), 5.5f);
                        if (names)
                        {
                            if (markerStyle == null)
                                markerStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
                            string rn = "";
                            try { rn = c.rarity.ToString(); } catch { }
                            Color old = GUI.color;
                            GUI.color = new Color(0f, 0f, 0f, 0.85f);
                            GUI.Label(new Rect(sx + 9f, sy - 8f, 170f, 18f), "Cosmetic " + rn, markerStyle);
                            GUI.color = Color.white;
                            GUI.Label(new Rect(sx + 8f, sy - 9f, 170f, 18f), "Cosmetic " + rn, markerStyle);
                            GUI.color = old;
                        }
                    }
                    return;
                }

                if (_amVisibleField != null)
                {
                    ConfigEntry<bool> vis = _amVisibleField.GetValue(_amPlugin) as ConfigEntry<bool>;
                    if (vis != null && !vis.Value) return;
                }
                if (_amFrameReadyField != null && !(bool)_amFrameReadyField.GetValue(_amPlugin)) return;
                if (_amMapRectField == null) return;
                Rect mapRect = (Rect)_amMapRectField.GetValue(_amPlugin);
                if (mapRect.width < 10f || mapRect.height < 10f) return;
                if (PlayerController.instance == null) return;
                int pfloor = AmFloor(PlayerController.instance.transform.position.y);
                for (int i = 0; i < CosmeticBoxes.Count; i++)
                {
                    CosmeticWorldObject c = CosmeticBoxes[i];
                    if (c == null || !c.isActiveAndEnabled) continue;
                    Vector3 wpos = c.transform.position;
                    if (AmFloor(wpos.y) != pfloor) continue;
                    Vector2 p = (Vector2)_amVanillaProject.Invoke(_amVanillaObj, new object[] { wpos });
                    if (p.x < 0f || p.y < 0f || p.x > mapRect.width || p.y > mapRect.height) continue;
                    DrawDiamond(mapRect.x + p.x, mapRect.y + p.y, CosmeticColor(c), 4.5f);
                }
            }
            catch { }
        }

        // ================= GUI =================
        private void OnGUI()
        {
            // Draw on top of AlwaysMap (lower depth is rendered later).
            GUI.depth = -1000;
            if (MonsterHealthBars.Value) DrawHealthBars();
            if (ShowCosmeticMarkers.Value) DrawCosmeticMarkers();
            if (ShowCosmeticMapMarkers.Value) DrawCosmeticOnAlwaysMap();
            if (ShowLoadout.Value && !menuVisible) DrawLoadout();
            DrawMismatchWarning();
            if (_enemyBarToast != null && Time.unscaledTime < _enemyBarToastUntil)
            {
                if (warnStyle == null)
                {
                    warnStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 16,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        richText = true
                    };
                }
                Color oldC = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.75f);
                GUI.Label(new Rect(0f, 24f, Screen.width, 26f), _enemyBarToast, warnStyle);
                GUI.color = new Color(0.85f, 1f, 0.85f, 1f);
                GUI.Label(new Rect(0f, 23f, Screen.width, 26f), _enemyBarToast, warnStyle);
                GUI.color = oldC;
            }

            if (ShowMenu.Value)
            {
                string label = menuVisible ? "Hide REPO QoL" : "REPO QoL (" + MenuKey.Value + ")";
                if (GUI.Button(new Rect(Screen.width - 170f, 16f, 150f, 28f), label))
                    ToggleMenu();
            }

            if (menuVisible)
                windowRect = GUI.Window(918273, windowRect, DrawWindow, "REPO QoL 3.9.0");
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginVertical();
            GUILayout.Space(20f);

            GUILayout.Label("COMBAT");
            IntRow(" Shotgun damage x", ShotgunMultiplier, 1, 10);
            InfiniteAmmo.Value = GUILayout.Toggle(InfiniteAmmo.Value, " Infinite ammo (built-in)");
            InfiniteBattery.Value = GUILayout.Toggle(InfiniteBattery.Value, " Infinite battery (tools)");
            InfiniteEnergy.Value = GUILayout.Toggle(InfiniteEnergy.Value, " Infinite stamina");

            GUILayout.Space(6f);
            GUILayout.Label("ENEMIES");
            DropAnyItem.Value = GUILayout.Toggle(DropAnyItem.Value, " Monster drops a random item");
            IntRow("  Drop chance %", DropChance, 0, 100);
            SpawnGuard.Value = GUILayout.Toggle(SpawnGuard.Value, " Spawn guard (truck / players)");
            IntRow("  Min truck dist", MinTruckDistance, 0, 60);
            NoPlayerRoomSpawn.Value = GUILayout.Toggle(NoPlayerRoomSpawn.Value, " Never in a player's room");
            MonsterHealthBars.Value = GUILayout.Toggle(MonsterHealthBars.Value, " Built-in health bars");

            GUILayout.Space(6f);
            GUILayout.Label("SHOP / ORBS");
            MoreShopItems.Value = GUILayout.Toggle(MoreShopItems.Value, " More shop items (built-in)");
            NoOrbLimit.Value = GUILayout.Toggle(NoOrbLimit.Value, " Orb never runs out (built-in)");
            NoOrbExplosion.Value = GUILayout.Toggle(NoOrbExplosion.Value, " Orbs never explode");

            GUILayout.Space(6f);
            GUILayout.Label("COSMETICS (coin boxes)");
            MoreCosmeticBoxes.Value = GUILayout.Toggle(MoreCosmeticBoxes.Value, " More cosmetic boxes");
            IntRow("  Boxes / level", CosmeticBoxMultiplier, 1, 20);
            IntRow("  Token x", CosmeticTokenMultiplier, 1, 20);
            ShowCosmeticMarkers.Value = GUILayout.Toggle(ShowCosmeticMarkers.Value, " Show cosmetic box markers on screen");
            ShowCosmeticMapMarkers.Value = GUILayout.Toggle(ShowCosmeticMapMarkers.Value, " Show cosmetic boxes on minimap / full map");

            GUILayout.Space(6f);
            GUILayout.Label("TEAM BUFFS");
            ShareUpgrades.Value = GUILayout.Toggle(ShareUpgrades.Value, " Team shares host upgrades (host)");
            TeamInfiniteAmmo.Value = GUILayout.Toggle(TeamInfiniteAmmo.Value, " Team infinite ammo/battery (host, all players)");

            GUILayout.Space(6f);
            GUILayout.Label("HUD");
            ShowLoadout.Value = GUILayout.Toggle(ShowLoadout.Value, " Team loadout panel (right)");
            LoadoutShowHp.Value = GUILayout.Toggle(LoadoutShowHp.Value, " Show HP in panel");
            EnsureInfoKitRefs();
            if (_ikEnemyBar != null)
            {
                bool eb = GUILayout.Toggle(_ikEnemyBar.Value, " Enemy list on right side (" + EnemyBarKey.Value + ")");
                if (eb != _ikEnemyBar.Value) SetEnemyBar(eb);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Host options only work when YOU are the room host.");
            if (GUILayout.Button("Apply shop settings now")) ApplyShopSettings();
            if (GUILayout.Button("Close")) menuVisible = false;

            GUILayout.EndVertical();
            GUI.DragWindow();
        }

        private static void IntRow(string label, ConfigEntry<int> entry, int min, int max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150f));
            if (GUILayout.Button("-", GUILayout.Width(26f))) entry.Value = Mathf.Clamp(entry.Value - 1, min, max);
            GUILayout.Label(entry.Value.ToString(), GUILayout.Width(40f));
            if (GUILayout.Button("+", GUILayout.Width(26f))) entry.Value = Mathf.Clamp(entry.Value + 1, min, max);
            GUILayout.EndHorizontal();
        }

        internal static void ApplyShopSettings()
        {
            try
            {
                ShopManager sm = ShopManager.instance;
                if (sm == null || !MoreShopItems.Value) return;
                sm.itemSpawnTargetAmount = ShopItems.Value;
                sm.itemConsumablesAmount = ShopConsumables.Value;
                sm.itemUpgradesAmount = ShopUpgrades.Value;
                sm.itemHealthPacksAmount = ShopHealthPacks.Value;
            }
            catch (Exception e) { Log?.LogWarning("ApplyShopSettings failed: " + e.Message); }
        }

        // ---- spawn helpers -------------------------------------------------
        internal static bool InAnyPlayerRoom(LevelPoint p)
        {
            if (p == null || p.Room == null) return false;
            List<PlayerAvatar> players = SemiFunc.PlayerGetList();
            if (players == null) return false;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerAvatar pa = players[i];
                if (pa == null || pa.RoomVolumeCheck == null) continue;
                List<RoomVolume> rooms = pa.RoomVolumeCheck.CurrentRooms;
                if (rooms == null) continue;
                for (int j = 0; j < rooms.Count; j++)
                    if (rooms[j] == p.Room) return true;
            }
            return false;
        }

        internal static bool NearAnyPlayer(Vector3 pos, float radius)
        {
            List<PlayerAvatar> players = SemiFunc.PlayerGetList();
            if (players == null) return false;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerAvatar pa = players[i];
                if (pa == null) continue;
                if (Vector3.Distance(pos, pa.transform.position) < radius) return true;
            }
            return false;
        }

        internal static Vector3 TruckPosition()
        {
            try
            {
                LevelGenerator lg = LevelGenerator.Instance;
                if (lg != null && lg.LevelPathTruck != null)
                    return lg.LevelPathTruck.transform.position;
            }
            catch { }
            return Vector3.zero;
        }

        internal static LevelPoint PickSafePoint()
        {
            List<LevelPoint> all = SemiFunc.LevelPointsGetAll();
            if (all == null || all.Count == 0) return null;

            Vector3 truck = TruckPosition();
            float minTruck = Mathf.Max(0f, MinTruckDistance.Value);

            LevelPoint best = null;
            float bestDist = -1f;
            for (int i = 0; i < all.Count; i++)
            {
                LevelPoint p = all[i];
                if (p == null || p.Truck) continue;
                float d = Vector3.Distance(p.transform.position, truck);
                if (SpawnGuard.Value && d < minTruck) continue;
                if (NoPlayerRoomSpawn.Value && InAnyPlayerRoom(p)) continue;
                if (d > bestDist) { bestDist = d; best = p; }
            }
            return best;
        }

        // ---- team loadout panel --------------------------------------------
        // Shows every player with their HP and the tools/items sitting in their three
        // inventory slots, plus whatever they are carrying in their hands.
        internal sealed class LoadoutRow
        {
            internal string Name;
            internal int Hp;
            internal string Hand;
            internal readonly string[] Slots = new string[3];
        }

        internal static readonly List<LoadoutRow> Loadout = new List<LoadoutRow>();
        private static float _nextLoadoutRefresh;

        private void RefreshLoadout()
        {
            if (Time.unscaledTime < _nextLoadoutRefresh) return;
            _nextLoadoutRefresh = Time.unscaledTime + 0.5f;

            Loadout.Clear();
            try
            {
                if (!SemiFunc.RunIsLevel()) return;
                List<PlayerAvatar> players = SemiFunc.PlayerGetList();
                if (players == null || players.Count == 0) return;

                // One scan per refresh: which item sits in which slot, per owner.
                Dictionary<int, string[]> byOwner = new Dictionary<int, string[]>();
                ItemEquippable[] equipped = null;
                try { equipped = UnityEngine.Object.FindObjectsByType<ItemEquippable>(FindObjectsSortMode.None); }
                catch { }

                if (equipped != null)
                {
                    for (int i = 0; i < equipped.Length; i++)
                    {
                        ItemEquippable item = equipped[i];
                        if (item == null) continue;
                        int slot = SpotIndexRef(item);
                        if (slot < 0 || slot > 2) continue;
                        PlayerAvatar owner = null;
                        try { owner = item.GetOwnerPlayerAvatar(); } catch { }
                        if (owner == null) continue;

                        int key = owner.GetInstanceID();
                        string[] arr;
                        if (!byOwner.TryGetValue(key, out arr)) { arr = new string[3]; byOwner[key] = arr; }
                        arr[slot] = ItemName(item);
                    }
                }

                for (int i = 0; i < players.Count; i++)
                {
                    PlayerAvatar pa = players[i];
                    if (pa == null) continue;

                    LoadoutRow row = new LoadoutRow();
                    try { row.Name = SemiFunc.PlayerGetName(pa); } catch { }
                    if (string.IsNullOrEmpty(row.Name)) row.Name = "Player " + (i + 1);
                    try { if (pa.playerHealth != null) row.Hp = PlayerHpRef(pa.playerHealth); } catch { }
                    row.Hand = HandItemName(pa);

                    string[] arr;
                    if (byOwner.TryGetValue(pa.GetInstanceID(), out arr))
                        for (int s = 0; s < 3; s++) row.Slots[s] = arr[s];

                    Loadout.Add(row);
                }
            }
            catch (Exception e) { Log?.LogWarning("Loadout refresh failed: " + e.Message); }
        }

        private static string ItemName(ItemEquippable item)
        {
            try
            {
                ItemAttributes attr = item.GetComponent<ItemAttributes>();
                if (attr != null && attr.item != null && !string.IsNullOrEmpty(attr.item.itemName))
                    return Clean(attr.item.itemName);
            }
            catch { }
            return Clean(item.name);
        }

        private static string HandItemName(PlayerAvatar pa)
        {
            try
            {
                PhysGrabber grabber = pa.physGrabber;
                if (grabber == null) return null;
                Transform held = grabber.grabbedObjectTransform;
                if (held == null) return null;

                ItemAttributes attr = held.GetComponentInParent<ItemAttributes>();
                if (attr != null && attr.item != null && !string.IsNullOrEmpty(attr.item.itemName))
                    return Clean(attr.item.itemName);
                return Clean(held.name);
            }
            catch { return null; }
        }

        private static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            return raw.Replace("(Clone)", "").Replace("Item ", "").Trim();
        }

        private void DrawLoadout()
        {
            if (Loadout.Count == 0) return;

            if (loadoutStyle == null)
            {
                loadoutStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true };
                loadoutHeader = new GUIStyle(loadoutStyle) { fontStyle = FontStyle.Bold };
            }

            const float w = 500f;
            float x = Mathf.Max(12f, Screen.width - w - 16f);
            float y = 56f;
            float height = Loadout.Count * 18f + 26f;

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(x - 6f, y - 5f, w + 12f, height), WhiteTex());
            GUI.color = old;

            GUI.Label(new Rect(x, y, w, 18f), "TEAM  (" + Loadout.Count + ")", loadoutHeader);
            y += 20f;

            for (int i = 0; i < Loadout.Count; i++)
            {
                LoadoutRow r = Loadout[i];
                string line = "<b>" + r.Name + "</b>";
                if (LoadoutShowHp.Value) line += "  <color=#8FD3FF>" + r.Hp + "hp</color>";

                for (int s = 0; s < 3; s++)
                {
                    string v = string.IsNullOrEmpty(r.Slots[s]) ? "-" : r.Slots[s];
                    line += "  [" + v + "]";
                }
                if (!string.IsNullOrEmpty(r.Hand)) line += "   &gt; " + r.Hand;

                GUI.Label(new Rect(x, y, w, 18f), line, loadoutStyle);
                y += 18f;
            }
        }

        private void DrawMismatchWarning()
        {
            if (string.IsNullOrEmpty(MismatchWarning)) return;
            if (warnStyle == null)
            {
                warnStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true
                };
            }
            Rect r = new Rect(0f, Screen.height * 0.18f, Screen.width, 34f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(r.x, r.y - 4f, r.width, r.height + 8f), WhiteTex());
            GUI.color = new Color(1f, 0.35f, 0.35f, 1f);
            GUI.Label(r, MismatchWarning, warnStyle);
            GUI.color = Color.white;
        }

        private static Texture2D WhiteTex()
        {
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }
            return whiteTex;
        }

        // ---- health bars (fallback only) -----------------------------------
        private void DrawHealthBars()
        {
            if (Enemies.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }
            if (barLabel == null)
                barLabel = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };

            Color old = GUI.color;
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                EnemyHealth e = Enemies[i];
                if (e == null) { Enemies.RemoveAt(i); continue; }
                int hp;
                try { hp = HpRef(e); } catch { continue; }
                int max = e.health;
                if (max <= 0 || hp <= 0) continue;

                Transform t = e.meshParent != null ? e.meshParent : e.transform;
                if (t == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(t.position + Vector3.up * 0.8f);
                if (sp.z <= 0f) continue;

                float x = sp.x - 40f, y = Screen.height - sp.y;
                float frac = Mathf.Clamp01((float)hp / (float)max);

                GUI.color = new Color(0f, 0f, 0f, 0.65f);
                GUI.DrawTexture(new Rect(x - 2f, y - 2f, 84f, 12f), whiteTex);
                GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f, 0.95f), new Color(0.25f, 0.85f, 0.3f, 0.95f), frac);
                GUI.DrawTexture(new Rect(x, y, 80f * frac, 8f), whiteTex);
                GUI.color = Color.white;
                GUI.Label(new Rect(x - 10f, y - 18f, 100f, 16f), hp + " / " + max, barLabel);
            }
            GUI.color = old;
        }
    }

    // ---- AlwaysMap performance: throttle its heavy FindObjectsByType scan ----
    // AlwaysMap's Update() and MapExtras.Items()/Carts() call MapExtras.Scan() every second;
    // with hundreds of items/carts that causes a visible hitch once per second. Only allow
    // the scan every N seconds (scene change always forces one scan so markers never go stale).
    internal static class AlwaysMapScanThrottle
    {
        private static float _nextScan;
        private static int _scene;

        public static bool Prefix()
        {
            try
            {
                float interval = Mathf.Clamp(Plugin.AlwaysMapScanInterval.Value, 2f, 15f);
                int handle = SceneManager.GetActiveScene().handle;
                if (handle != _scene) { _scene = handle; _nextScan = 0f; }
                if (Time.unscaledTime < _nextScan) return false;
                _nextScan = Time.unscaledTime + interval;
            }
            catch { }
            return true;
        }
    }

    internal static class AlwaysMapRenderScanThrottle
    {
        private static float _nextScan;
        private static int _scene;

        public static bool Prefix()
        {
            try
            {
                float interval = Mathf.Clamp(Plugin.AlwaysMapScanInterval.Value, 2f, 15f);
                int handle = SceneManager.GetActiveScene().handle;
                if (handle != _scene) { _scene = handle; _nextScan = 0f; }
                if (Time.unscaledTime < _nextScan) return false;
                _nextScan = Time.unscaledTime + interval;
            }
            catch { }
            return true;
        }
    }

    // ================= Refs =================
    internal static class Refs
    {
        internal static readonly AccessTools.FieldRef<ItemGun, ItemBattery> GunBattery =
            AccessTools.FieldRefAccess<ItemGun, ItemBattery>("itemBattery");
        internal static readonly AccessTools.FieldRef<ItemGun, HurtCollider> GunHurtCollider =
            AccessTools.FieldRefAccess<ItemGun, HurtCollider>("hurtCollider");
        internal static readonly AccessTools.FieldRef<ItemGunRevolver, ItemBattery> RevolverBattery =
            AccessTools.FieldRefAccess<ItemGunRevolver, ItemBattery>("itemBattery");
        internal static readonly AccessTools.FieldRef<ItemOrb, ItemBattery> OrbBattery =
            AccessTools.FieldRefAccess<ItemOrb, ItemBattery>("itemBattery");
        internal static readonly AccessTools.FieldRef<EnemyParent, LevelPoint> FirstPoint =
            AccessTools.FieldRefAccess<EnemyParent, LevelPoint>("firstSpawnPoint");
        internal static readonly AccessTools.FieldRef<ValuableDirector, bool> SetupComplete =
            AccessTools.FieldRefAccess<ValuableDirector, bool>("setupComplete");
    }

    // ---- Infinite ammo fallback ----
    [HarmonyPatch(typeof(ItemGun), "Shoot")]
    internal static class PatchGunShoot
    {
        private static void Prefix(ItemGun __instance)
        {
            if (!Plugin.InfiniteAmmo.Value) return;
            try
            {
                ItemBattery b = Refs.GunBattery(__instance);
                if (b != null && b.batteryLife <= 0f) b.SetBatteryLife(100);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(ItemGunRevolver), "TriggerPull")]
    internal static class PatchRevolver
    {
        private static void Prefix(ItemGunRevolver __instance)
        {
            if (!Plugin.InfiniteAmmo.Value) return;
            try
            {
                ItemBattery b = Refs.RevolverBattery(__instance);
                if (b != null && b.batteryLife <= 0f) b.SetBatteryLife(100);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(PlayerController), "FixedUpdate")]
    internal static class PatchStamina
    {
        private static void Postfix(PlayerController __instance)
        {
            if (!Plugin.InfiniteEnergy.Value) return;
            __instance.EnergyCurrent = __instance.EnergyStart;
        }
    }

    [HarmonyPatch(typeof(ItemBattery), "Update")]
    internal static class PatchToolBattery
    {
        private static void Postfix(ItemBattery __instance)
        {
            if (!Plugin.InfiniteBattery.Value) return;
            if (__instance.batteryLife < 100f) __instance.SetBatteryLife(100);
        }
    }

    // ---- Host-side team infinite ammo / battery (works for unmodded clients too) ----
    // Shooting is master-authoritative (ItemGun.ShootLogic / ShootRPC run on the host) and
    // the host's ItemBattery is what gates firing. Keeping every ItemBattery full on the
    // host and letting ItemBattery.BatteryFullPercentChange sync via RPC gives all players
    // in the room infinite ammo/battery, even if their game has no mods installed.
    [HarmonyPatch(typeof(ItemBattery), "Update")]
    internal static class PatchTeamBatteryHost
    {
        private static void Postfix(ItemBattery __instance)
        {
            if (!Plugin.TeamInfiniteAmmo.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (__instance == null) return;
            try
            {
                if (__instance.batteryLife < 99.9f) __instance.SetBatteryLife(100);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(ItemGun), "ShootRPC")]
    internal static class PatchTeamGunRefill
    {
        private static void Postfix(ItemGun __instance)
        {
            if (!Plugin.TeamInfiniteAmmo.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            try
            {
                ItemBattery b = Refs.GunBattery(__instance);
                if (b != null && b.batteryLife < 99.9f) b.SetBatteryLife(100);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(ItemOrb), "StateActive")]
    internal static class PatchOrb
    {
        private static void Postfix(ItemOrb __instance)
        {
            if (!Plugin.NoOrbLimit.Value) return;
            try
            {
                ItemBattery b = Refs.OrbBattery(__instance);
                if (b != null && b.batteryLife < 100f) b.SetBatteryLife(100);
            }
            catch { }
        }
    }

    // ---- Shotgun-only damage boost (host) ----
    // ItemGun.ShootBulletRPC instantiates the bullet and stores its HurtCollider in
    // ItemGun.hurtCollider. We only touch the shotgun's bullets; every other weapon keeps
    // its vanilla damage. Done on the bullet instance, right before it can hit anything.
    [HarmonyPatch(typeof(ItemGun), "ShootBulletRPC")]
    internal static class PatchGunBullet
    {
        private static bool loggedOnce;

        private static void Postfix(ItemGun __instance)
        {
            int mult = Plugin.ShotgunMultiplier.Value;
            if (mult <= 1) return;
            try
            {
                if (__instance == null) return;
                string n = __instance.gameObject.name;
                if (n.IndexOf("shotgun", StringComparison.OrdinalIgnoreCase) < 0) return;

                HurtCollider hc = Refs.GunHurtCollider(__instance);
                if (hc == null) return;

                int before = hc.enemyDamage;
                bool kill = hc.enemyKill;
                if (Plugin.ShotgunOneShot.Value)
                {
                    // One-shot even on Super Moon: enemyKill damages the target by its full
                    // current HP; the huge enemyDamage is a backup if a hit runs the normal path.
                    hc.enemyKill = true;
                    if (hc.enemyDamage < 1000000000) hc.enemyDamage = 1000000000;
                    if (!loggedOnce)
                    {
                        loggedOnce = true;
                        Plugin.Log?.LogInfo("Shotgun bullet: ONE-SHOT enabled (enemyKill=true, enemyDamage=" + hc.enemyDamage + ")");
                    }
                    return;
                }
                if (before > 0)
                {
                    long v = (long)before * mult;
                    hc.enemyDamage = v > int.MaxValue ? int.MaxValue : (int)v;
                }
                else if (kill)
                {
                    // Shotgun bullet with enemyKill: can't scale an instant-kill. Leave as is.
                }
                if (!loggedOnce)
                {
                    loggedOnce = true;
                    Plugin.Log?.LogInfo("Shotgun bullet: enemyDamage " + before + " -> " + hc.enemyDamage +
                                        " (x" + mult + "), enemyKill=" + kill);
                }
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Shotgun boost failed: " + e.Message); }
        }
    }

    // ---- Orb explosion off ----
    // EnemyValuable.Start sets hasExplosion=true on moon level 4+. DestroyImpulse() then
    // activates the explosion FX. Clearing the flag makes the dropped orb never explode.
    [HarmonyPatch(typeof(EnemyValuable), "Start")]
    internal static class PatchEnemyValuableStart
    {
        private static readonly AccessTools.FieldRef<EnemyValuable, bool> HasExplosion =
            AccessTools.FieldRefAccess<EnemyValuable, bool>("hasExplosion");

        private static void Postfix(EnemyValuable __instance)
        {
            if (!Plugin.NoOrbExplosion.Value) return;
            try { HasExplosion(__instance) = false; }
            catch (Exception e) { Plugin.Log?.LogWarning("Orb explosion patch failed: " + e.Message); }
        }
    }

    // ---- Shop fallback ----
    [HarmonyPatch(typeof(ShopManager), "Awake")]
    internal static class PatchShopAwake
    {
        private static void Postfix(ShopManager __instance)
        {
            if (!Plugin.MoreShopItems.Value) return;
            try
            {
                __instance.itemSpawnTargetAmount = Plugin.ShopItems.Value;
                __instance.itemConsumablesAmount = Plugin.ShopConsumables.Value;
                __instance.itemUpgradesAmount = Plugin.ShopUpgrades.Value;
                __instance.itemHealthPacksAmount = Plugin.ShopHealthPacks.Value;
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Shop patch failed: " + e.Message); }
        }
    }

    // ---- Enemy tracking for built-in bars ----
    [HarmonyPatch(typeof(EnemyHealth), "Awake")]
    internal static class PatchEnemyAwake
    {
        private static void Postfix(EnemyHealth __instance)
        {
            if (!Plugin.Enemies.Contains(__instance)) Plugin.Enemies.Add(__instance);
        }
    }

    // ---- Drop a random item on death ----
    [HarmonyPatch(typeof(EnemyHealth), "DeathRPC")]
    internal static class PatchEnemyDeath
    {
        private static void Postfix(EnemyHealth __instance, PhotonMessageInfo _info)
        {
            if (!Plugin.DropAnyItem.Value) return;
            int chance = Mathf.Clamp(Plugin.DropChance.Value, 0, 100);
            if (chance <= 0) return;
            try
            {
                if (!SemiFunc.MasterOnlyRPC(_info)) return;
                if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

                // One drop per monster, even when the monster has several EnemyHealth parts.
                EnemyParent owner = __instance.GetComponentInParent<EnemyParent>();
                int id = owner != null ? owner.GetInstanceID() : __instance.GetInstanceID();
                if (!Plugin.DropDone.Add(id)) return;

                if (UnityEngine.Random.Range(0, 100) >= chance) return;

                Item item = PickRandomItem();
                if (item == null)
                {
                    Plugin.Log?.LogWarning("Drop skipped: itemDictionary is empty.");
                    return;
                }
                if (item.prefab == null || !item.prefab.IsValid())
                {
                    Plugin.Log?.LogWarning("Drop skipped: '" + item.itemName + "' has no prefab.");
                    return;
                }

                // Drop visibly on the walkable floor below the corpse. Flying / ceiling enemies
                // used to drop at ceiling height or inside their own model, so nobody saw it.
                Vector3 basePos = __instance.transform.position;
                if (owner != null)
                {
                    Vector3 op = owner.transform.position;
                    if (op.sqrMagnitude > 0.01f) basePos = op;
                }
                Vector3 dir = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                dir.Normalize();
                Vector3 pos = FindDropPosition(basePos, dir);

                GameObject spawnedGo = null;
                if (!GameManager.Multiplayer())
                {
                    GameObject prefab = item.prefab.Prefab;
                    if (prefab == null) prefab = Resources.Load<GameObject>(item.prefab.ResourcePath);
                    if (prefab != null)
                    {
                        UnityEngine.Object spawned = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
                        spawnedGo = spawned as GameObject;
                    }
                }
                else
                {
                    spawnedGo = PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, pos, Quaternion.identity, 0);
                }
                bool ok = spawnedGo != null;
                if (ok)
                {
                    try
                    {
                        Rigidbody rb = spawnedGo.GetComponent<Rigidbody>();
                        if (rb == null) rb = spawnedGo.GetComponentInChildren<Rigidbody>();
                        if (rb != null)
                        {
                            rb.position = pos;
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                            // Gentle hop only - no horizontal launch that could throw it into a wall/pit.
                            rb.AddForce(Vector3.up * (0.5f * rb.mass), ForceMode.Impulse);
                        }
                    }
                    catch { }
                }

                if (Plugin.Log != null)
                    Plugin.Log.LogInfo("Drop from " + (owner != null ? owner.name : __instance.name) +
                                       ": " + item.itemName + (ok ? " ok at " + pos.ToString("F1") : " FAILED (prefab not in Resources?)"));
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Item drop failed: " + e.Message); }
        }

        private static Vector3 FindDropPosition(Vector3 basePos, Vector3 dir)
        {
            // Use every raycast layer (map mods put floors on different layers than "Default").
            int mask = Physics.DefaultRaycastLayers;
            Vector3 floor;
            bool found = TryFindFloor(basePos, mask, out floor);
            if (!found) found = TryFindFloor(basePos, ~0, out floor);

            if (found)
            {
                Vector3 chosen;
                if (TryPickAround(floor, dir, mask, out chosen)) return chosen;
            }

            // Fallback: nearest non-truck LevelPoint, but spread drops around it and avoid
            // stacking multiple kills in the same room on the exact same spot.
            try
            {
                List<LevelPoint> points = SemiFunc.LevelPointsGetAll();
                LevelPoint bestP = null;
                float bestD = float.MaxValue;
                if (points != null)
                {
                    for (int i = 0; i < points.Count; i++)
                    {
                        LevelPoint p = points[i];
                        if (p == null || p.Truck) continue;
                        float d = (p.transform.position - basePos).sqrMagnitude;
                        if (d < bestD) { bestD = d; bestP = p; }
                    }
                }
                if (bestP != null)
                {
                    Vector3 pp = bestP.transform.position;
                    for (int attempt = 0; attempt < 16; attempt++)
                    {
                        float ang = UnityEngine.Random.Range(0f, 360f);
                        float rad = attempt < 8 ? UnityEngine.Random.Range(0.45f, 0.95f) : UnityEngine.Random.Range(0.95f, 1.6f);
                        Vector3 off = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * rad;
                        Vector3 probe = pp + off;
                        Vector3 fl;
                        if (TryFindFloor(probe + Vector3.up * 1.5f, mask, out fl)) probe = fl;
                        Vector3 cand = probe + Vector3.up * 0.65f;
                        if (IsDropSpotFree(cand, mask)) { RememberDrop(cand); return cand; }
                    }
                    Vector3 c2 = pp + Vector3.up * 0.65f;
                    RememberDrop(c2);
                    return c2;
                }
            }
            catch { }

            // Last resort: spread around the corpse itself.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float ang = UnityEngine.Random.Range(0f, 360f);
                Vector3 cand = basePos + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * UnityEngine.Random.Range(0.4f, 0.9f) + Vector3.up * 0.65f;
                if (IsDropSpotFree(cand, mask)) { RememberDrop(cand); return cand; }
            }
            Vector3 final = basePos + Vector3.up * 0.65f;
            RememberDrop(final);
            return final;
        }

        private static bool TryFindFloor(Vector3 basePos, int mask, out Vector3 floor)
        {
            floor = basePos;
            bool found = false;
            float bestY = float.NegativeInfinity;
            try
            {
                RaycastHit[] hits = Physics.RaycastAll(basePos + Vector3.up * 0.9f, Vector3.down, 80f, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    RaycastHit h = hits[i];
                    if (h.collider == null || h.collider.isTrigger) continue;
                    if (h.normal.y < 0.5f) continue;
                    if (h.point.y > basePos.y + 0.2f) continue;          // ceiling / roof above the corpse
                    if (h.collider.GetComponentInParent<EnemyParent>() != null) continue;
                    if (h.collider.GetComponentInParent<PlayerAvatar>() != null) continue;
                    if (h.collider.GetComponentInParent<ItemAttributes>() != null) continue;
                    if (h.collider.GetComponentInParent<PhysGrabObject>() != null) continue;
                    if (!found || h.point.y > bestY) { found = true; bestY = h.point.y; floor = h.point; }
                }
            }
            catch { }
            return found;
        }

        private static bool TryPickAround(Vector3 floor, Vector3 dir, int mask, out Vector3 chosen)
        {
            chosen = floor + Vector3.up * 0.65f;
            float[] radii = { 0.55f, 0.9f, 1.25f, 0.35f };
            for (int r = 0; r < radii.Length; r++)
            {
                for (int k = 0; k < 8; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * dir;
                    Vector3 cand = floor + Vector3.up * 0.65f + d * radii[r];
                    if (IsDropSpotFree(cand, mask)) { RememberDrop(cand); chosen = cand; return true; }
                }
            }
            if (IsDropSpotFree(chosen, mask)) { RememberDrop(chosen); return true; }
            return false;
        }

        private static bool IsDropSpotFree(Vector3 pos, int mask)
        {
            try
            {
                if (Physics.CheckSphere(pos, 0.32f, mask, QueryTriggerInteraction.Ignore)) return false;
                for (int i = 0; i < Plugin.RecentDropPos.Count; i++)
                    if ((Plugin.RecentDropPos[i] - pos).sqrMagnitude < 0.8f * 0.8f) return false;
            }
            catch { return false; }
            return true;
        }

        private static void RememberDrop(Vector3 pos)
        {
            Plugin.RecentDropPos.Add(pos);
            if (Plugin.RecentDropPos.Count > 40) Plugin.RecentDropPos.RemoveAt(0);
        }

        private static Item PickRandomItem()
        {
            StatsManager sm = StatsManager.instance;
            if (sm == null || sm.itemDictionary == null) return null;
            List<Item> pool = new List<Item>();
            foreach (Item it in sm.itemDictionary.Values)
            {
                // Only real, enabled, physical shop items with a valid prefab path.
                // Upgrades / disabled entries / non-physical items would spawn nothing or
                // an invisible object through PhotonNetwork.InstantiateRoomObject.
                if (it == null || it.disabled || !it.physicalItem) continue;
                if (it.prefab == null || !it.prefab.IsValid()) continue;
                if (string.IsNullOrEmpty(it.prefab.ResourcePath)) continue;
                pool.Add(it);
            }
            if (pool.Count == 0) return null;
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }
    }

    // ---- Spawn guard: fix the chosen first spawn point ----
    [HarmonyPatch(typeof(EnemyDirector), "FirstSpawnPointAdd")]
    internal static class PatchFirstSpawn
    {
        private static void Postfix(EnemyParent _enemyParent)
        {
            if (!Plugin.SpawnGuard.Value && !Plugin.NoPlayerRoomSpawn.Value) return;
            if (_enemyParent == null) return;
            try
            {
                LevelPoint cur = Refs.FirstPoint(_enemyParent);
                bool bad = cur == null;
                if (!bad && Plugin.SpawnGuard.Value)
                    bad = Vector3.Distance(cur.transform.position, Plugin.TruckPosition()) < Plugin.MinTruckDistance.Value;
                if (!bad && Plugin.NoPlayerRoomSpawn.Value)
                    bad = Plugin.InAnyPlayerRoom(cur);
                if (!bad) return;

                LevelPoint safe = Plugin.PickSafePoint();
                if (safe != null) Refs.FirstPoint(_enemyParent) = safe;
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Spawn point fix failed: " + e.Message); }
        }
    }

    // ---- Spawn guard: relocate monsters that spawn too close ----
    [HarmonyPatch(typeof(EnemyParent), "SpawnRPC")]
    internal static class PatchSpawnRpc
    {
        private static void Prefix(EnemyParent __instance, PhotonMessageInfo _info)
        {
            if (!Plugin.SpawnGuard.Value && !Plugin.NoPlayerRoomSpawn.Value) return;
            try
            {
                if (!SemiFunc.MasterOnlyRPC(_info)) return;
                if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

                Vector3 pos = __instance.transform.position;
                bool bad = Plugin.SpawnGuard.Value &&
                           Vector3.Distance(pos, Plugin.TruckPosition()) < Plugin.MinTruckDistance.Value;
                if (!bad && Plugin.NoPlayerRoomSpawn.Value)
                    bad = Plugin.NearAnyPlayer(pos, 6f);
                if (!bad) return;

                LevelPoint safe = Plugin.PickSafePoint();
                if (safe != null)
                {
                    // Move BEFORE Enemy.Spawn() runs so the navmesh agent starts on the right spot.
                    __instance.transform.position = safe.transform.position;
                    if (Plugin.Log != null)
                        Plugin.Log.LogInfo("Spawn guard: moved " + __instance.name + " to a safe point.");
                }
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Spawn relocate failed: " + e.Message); }
        }
    }

    // ---- Cosmetic boxes ----
    [HarmonyPatch(typeof(ValuableDirector), "Awake")]
    internal static class PatchValuableDirectorAwake
    {
        private static void Postfix(ValuableDirector __instance)
        {
            if (!Plugin.MoreCosmeticBoxes.Value) return;
            try
            {
                Plugin.CosmeticSpawned = 0;
                Plugin.CosmeticPlanIndex = 0;
                Plugin.DropDone.Clear();
                Plugin.RecentDropPos.Clear();
                BuildPlan();
                __instance.cosmeticWorldObjectsSpawnCurve = FlatCurve();
                if (__instance.cosmeticWorldObjectSetups == null || __instance.cosmeticWorldObjectSetups.Count == 0)
                {
                    // Custom map / old map mod without cosmetic setups: provide the 4 default
                    // vanilla prefabs so the spawn loop can run (fallback will fill the rest).
                    var defaults = new List<ValuableDirector.CosmeticWorldObjectSetup>();
                    for (int r = 0; r < 4; r++)
                    {
                        var setup = new ValuableDirector.CosmeticWorldObjectSetup();
                        setup.rarity = (SemiFunc.Rarity)r;
                        setup.volume = (ValuableVolume.Type)Mathf.Min(r, 3);
                        setup.chanceCurve = FlatCurve();
                        var pr = new PrefabRef();
                        string path = Plugin.DefaultCosmeticPath((SemiFunc.Rarity)r);
                        GameObject prefab = Resources.Load<GameObject>(path);
                        if (prefab != null) pr.SetPrefab(prefab, path);
                        setup.prefab = pr;
                        defaults.Add(setup);
                    }
                    __instance.cosmeticWorldObjectSetups = defaults;
                    if (Plugin.Log != null) Plugin.Log.LogInfo("Cosmetic setups were missing on this map -> using default setups.");
                }
                if (__instance.cosmeticWorldObjectSetups != null)
                {
                    foreach (ValuableDirector.CosmeticWorldObjectSetup setup in __instance.cosmeticWorldObjectSetups)
                        if (setup != null) setup.chanceCurve = FlatCurve();
                }
                if (Plugin.Log != null) Plugin.Log.LogInfo("Cosmetic box spawn curve forced to 100%.");
                Watchdog.Mark("level generation starting (ValuableDirector.awake done)");
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Cosmetic curve patch failed: " + e.Message); }
        }

        internal static AnimationCurve FlatCurve()
        {
            return new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f));
        }

        // One box of every rarity first (Common / Uncommon / Rare / UltraRare),
        // then the remaining slots at random, then shuffle the whole list.
        // Requirement: at least 4 UltraRare boxes when total >= 4.
        private static void BuildPlan()
        {
            Plugin.CosmeticPlan.Clear();
            int total = Mathf.Clamp(Plugin.CosmeticBoxMultiplier.Value, 1, 20);

            int ultra = Mathf.Min(4, total);
            for (int i = 0; i < ultra; i++)
                Plugin.CosmeticPlan.Add(SemiFunc.Rarity.UltraRare);

            for (int r = 0; r < 3 && Plugin.CosmeticPlan.Count < total; r++)
                Plugin.CosmeticPlan.Add((SemiFunc.Rarity)r);

            while (Plugin.CosmeticPlan.Count < total)
                Plugin.CosmeticPlan.Add((SemiFunc.Rarity)UnityEngine.Random.Range(0, 4));

            for (int i = Plugin.CosmeticPlan.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                SemiFunc.Rarity tmp = Plugin.CosmeticPlan[i];
                Plugin.CosmeticPlan[i] = Plugin.CosmeticPlan[j];
                Plugin.CosmeticPlan[j] = tmp;
            }

            if (Plugin.Log != null)
                Plugin.Log.LogInfo("Cosmetic plan for this level: " + string.Join(", ",
                    Plugin.CosmeticPlan.ConvertAll(r => r.ToString()).ToArray()));
        }
    }

    // Vanilla caps how many boxes you may EXTRACT: ExtractRPC refuses while
    // (already extracted) > CosmeticWorldObjectLevelLoopsClampedGet(). On level 1 that
    // value is 0, so vanilla lets you extract exactly ONE box - the rest would be dead
    // weight. Raising this same value also makes the vanilla spawn loop run more times,
    // so boxes are spawned by the game itself instead of being duplicated by us.
    [HarmonyPatch(typeof(ValuableDirector), "CosmeticWorldObjectLevelLoopsClampedGet")]
    internal static class PatchCosmeticLoops
    {
        private static void Postfix(ref int __result)
        {
            if (!Plugin.MoreCosmeticBoxes.Value) return;
            // Headroom: the spawn loop needs spare iterations because a rarity can run out
            // of free volumes. The real number of boxes is capped in PatchCosmeticSpawn.
            int want = Mathf.Max(1, Plugin.CosmeticBoxMultiplier.Value) + 4;
            if (__result < want) __result = want;
        }
    }

    [HarmonyPatch(typeof(ValuableDirector), "SpawnCosmeticWorldObject")]
    internal static class PatchCosmeticSpawn
    {
        private static bool Prefix(ValuableDirector __instance, ref SemiFunc.Rarity _cosmeticRarity,
                                   int[] _volumeIndex, List<ValuableVolume>[] _volumes)
        {
            if (!Plugin.MoreCosmeticBoxes.Value) return true;

            int target = Mathf.Max(1, Plugin.CosmeticBoxMultiplier.Value);
            if (Plugin.CosmeticSpawned >= target) return false;

            try
            {
                List<ValuableDirector.CosmeticWorldObjectSetup> setups = __instance.cosmeticWorldObjectSetups;
                if (setups == null || setups.Count == 0) return false;

                int pick = -1;

                // Preferred: the rarity the plan wants next.
                if (Plugin.CosmeticPlanIndex < Plugin.CosmeticPlan.Count)
                {
                    int wanted = (int)Plugin.CosmeticPlan[Plugin.CosmeticPlanIndex];
                    if (HasFreeVolume(setups, _volumeIndex, _volumes, wanted))
                    {
                        pick = wanted;
                        Plugin.CosmeticPlanIndex++;
                    }
                }

                // That rarity has no free volume left - take any rarity that still has one.
                if (pick < 0)
                {
                    for (int i = 0; i < setups.Count; i++)
                    {
                        if (HasFreeVolume(setups, _volumeIndex, _volumes, i)) { pick = i; break; }
                    }
                }

                if (pick < 0) return false;

                _cosmeticRarity = (SemiFunc.Rarity)pick;
                Plugin.CosmeticSpawned++;
                Watchdog.Mark("cosmetic box " + Plugin.CosmeticSpawned + "/" + target + " (" + _cosmeticRarity + ")");
                if (Plugin.Log != null)
                    Plugin.Log.LogInfo("Cosmetic box " + Plugin.CosmeticSpawned + "/" + target +
                                       " spawned: " + _cosmeticRarity);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("Cosmetic spawn plan failed: " + e.Message);
                return true;
            }
        }

        private static bool HasFreeVolume(List<ValuableDirector.CosmeticWorldObjectSetup> setups,
                                          int[] idx, List<ValuableVolume>[] vols, int rarity)
        {
            if (setups == null || rarity < 0 || rarity >= setups.Count) return false;
            ValuableDirector.CosmeticWorldObjectSetup setup = setups[rarity];
            if (setup == null) return false;
            if (setup.prefab == null || !setup.prefab.IsValid()) return false;
            int v = (int)setup.volume;
            if (idx == null || vols == null || v < 0 || v >= vols.Length || v >= idx.Length) return false;
            if (vols[v] == null) return false;
            return idx[v] < vols[v].Count;
        }
    }

    // ---- Level generation probes (diagnostics only, no behaviour change) ----
    // These three marks bracket the phases of level generation so that, if the game
    // blocks its main thread, the watchdog log names the phase that never finished.
    [HarmonyPatch(typeof(LevelGenerator), "PrefabsPrepare")]
    internal static class ProbePrefabsPrepare
    {
        private static void Prefix()
        {
            Watchdog.Mark("loading prefabs for the level (PrefabsPrepare)");
        }
    }

    [HarmonyPatch(typeof(ValuableDirector), "VolumesAndSwitchSetup")]
    internal static class ProbeVolumesDone
    {
        private static void Prefix()
        {
            Watchdog.Mark("valuables finished, switching volumes on");
        }
    }

    // ---- Token multiplier ----
    [HarmonyPatch(typeof(MetaManager), "CosmeticTokenAdd")]
    internal static class PatchTokenAdd
    {
        private static readonly AccessTools.FieldRef<MetaManager, List<int>> Tokens =
            AccessTools.FieldRefAccess<MetaManager, List<int>>("cosmeticTokens");

        private static void Prefix(MetaManager __instance, SemiFunc.Rarity _rarity)
        {
            int mult = Plugin.CosmeticTokenMultiplier.Value;
            // Host's setting wins for everyone who has RepoQoL installed.
            if (SemiFunc.IsMultiplayer() && !PhotonNetwork.IsMasterClient && Plugin.HostTokenMultiplier > 0)
                mult = Plugin.HostTokenMultiplier;
            if (mult <= 1) return;
            try
            {
                List<int> list = Tokens(__instance);
                if (list == null) return;
                for (int i = 1; i < mult; i++) list.Add((int)_rarity);
                CosmeticTokenUI ui = CosmeticTokenUI.instance;
                if (ui != null) ui.Setup();
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Token multiplier failed: " + e.Message); }
        }
    }

    // ---- Guard: nobody may replay a level update on the HOST ------------
    // RunManager.UpdateLevel() is the body of the UpdateLevelRPC handler, i.e. it is
    // meant to run on CLIENTS. It ends with SemiFunc.OnSceneSwitch(), which actually
    // switches the scene. SessionKit's late-join sync calls it locally on the host,
    // which is why the whole room used to drop to "Leave to Main Menu".
    // Vanilla already syncs the level to newcomers through a BUFFERED rpc
    // (RunManager line 404: RpcTarget.OthersBuffered), so blocking the host-side call
    // loses nothing.
    [HarmonyPatch(typeof(RunManager), "UpdateLevel")]
    internal static class PatchUpdateLevelGuard
    {
        private static bool Prefix(string _levelName)
        {
            try
            {
                if (PhotonNetwork.IsMasterClient && SemiFunc.IsMultiplayer())
                {
                    Plugin.Log?.LogWarning("Blocked UpdateLevel('" + _levelName +
                        "') on the host - this call is client-only and would switch the whole room's scene.");
                    return false;
                }
            }
            catch { }
            return true;
        }
    }

    // Prints the exact Photon refusal code on the CLIENT side, so "I can't join"
    // becomes a number we can act on instead of a guess.
    [HarmonyPatch(typeof(NetworkConnect), "OnJoinRoomFailed")]
    internal static class PatchJoinFailedLog
    {
        private static void Prefix(short returnCode, string _cause)
        {
            Plugin.Log?.LogError("JOIN FAILED. photon code=" + returnCode + "  cause='" + _cause + "'");
        }
    }

    // ---- Network watcher -------------------------------------------------
    // Publishes the mod-set fingerprint into the Photon room so a client can tell
    // instantly whether its install matches the host, and logs the exact reason when
    // a player is kicked instead of leaving us guessing.
    public class NetWatch : MonoBehaviourPunCallbacks
    {
        private const string Key = "repoqol_fp";
        private const string TokenKey = "repoqol_tok";
        private float _nextBuffSync;
        private float _nextRoomLog;
        private float _nextTokenPublish;
        private bool? _lastOpen;

        // If the Photon room is closed, a Steam invite opens Steam but the join is
        // refused before it ever reaches us - which looks exactly like "invite did nothing".
        private void Update()
        {
            if (Plugin.ShareUpgrades != null && Plugin.ShareUpgrades.Value &&
                Time.unscaledTime >= _nextBuffSync)
            {
                _nextBuffSync = Time.unscaledTime + 2f;
                Plugin.SyncTeamUpgrades();
            }

            // Safety net: something else may close the room again (a scene reload, the
            // result screen, another mod). One cheap check per second, only the host acts.

            // Host publishes its token multiplier into the room so every modded client
            // receives the same multiplied tokens as the host set (e.g. x20).
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient && Time.unscaledTime >= _nextTokenPublish)
            {
                _nextTokenPublish = Time.unscaledTime + 1f;
                try
                {
                    int want = Mathf.Clamp(Plugin.CosmeticTokenMultiplier.Value, 1, 50);
                    ExitGames.Client.Photon.Hashtable cp = PhotonNetwork.CurrentRoom.CustomProperties;
                    int cur = 0;
                    if (cp != null && cp.ContainsKey(TokenKey))
                    {
                        string s = cp[TokenKey] as string;
                        if (!string.IsNullOrEmpty(s)) int.TryParse(s, out cur);
                    }
                    if (cur != want)
                    {
                        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
                        props[TokenKey] = want.ToString();
                        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
                    }
                }
                catch { }
            }

            if (Time.unscaledTime < _nextRoomLog) return;
            _nextRoomLog = Time.unscaledTime + 5f;
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null) return;
                bool open = PhotonNetwork.CurrentRoom.IsOpen;
                if (_lastOpen != null && _lastOpen == open) return;
                _lastOpen = open;
                Plugin.Log?.LogInfo("Room state: open=" + open +
                                    " visible=" + PhotonNetwork.CurrentRoom.IsVisible +
                                    " players=" + PhotonNetwork.CurrentRoom.PlayerCount +
                                    "/" + PhotonNetwork.CurrentRoom.MaxPlayers +
                                    " region=" + PhotonNetwork.CloudRegion);
            }
            catch { }
        }

        public override void OnJoinedRoom()
        {
            try
            {
                Plugin.Log?.LogInfo("Joined room. My fingerprint: " + Plugin.Fingerprint);
                if (PhotonNetwork.IsMasterClient)
                {
                    ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
                    props[Key] = Plugin.Fingerprint;
                    props[TokenKey] = Mathf.Clamp(Plugin.CosmeticTokenMultiplier.Value, 1, 50).ToString();
                    PhotonNetwork.CurrentRoom.SetCustomProperties(props);
                    Plugin.Log?.LogInfo("Published fingerprint and token x" + Plugin.CosmeticTokenMultiplier.Value + " to the room.");
                }
                else
                {
                    Check();
                }
            }
            catch (Exception e) { Plugin.Log?.LogWarning("NetWatch join failed: " + e.Message); }
        }

        public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable changed)
        {
            if (!PhotonNetwork.IsMasterClient) Check();
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            Plugin.Log?.LogInfo("Player entered: " + newPlayer.NickName +
                                " (now " + PhotonNetwork.CurrentRoom.PlayerCount + " players)");
        }

        public override void OnPlayerLeftRoom(Player other)
        {
            Plugin.Log?.LogWarning("Player LEFT: " + other.NickName + "  inactive=" + other.IsInactive);
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            if (cause == DisconnectCause.DisconnectByClientLogic || cause == DisconnectCause.ApplicationQuit)
                Plugin.Log?.LogInfo("Disconnected (" + cause + ")");
            else
                Plugin.Log?.LogError("DISCONNECTED. Photon cause = " + cause);
        }

        private static void Check()
        {
            try
            {
                ExitGames.Client.Photon.Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
                if (props == null) return;
                if (props.ContainsKey(TokenKey))
                {
                    string ts = props[TokenKey] as string;
                    int tv = 0;
                    if (!string.IsNullOrEmpty(ts) && int.TryParse(ts, out tv) && tv >= 1 && tv <= 50)
                    {
                        if (Plugin.HostTokenMultiplier != tv)
                            Plugin.Log?.LogInfo("Host token multiplier = x" + tv);
                        Plugin.HostTokenMultiplier = tv;
                    }
                }
                if (!props.ContainsKey(Key)) return;
                string host = props[Key] as string;
                if (string.IsNullOrEmpty(host)) return;

                if (!string.Equals(host, Plugin.Fingerprint, StringComparison.OrdinalIgnoreCase))
                {
                    Plugin.MismatchWarning = "MOD KHONG KHOP!  host=" + host + "   ban=" + Plugin.Fingerprint;
                    Plugin.Log?.LogError("FINGERPRINT MISMATCH -> host=" + host +
                                         " mine=" + Plugin.Fingerprint + " (" + Plugin.PluginCount + " plugins)");
                }
                else
                {
                    Plugin.MismatchWarning = null;
                    Plugin.Log?.LogInfo("Fingerprint matches the host (" + host + ").");
                }
            }
            catch { }
        }
    }

    // ---- Watchdog ------------------------------------------------------
    // The game can block its main thread for a long time while a level is generated
    // (heavy modpacks + modded maps). Windows then shows "REPO.exe is not responding".
    // This thread notices that no frame happened for a while and writes down the last
    // step RepoQoL reached, so a freeze can be traced to one exact line instead of guessed.
    internal static class Watchdog
    {
        private static volatile string _marker = "plugin.awake";
        private static int _frame;
        private static bool _started;
        private static string _path;

        internal static void Mark(string marker) { _marker = marker; }
        internal static void Tick() { _frame++; }

        internal static void Start()
        {
            if (_started) return;
            _started = true;
            try
            {
                _path = Path.Combine(Paths.BepInExRootPath, "RepoQoL_watchdog.log");
                File.WriteAllText(_path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                    "  watchdog started (game " + Application.version + ")\n");
            }
            catch { _path = null; }

            try
            {
                Thread t = new Thread(Loop) { IsBackground = true, Name = "RepoQoL-Watchdog" };
                t.Start();
            }
            catch { }
        }

        private static void Loop()
        {
            int last = -1;
            int stuck = 0;
            while (true)
            {
                try
                {
                    Thread.Sleep(500);
                    int f = _frame;
                    if (f == last) stuck++;
                    else { last = f; stuck = 0; }

                    // 12 * 500 ms = 6 seconds with no rendered frame -> the main thread is blocked
                    if (stuck == 12)
                    {
                        Write("FROZEN for 6s. Last step: " + _marker);
                        stuck = 0;
                    }
                }
                catch { }
            }
        }

        private static void Write(string text)
        {
            if (_path == null) return;
            try { File.AppendAllText(_path, DateTime.Now.ToString("HH:mm:ss") + "  " + text + "\n"); }
            catch { }
        }
    }
}
