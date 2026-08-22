// Services/SpamGuard.cs
using System.Collections.Concurrent;
using System.Net;
using BroxDistribution1.Models;
using BroxDistribution1.Repositories;

namespace BroxDistribution1.Services
{
    public enum SpamVerdict
    {
        Allowed,
        Throttled,
        Blocked
    }

    public class SpamCheckResult
    {
        public SpamVerdict Verdict { get; init; }
        public string Message { get; init; } = "";

        public bool IsAllowed => Verdict == SpamVerdict.Allowed;

        public static SpamCheckResult Allow() => new() { Verdict = SpamVerdict.Allowed };
        public static SpamCheckResult Throttle(string message) => new() { Verdict = SpamVerdict.Throttled, Message = message };
        public static SpamCheckResult Block() => new() { Verdict = SpamVerdict.Blocked };
    }

    /// <summary>
    /// Rate limits contact form submissions. Every submission is counted against three
    /// independent keys - the client IP, the email address that was typed in, and a
    /// long lived browser cookie - so changing any single one of them does not reset
    /// the counters. A client that keeps hitting the limits is written to blocked.json
    /// and refused from then on.
    /// </summary>
    public class SpamGuard
    {
        public const string DeviceCookieName = "brox_cid";

        private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan HourWindow = TimeSpan.FromHours(1);
        private static readonly TimeSpan DayWindow = TimeSpan.FromHours(24);
        private const int MaxPerHour = 3;
        private const int MaxPerDay = 5;
        private const int StrikesBeforeBlock = 3;
        private const int MaxTrackedClients = 5000;

        private readonly BlockedClientRepository _blockedRepository;
        private readonly SubmissionLogRepository _submissionLog;
        private readonly ConcurrentDictionary<string, ClientActivity> _activity = new();
        private readonly SemaphoreSlim _blockLock = new(1, 1);
        private readonly SemaphoreSlim _loadLock = new(1, 1);

        private HashSet<string>? _blockedKeys;
        private bool _historyLoaded;

        public SpamGuard(BlockedClientRepository blockedRepository, SubmissionLogRepository submissionLog)
        {
            _blockedRepository = blockedRepository;
            _submissionLog = submissionLog;
        }

        /// <summary>
        /// Replays the submissions from disk into memory the first time the guard is
        /// used after a restart, so an idle spin-down does not hand every spammer a
        /// clean slate.
        /// </summary>
        private async Task EnsureHistoryLoadedAsync()
        {
            if (_historyLoaded)
                return;

            await _loadLock.WaitAsync();
            try
            {
                if (_historyLoaded)
                    return;

                var cutoff = DateTime.UtcNow - DayWindow;
                var recent = await _submissionLog.GetSince(cutoff);

                foreach (var record in recent)
                {
                    var activity = _activity.GetOrAdd(record.Key, _ => new ClientActivity());
                    lock (activity)
                    {
                        activity.Submissions.Add(record.At);
                        if (activity.LastAt is null || record.At > activity.LastAt)
                            activity.LastAt = record.At;
                    }
                }

                _historyLoaded = true;
                Console.WriteLine($"🛡️ Spam guard replayed {recent.Count} submission(s) from the last 24h");

                await PruneLogAsync(cutoff);
            }
            catch (Exception ex)
            {
                // A damaged log must not take the contact form down - carry on with
                // an empty history rather than throwing on every request.
                _historyLoaded = true;
                Console.WriteLine($"❌ Could not replay submission log: {ex.Message}");
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private async Task PruneLogAsync(DateTime cutoff)
        {
            var all = await _submissionLog.GetAllAsync();
            var stale = all.Where(r => r.At < cutoff).ToList();

            foreach (var record in stale)
                await _submissionLog.DeleteAsync(record.Id);

            if (stale.Count > 0)
                Console.WriteLine($"🧹 Pruned {stale.Count} expired submission record(s)");
        }

        /// <summary>
        /// Decides whether this submission may go through. Does not record it -
        /// call <see cref="RecordAsync"/> once the message has actually been sent.
        /// </summary>
        public async Task<SpamCheckResult> CheckAsync(string ip, string? email, string? deviceId)
        {
            await EnsureHistoryLoadedAsync();

            var keys = BuildKeys(ip, email, deviceId);

            if (await IsBlockedAsync(keys))
            {
                Console.WriteLine($"🚫 Blocked client refused: {string.Join(", ", keys)}");
                return SpamCheckResult.Block();
            }

            var now = DateTime.UtcNow;

            foreach (var key in keys)
            {
                var activity = _activity.GetOrAdd(key, _ => new ClientActivity());

                lock (activity)
                {
                    activity.Prune(now);

                    var sinceLast = activity.LastAt.HasValue ? now - activity.LastAt.Value : TimeSpan.MaxValue;
                    if (sinceLast < Cooldown)
                    {
                        var wait = (int)Math.Ceiling((Cooldown - sinceLast).TotalSeconds);
                        activity.Strikes++;
                        Console.WriteLine($"⏱️ Cooldown hit for {key} (strike {activity.Strikes})");
                        return MaybeBlock(activity, key, "Too many submissions in a row",
                            $"Please wait {wait} seconds before sending another message.");
                    }

                    if (activity.CountSince(now - HourWindow) >= MaxPerHour)
                    {
                        activity.Strikes++;
                        Console.WriteLine($"⏱️ Hourly limit hit for {key} (strike {activity.Strikes})");
                        return MaybeBlock(activity, key, "Exceeded hourly submission limit",
                            "You have already sent us several messages in the last hour. Please try again later.");
                    }

                    if (activity.CountSince(now - DayWindow) >= MaxPerDay)
                    {
                        activity.Strikes++;
                        Console.WriteLine($"⏱️ Daily limit hit for {key} (strike {activity.Strikes})");
                        return MaybeBlock(activity, key, "Exceeded daily submission limit",
                            "You have reached the daily limit for this form. Please email us directly at info@broxdistribution.co.uk.");
                    }
                }
            }

            return SpamCheckResult.Allow();
        }

        /// <summary>Records a submission that was actually accepted, in memory and on disk.</summary>
        public async Task RecordAsync(string ip, string? email, string? deviceId)
        {
            var now = DateTime.UtcNow;

            foreach (var key in BuildKeys(ip, email, deviceId))
            {
                var activity = _activity.GetOrAdd(key, _ => new ClientActivity());
                lock (activity)
                {
                    activity.Prune(now);
                    activity.Submissions.Add(now);
                    activity.LastAt = now;
                }

                try
                {
                    await _submissionLog.AddAsync(new SubmissionRecord { Key = key, At = now });
                }
                catch (Exception ex)
                {
                    // Losing a record only weakens the limit, it must not fail the request.
                    Console.WriteLine($"❌ Could not persist submission for {key}: {ex.Message}");
                }
            }

            SweepIfCrowded(now);
        }

        /// <summary>
        /// Counts an obvious bot signal (honeypot filled, form submitted instantly).
        /// Three of these and the client is blocked outright.
        /// </summary>
        public void RecordBotSignal(string ip, string? email, string? deviceId, string reason)
        {
            Console.WriteLine($"🤖 Bot signal from {ip}: {reason}");

            foreach (var key in BuildKeys(ip, email, deviceId))
            {
                var activity = _activity.GetOrAdd(key, _ => new ClientActivity());
                lock (activity)
                {
                    activity.Strikes++;
                    MaybeBlock(activity, key, reason, "");
                }
            }
        }

        private SpamCheckResult MaybeBlock(ClientActivity activity, string key, string reason, string throttleMessage)
        {
            if (activity.Strikes >= StrikesBeforeBlock)
            {
                // Fire and forget - the block is persisted in the background, the in
                // memory set is updated immediately so the next request already sees it.
                _ = BlockAsync(key, reason);
                return SpamCheckResult.Block();
            }

            return SpamCheckResult.Throttle(throttleMessage);
        }

        private async Task BlockAsync(string key, string reason)
        {
            await _blockLock.WaitAsync();
            try
            {
                _blockedKeys ??= await LoadBlockedKeysAsync();

                if (_blockedKeys.Contains(key))
                    return;

                _blockedKeys.Add(key);

                await _blockedRepository.AddAsync(new BlockedClient
                {
                    Key = key,
                    Reason = reason,
                    BlockedAt = DateTime.UtcNow
                });

                Console.WriteLine($"⛔ Permanently blocked {key}: {reason}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Could not persist block for {key}: {ex.Message}");
            }
            finally
            {
                _blockLock.Release();
            }
        }

        private async Task<bool> IsBlockedAsync(IEnumerable<string> keys)
        {
            if (_blockedKeys is null)
            {
                await _blockLock.WaitAsync();
                try
                {
                    _blockedKeys ??= await LoadBlockedKeysAsync();
                }
                finally
                {
                    _blockLock.Release();
                }
            }

            return keys.Any(k => _blockedKeys!.Contains(k));
        }

        private async Task<HashSet<string>> LoadBlockedKeysAsync()
        {
            var blocked = await _blockedRepository.GetAllAsync();
            var keys = blocked.Select(b => b.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Console.WriteLine($"🛡️ Spam guard loaded {keys.Count} blocked client(s)");
            return keys;
        }

        private static List<string> BuildKeys(string ip, string? email, string? deviceId)
        {
            var keys = new List<string>();

            if (!string.IsNullOrWhiteSpace(ip))
                keys.Add($"ip:{ip.Trim().ToLowerInvariant()}");

            if (!string.IsNullOrWhiteSpace(email))
                keys.Add($"mail:{email.Trim().ToLowerInvariant()}");

            if (!string.IsNullOrWhiteSpace(deviceId))
                keys.Add($"dev:{deviceId.Trim().ToLowerInvariant()}");

            return keys;
        }

        /// <summary>Drops clients that have been quiet for a day so the dictionary cannot grow forever.</summary>
        private void SweepIfCrowded(DateTime now)
        {
            if (_activity.Count <= MaxTrackedClients)
                return;

            foreach (var pair in _activity)
            {
                lock (pair.Value)
                {
                    if (pair.Value.LastAt.HasValue && now - pair.Value.LastAt.Value < DayWindow)
                        continue;
                }

                _activity.TryRemove(pair.Key, out _);
            }
        }

        /// <summary>
        /// The caller's IP as seen from outside. Render puts the real address in
        /// X-Forwarded-For, but a client can prepend fake entries to that header, so the
        /// last public address in the list is used rather than the first.
        /// </summary>
        public static string GetClientIp(HttpContext context)
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var hops = forwarded
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();

                var publicHop = hops.LastOrDefault(IsPublicAddress);
                if (publicHop is not null)
                    return publicHop;

                if (hops.Count > 0)
                    return hops[^1];
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }

        private static bool IsPublicAddress(string candidate)
        {
            if (!IPAddress.TryParse(candidate, out var address))
                return false;

            if (IPAddress.IsLoopback(address))
                return false;

            var bytes = address.GetAddressBytes();

            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                if (bytes[0] == 10) return false;
                if (bytes[0] == 127) return false;
                if (bytes[0] == 169 && bytes[1] == 254) return false;
                if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return false;
                if (bytes[0] == 192 && bytes[1] == 168) return false;
            }
            else
            {
                // fc00::/7 unique local, fe80::/10 link local
                if ((bytes[0] & 0xFE) == 0xFC) return false;
                if (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80) return false;
            }

            return true;
        }

        /// <summary>Reads the browser's device cookie, creating one if this is a first visit.</summary>
        public static string EnsureDeviceId(HttpContext context)
        {
            if (context.Request.Cookies.TryGetValue(DeviceCookieName, out var existing) &&
                !string.IsNullOrWhiteSpace(existing))
            {
                return existing;
            }

            var deviceId = Guid.NewGuid().ToString("N");

            context.Response.Cookies.Append(DeviceCookieName, deviceId, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });

            return deviceId;
        }

        private class ClientActivity
        {
            public List<DateTime> Submissions { get; } = new();
            public DateTime? LastAt { get; set; }
            public int Strikes { get; set; }

            public int CountSince(DateTime cutoff) => Submissions.Count(s => s >= cutoff);

            public void Prune(DateTime now)
            {
                var cutoff = now - DayWindow;
                Submissions.RemoveAll(s => s < cutoff);
            }
        }
    }
}
