namespace Sentinel.Models;

public sealed class Account
{
    public required string Id { get; init; }
    public required string HolderName { get; init; }
    public required string Email { get; init; }
    public required string CardLast4 { get; init; }
    public required string HomeCity { get; init; }
    public required string HomeCountry { get; init; }
    public double HomeLat { get; init; }
    public double HomeLon { get; init; }
    public decimal AverageTransactionAmount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
}

public sealed class Device
{
    public required string Id { get; init; }
    public required string Fingerprint { get; init; }
    public required string OsName { get; init; }
    public required string Browser { get; init; }
    public bool IsEmulatorOrVpn { get; init; }
}

public sealed class Merchant
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Country { get; init; }
    public MerchantRiskTier RiskTier { get; init; }
}

public sealed class RiskRuleHit
{
    public required RuleCode Code { get; init; }
    public required string Title { get; init; }
    public required int Points { get; init; }
    public required string Evidence { get; init; }
}

public sealed class Transaction
{
    public required string Id { get; init; }
    public required string AccountId { get; init; }
    public required string DeviceId { get; init; }
    public required string MerchantId { get; init; }
    public required string IpAddress { get; init; }
    public required string City { get; init; }
    public required string Country { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public DateTime TimestampUtc { get; init; }

    public int RiskScore { get; set; }
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public List<RiskRuleHit> RuleHits { get; set; } = [];
    public string? CaseId { get; set; }
}

public sealed class FraudCase
{
    public required string Id { get; init; }
    public required string PrimaryTransactionId { get; init; }
    public required string AccountId { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public int PeakRiskScore { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public CaseStatus Status { get; set; } = CaseStatus.Open;
    public CaseDisposition Disposition { get; set; } = CaseDisposition.Pending;
    public string? AiBriefSummary { get; set; }
    public string? SarReportMarkdown { get; set; }
    public string? AnalystNotes { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
}

public sealed class AuditEntry
{
    public required string Id { get; init; }
    public required DateTime TimestampUtc { get; init; }
    public required string Actor { get; init; }
    public required string Action { get; init; }
    public required string TargetId { get; init; }
    public required string Details { get; init; }
}
