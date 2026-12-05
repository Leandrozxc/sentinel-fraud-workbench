namespace Sentinel.Models;

public sealed class RiskRuleConfig
{
    public int VelocityWindowMinutes { get; set; } = 10;
    public int VelocityMaxTransactions { get; set; } = 3;
    public int VelocityPoints { get; set; } = 28;

    public double ImpossibleTravelMaxSpeedKmh { get; set; } = 900.0;
    public int ImpossibleTravelPoints { get; set; } = 42;

    public decimal HighAmountMultiplier { get; set; } = 4.0m;
    public decimal HighAmountAbsoluteFloor { get; set; } = 1500m;
    public int HighAmountPoints { get; set; } = 24;

    public int SharedDeviceMinAccounts { get; set; } = 2;
    public int SharedDevicePoints { get; set; } = 36;

    public int SharedIpMinAccounts { get; set; } = 2;
    public int SharedIpPoints { get; set; } = 25;

    public int HighRiskMerchantPoints { get; set; } = 18;
    public int NewDeviceHighValuePoints { get; set; } = 20;

    public int ElevatedThreshold { get; set; } = 35;
    public int CriticalThreshold { get; set; } = 70;
}
