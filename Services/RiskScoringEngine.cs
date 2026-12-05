using Sentinel.Models;

namespace Sentinel.Services;

public sealed class RiskScoringEngine
{
    public (int Score, RiskLevel Level, List<RiskRuleHit> Hits) Evaluate(
        Transaction candidate,
        Account account,
        Device device,
        Merchant merchant,
        IReadOnlyList<Transaction> history,
        RiskRuleConfig config)
    {
        var hits = new List<RiskRuleHit>();

        // 1. Velocity burst: too many transactions by the same account within N minutes
        var windowStart = candidate.TimestampUtc.AddMinutes(-config.VelocityWindowMinutes);
        var recentByAccount = history
            .Where(t => t.AccountId == candidate.AccountId &&
                        t.Id != candidate.Id &&
                        t.TimestampUtc >= windowStart &&
                        t.TimestampUtc <= candidate.TimestampUtc)
            .ToList();

        if (recentByAccount.Count + 1 >= config.VelocityMaxTransactions)
        {
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.VelocityBurst,
                Title = "Velocity Burst",
                Points = config.VelocityPoints,
                Evidence = $"{recentByAccount.Count + 1} transactions in {config.VelocityWindowMinutes} min window (limit: {config.VelocityMaxTransactions})."
            });
        }

        // 2. Impossible travel: Haversine speed between prior transaction and current exceeds threshold
        var previousTx = history
            .Where(t => t.AccountId == candidate.AccountId &&
                        t.Id != candidate.Id &&
                        t.TimestampUtc < candidate.TimestampUtc)
            .OrderByDescending(t => t.TimestampUtc)
            .FirstOrDefault();

        if (previousTx is not null)
        {
            var distanceKm = HaversineKm(previousTx.Latitude, previousTx.Longitude, candidate.Latitude, candidate.Longitude);
            var elapsedHours = Math.Max((candidate.TimestampUtc - previousTx.TimestampUtc).TotalHours, 1.0 / 60.0);
            var speedKmh = distanceKm / elapsedHours;

            if (distanceKm > 150 && speedKmh > config.ImpossibleTravelMaxSpeedKmh)
            {
                hits.Add(new RiskRuleHit
                {
                    Code = RuleCode.ImpossibleTravel,
                    Title = "Impossible Travel",
                    Points = config.ImpossibleTravelPoints,
                    Evidence = $"{previousTx.City} ({previousTx.Country}) to {candidate.City} ({candidate.Country}): {distanceKm:N0} km in {elapsedHours * 60:N0} min (~{speedKmh:N0} km/h)."
                });
            }
        }

        // 3. High-amount deviation relative to account baseline
        var baselineThreshold = Math.Max(account.AverageTransactionAmount * config.HighAmountMultiplier, config.HighAmountAbsoluteFloor);
        if (candidate.Amount >= baselineThreshold)
        {
            var ratio = account.AverageTransactionAmount > 0
                ? candidate.Amount / account.AverageTransactionAmount
                : 0m;
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.HighAmountDeviation,
                Title = "High-Amount Anomaly",
                Points = config.HighAmountPoints,
                Evidence = $"${candidate.Amount:N2} is {ratio:N1}x account average (${account.AverageTransactionAmount:N2})."
            });
        }

        // 4. Shared device across multiple distinct accounts (fraud ring indicator)
        var linkedDeviceAccounts = history
            .Where(t => t.DeviceId == candidate.DeviceId && t.AccountId != candidate.AccountId)
            .Select(t => t.AccountId)
            .Distinct()
            .ToList();

        if (linkedDeviceAccounts.Count + 1 >= config.SharedDeviceMinAccounts)
        {
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.SharedDeviceRing,
                Title = "Shared Device Ring",
                Points = config.SharedDevicePoints,
                Evidence = $"Device {device.Id} ({device.Fingerprint}) shared across {linkedDeviceAccounts.Count + 1} accounts ({string.Join(", ", linkedDeviceAccounts.Prepend(candidate.AccountId))})."
            });
        }

        // 5. Shared IP across multiple distinct accounts
        var linkedIpAccounts = history
            .Where(t => t.IpAddress == candidate.IpAddress && t.AccountId != candidate.AccountId)
            .Select(t => t.AccountId)
            .Distinct()
            .ToList();

        if (linkedIpAccounts.Count + 1 >= config.SharedIpMinAccounts)
        {
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.SharedIpRing,
                Title = "Shared IP Cluster",
                Points = config.SharedIpPoints,
                Evidence = $"IP {candidate.IpAddress} used by {linkedIpAccounts.Count + 1} distinct accounts."
            });
        }

        // 6. High-risk merchant category
        if (merchant.RiskTier == MerchantRiskTier.High)
        {
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.HighRiskMerchant,
                Title = "High-Risk Merchant",
                Points = config.HighRiskMerchantPoints,
                Evidence = $"{merchant.Name} ({merchant.Category}, {merchant.Country}) is classified as High-Risk."
            });
        }

        // 7. New / emulator device on high-value purchase
        var seenDeviceForAccount = history.Any(t => t.AccountId == candidate.AccountId && t.DeviceId == candidate.DeviceId && t.Id != candidate.Id);
        if ((!seenDeviceForAccount || device.IsEmulatorOrVpn) && candidate.Amount >= 750m)
        {
            var reason = device.IsEmulatorOrVpn ? "VPN/Emulator fingerprint" : "unrecognized device";
            hits.Add(new RiskRuleHit
            {
                Code = RuleCode.NewDeviceHighValue,
                Title = "Unverified Device High-Value",
                Points = config.NewDeviceHighValuePoints,
                Evidence = $"${candidate.Amount:N2} checkout from {reason} ({device.Id})."
            });
        }

        var score = Math.Min(100, hits.Sum(h => h.Points));
        var level = score >= config.CriticalThreshold
            ? RiskLevel.Critical
            : score >= config.ElevatedThreshold
                ? RiskLevel.Elevated
                : RiskLevel.Low;

        return (score, level, hits);
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180.0);
}
