namespace Sentinel.Models;

public enum RiskLevel
{
    Low,
    Elevated,
    Critical
}

public enum AccountStatus
{
    Active,
    Challenged,
    Frozen
}

public enum CaseStatus
{
    Open,
    Investigating,
    Resolved
}

public enum CaseDisposition
{
    Pending,
    Approved,
    Challenged,
    Frozen
}

public enum MerchantRiskTier
{
    Low,
    Medium,
    High
}

public enum RuleCode
{
    VelocityBurst,
    ImpossibleTravel,
    HighAmountDeviation,
    SharedDeviceRing,
    SharedIpRing,
    HighRiskMerchant,
    NewDeviceHighValue
}
