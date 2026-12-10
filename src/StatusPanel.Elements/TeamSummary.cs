using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace StatusPanelElements
{
    public static class TeamSummary
    {
        static ManualLogSource log;
        static PlayerGameplayStatsProvider provider;
        static IntPtr runPointer, snapshotPointer;
        static float nextBuild, nextFind, snapshotSeconds, lastSeconds;
        static string cached = "", lastSource = "";
        static bool warned;

        public static void Initialize(ManualLogSource logger) { log = logger; }

        public static string Build()
        {
            try
            {
                RunManager run = RunManager.Instance;
                if (run == null) return "";
                float seconds = Math.Max(0, run.GetCurrentRunTimeInSeconds());
                if (runPointer != run.Pointer || seconds + 0.5f < lastSeconds)
                {
                    runPointer = run.Pointer; provider = null; snapshotPointer = IntPtr.Zero;
                    nextBuild = nextFind = snapshotSeconds = 0; cached = "";
                }
                lastSeconds = seconds;
                if (Time.unscaledTime < nextBuild) return cached;
                nextBuild = Time.unscaledTime + 0.5f;
                if (provider == null && Time.unscaledTime >= nextFind)
                { nextFind = Time.unscaledTime + 2; provider = UnityEngine.Object.FindObjectOfType<PlayerGameplayStatsProvider>(); }
                var players = UnityEngine.Object.FindObjectsOfType<GameplayPlayerIdentity>();
                var identities = new List<GameplayPlayerIdentity>();
                foreach (var player in players) if (player != null && player.IsSpawned) identities.Add(player);
                identities.Sort((a, b) => a.IsOwner != b.IsOwner ? (a.IsOwner ? -1 : 1) : a.OwnerClientId.CompareTo(b.OwnerClientId));
                bool server = provider != null && provider.IsServer && provider.playerStatsTracker != null;
                var synced = provider == null || server ? null : provider.gameplayStats;
                if (synced == null || synced.Count == 0) snapshotPointer = IntPtr.Zero;
                if (synced != null && synced.Count > 0 && synced.Pointer != snapshotPointer)
                { snapshotPointer = synced.Pointer; snapshotSeconds = seconds; }
                var rows = new List<TeamOutputRow>();
                foreach (var identity in identities)
                {
                    var row = new TeamOutputRow { Name = identity.IsOwner ? "我" : identity.GetDisplayName(), Color = identity.IsOwner ? "ffd866" : ColorUtility.ToHtmlStringRGB(identity.PlayerColor) };
                    float damage = 0;
                    if (server)
                    {
                        var stats = provider.playerStatsTracker.GetStatsFor(identity.OwnerClientId);
                        row.Known = stats != null && stats.TryGetValue(GameplayStatType.EnemyDamageDealt, out damage);
                    }
                    else if (synced != null)
                    {
                        for (int i = 0; i < synced.Count; ++i)
                        {
                            var stats = synced[i];
                            if (stats == null || stats.ClientId != identity.OwnerClientId) continue;
                            var general = stats.GeneralStats;
                            row.Known = general != null && general.TryGetValue(GameplayStatType.EnemyDamageDealt, out damage);
                            break;
                        }
                    }
                    row.Damage = damage;
                    rows.Add(row);
                }
                string source = server ? "房主实时" : snapshotPointer != IntPtr.Zero ? "游戏同步" : "等待同步";
                string note = server ? "" : snapshotPointer != IntPtr.Zero ? "同步 " + ((int)snapshotSeconds / 60).ToString("00") + ":" + ((int)snapshotSeconds % 60).ToString("00") : "等待同步";
                cached = TeamOutput.Build(rows, server ? seconds : snapshotSeconds, note);
                if (lastSource != source && log != null) { log.LogInfo("Team output source: " + source + "; players=" + identities.Count); lastSource = source; }
                return cached;
            }
            catch (Exception ex)
            {
                if (!warned) { warned = true; if (log != null) log.LogWarning("Team output: " + ex); }
                return "<color=#78dce8><b>队伍输出</b></color>\n<size=85%>等待同步</size>";
            }
        }
    }
}
