using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public readonly struct LeaderboardEntry
{
    public int Rank { get; }
    public string DisplayName { get; }
    public long Score { get; }
    public bool IsCurrentPlayer { get; }

    public LeaderboardEntry(int rank, string displayName, long score, bool isCurrentPlayer)
    {
        Rank = rank;
        DisplayName = displayName;
        Score = score;
        IsCurrentPlayer = isCurrentPlayer;
    }
}

// Bind an authenticated provider once per account. Scope is a private, stable storage key.
// The server must derive identity from the session and atomically apply max(best, score)
// with the run ID as its idempotency key.
public interface ILeaderboardProvider
{
    string Scope { get; }
    Task SubmitBestAsync(string runId, long score);
    Task<IReadOnlyList<LeaderboardEntry>> FetchAsync();
}

public static class LeaderboardService
{
    private static Session current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        current = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        SimulateOffline = false;
        ShowSampleRows = true;
        UseTestProfile("local");
#endif
    }

    public static string Label => current == null ? "Service unavailable" :
        IsDevelopment ? "Preview - sample players" : "Global rankings";

    public static void Configure(ILeaderboardProvider provider)
    {
        current = provider == null ? null : new Session(provider);
    }

    public static async Task<IReadOnlyList<LeaderboardEntry>> FetchAsync()
    {
        var session = current ?? throw new InvalidOperationException("Leaderboard unavailable.");
        await session.FlushAsync();
        var rows = await session.Provider.FetchAsync();
        if (session != current) throw new OperationCanceledException();
        return rows;
    }

    // Capture the owning account at start, so a login change cannot transfer a run.
    internal static string AccountScope => current?.Provider.Scope;

    internal static void Record(string scope, string runId, long score)
    {
        if (current != null && scope == AccountScope && score > 0)
            current.Enqueue(runId, score);
    }

    private sealed class Session
    {
        [Serializable]
        private sealed class Pending
        {
            public string runId;
            public long score;
        }

        public readonly ILeaderboardProvider Provider;
        private readonly string key;
        private Pending pending;
        private Task delivery;

        public Session(ILeaderboardProvider provider)
        {
            Provider = provider;
            key = "RiftNode.Leaderboard.Pending." + provider.Scope;
            if (!PlayerPrefs.HasKey(key)) return;
            try
            {
                pending = JsonUtility.FromJson<Pending>(PlayerPrefs.GetString(key));
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Invalid leaderboard retry data.");
            }
        }

        public void Enqueue(string runId, long score)
        {
            // Only the best unsent score matters. Bound storage during long outages.
            if (pending == null || score > pending.score)
            {
                pending = new Pending { runId = runId, score = score };
                PlayerPrefs.SetString(key, JsonUtility.ToJson(pending));
                PlayerPrefs.Save();
            }
            _ = FlushAsync();
        }

        public Task FlushAsync()
        {
            if (delivery == null || delivery.IsCompleted)
                delivery = DeliverAsync();
            return delivery;
        }

        private async Task DeliverAsync()
        {
            while (pending != null && current == this)
            {
                var sending = pending;
                try
                {
                    await Provider.SubmitBestAsync(sending.runId, sending.score);
                }
                catch (Exception)
                {
                    // Keep the same idempotency key for the next refresh or run end.
                    return;
                }
                if (current != this || sending != pending) continue;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                pending = null;
            }
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static bool IsDevelopment => current?.Provider is PreviewProvider;
    public static bool SimulateOffline { get; set; }
    public static bool ShowSampleRows { get; set; }

    public static void UseTestProfile(string profile)
    {
        Configure(new PreviewProvider(profile));
    }

    private sealed class PreviewProvider : ILeaderboardProvider
    {
        public string Scope { get; }
        private string BestKey => "RiftNode.Leaderboard.Best." + Scope;

        public PreviewProvider(string profile)
        {
            Scope = "preview." + profile;
        }

        private long Best => long.TryParse(PlayerPrefs.GetString(BestKey), out var best) ? best : 0;

        public Task SubmitBestAsync(string runId, long score)
        {
            if (SimulateOffline) throw new InvalidOperationException("Simulated outage.");
            if (score > Best)
            {
                PlayerPrefs.SetString(BestKey, score.ToString());
                PlayerPrefs.Save();
            }
            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<LeaderboardEntry>> FetchAsync()
        {
            await Task.Delay(240);
            if (SimulateOffline) throw new InvalidOperationException("Simulated outage.");

            var entries = new List<(string name, long score, bool mine)>();
            if (ShowSampleRows)
            {
                entries.Add(("PetraExpress", 3_450_000_123L, false));
                entries.Add(("TheLongDistanceRunnerOfAmman", 1_234_567, false));
                entries.Add(("Olive", 91_000, false));
                entries.Add(("Dune", 91_000, false));
                entries.Add(("Falcon", 84_700, false));
                entries.Add(("Yara", 51_120, false));
                entries.Add(("Zaid", 35_900, false));
                entries.Add(("Dana", 12_680, false));
                entries.Add(("Zahra", 9_990, false));
                entries.Add(("Atlas", 5_015, false));
                entries.Add(("Orchid", 2_400, false));
                entries.Add(("Ayla", 840, false));
            }

            long best = Best;
            if (best > 0) entries.Add(("You", best, true));
            entries.Sort((a, b) => a.score != b.score
                ? b.score.CompareTo(a.score)
                : StringComparer.Ordinal.Compare(a.name, b.name));

            var rows = new List<LeaderboardEntry>(entries.Count);
            foreach (var entry in entries)
                rows.Add(new LeaderboardEntry(rows.Count + 1, entry.name, entry.score, entry.mine));
            return rows;
        }
    }
#else
    public static bool IsDevelopment => false;
#endif
}
