using Sentinel.Models;

namespace Sentinel.Services;

public static class SeedDataFactory
{
    public static (List<Account> Accounts, List<Device> Devices, List<Merchant> Merchants, List<Transaction> Transactions) CreateInitialDataset()
    {
        var now = DateTime.UtcNow;

        var accounts = new List<Account>
        {
            new() { Id = "ACC-1001", HolderName = "Maya Santos", Email = "maya.santos@finmail.io", CardLast4 = "4821", HomeCity = "Manila", HomeCountry = "PH", HomeLat = 14.5995, HomeLon = 120.9842, AverageTransactionAmount = 85m, CreatedAtUtc = now.AddMonths(-18) },
            new() { Id = "ACC-1002", HolderName = "Liam Chen", Email = "liam.chen@cloudops.dev", CardLast4 = "9014", HomeCity = "Singapore", HomeCountry = "SG", HomeLat = 1.3521, HomeLon = 103.8198, AverageTransactionAmount = 210m, CreatedAtUtc = now.AddMonths(-24) },
            new() { Id = "ACC-1003", HolderName = "Sofia Reyes", Email = "sofia.reyes@studio.ph", CardLast4 = "3379", HomeCity = "Cebu", HomeCountry = "PH", HomeLat = 10.3157, HomeLon = 123.8854, AverageTransactionAmount = 120m, CreatedAtUtc = now.AddMonths(-11) },
            new() { Id = "ACC-1004", HolderName = "Daniel Park", Email = "dpark@ventures.kr", CardLast4 = "7742", HomeCity = "Seoul", HomeCountry = "KR", HomeLat = 37.5665, HomeLon = 126.9780, AverageTransactionAmount = 340m, CreatedAtUtc = now.AddMonths(-30) },
            new() { Id = "ACC-1005", HolderName = "Elena Novak", Email = "elena.novak@euromail.eu", CardLast4 = "6150", HomeCity = "London", HomeCountry = "GB", HomeLat = 51.5072, HomeLon = -0.1276, AverageTransactionAmount = 160m, CreatedAtUtc = now.AddMonths(-9) },
            new() { Id = "ACC-1006", HolderName = "Marcus Vance", Email = "mvance99@proton.me", CardLast4 = "2208", HomeCity = "New York", HomeCountry = "US", HomeLat = 40.7128, HomeLon = -74.0060, AverageTransactionAmount = 140m, CreatedAtUtc = now.AddMonths(-4) },
            new() { Id = "ACC-1007", HolderName = "Chloe Bautista", Email = "chloe.b@designco.ph", CardLast4 = "5519", HomeCity = "Manila", HomeCountry = "PH", HomeLat = 14.5995, HomeLon = 120.9842, AverageTransactionAmount = 95m, CreatedAtUtc = now.AddMonths(-14) },
            new() { Id = "ACC-1008", HolderName = "Kenji Sato", Email = "k.sato@tokyo-tech.jp", CardLast4 = "8840", HomeCity = "Tokyo", HomeCountry = "JP", HomeLat = 35.6762, HomeLon = 139.6503, AverageTransactionAmount = 260m, CreatedAtUtc = now.AddMonths(-20) },
        };

        var devices = new List<Device>
        {
            new() { Id = "DEV-01", Fingerprint = "fp_a91f0c2e", OsName = "iOS 19.1", Browser = "Safari Mobile", IsEmulatorOrVpn = false },
            new() { Id = "DEV-02", Fingerprint = "fp_b44d91a0", OsName = "macOS 16", Browser = "Chrome 134", IsEmulatorOrVpn = false },
            new() { Id = "DEV-03", Fingerprint = "fp_c73e12b8", OsName = "Android 16", Browser = "Chrome Mobile", IsEmulatorOrVpn = false },
            new() { Id = "DEV-04", Fingerprint = "fp_d09a44f1", OsName = "Windows 11", Browser = "Edge 134", IsEmulatorOrVpn = false },
            new() { Id = "DEV-05", Fingerprint = "fp_e88c31d4", OsName = "iOS 19.0", Browser = "Safari Mobile", IsEmulatorOrVpn = false },
            new() { Id = "DEV-RING", Fingerprint = "fp_99ff_emu_x", OsName = "Android Emulator", Browser = "Headless Chrome (VPN)", IsEmulatorOrVpn = true },
            new() { Id = "DEV-07", Fingerprint = "fp_f12b77c9", OsName = "macOS 16", Browser = "Arc 1.9", IsEmulatorOrVpn = false },
        };

        var merchants = new List<Merchant>
        {
            new() { Id = "MRC-01", Name = "Blue Bottle Coffee", Category = "Food & Beverage", Country = "PH", RiskTier = MerchantRiskTier.Low },
            new() { Id = "MRC-02", Name = "CloudScale Hosting", Category = "SaaS / Cloud", Country = "US", RiskTier = MerchantRiskTier.Low },
            new() { Id = "MRC-03", Name = "Apex Electronics Mall", Category = "Consumer Electronics", Country = "SG", RiskTier = MerchantRiskTier.Medium },
            new() { Id = "MRC-04", Name = "Vortex Crypto Exchange", Category = "Crypto / Digital Assets", Country = "KY", RiskTier = MerchantRiskTier.High },
            new() { Id = "MRC-05", Name = "LuxeWatch Vault", Category = "Luxury Goods", Country = "GB", RiskTier = MerchantRiskTier.High },
            new() { Id = "MRC-06", Name = "Metro Rail Transit", Category = "Transport", Country = "JP", RiskTier = MerchantRiskTier.Low },
            new() { Id = "MRC-07", Name = "QuickGift Digital Cards", Category = "Prepaid / Gift Cards", Country = "US", RiskTier = MerchantRiskTier.High },
            new() { Id = "MRC-08", Name = "FreshMart Groceries", Category = "Supermarket", Country = "PH", RiskTier = MerchantRiskTier.Low },
        };

        var transactions = new List<Transaction>
        {
            // Baseline normal traffic
            new() { Id = "TX-9001", AccountId = "ACC-1001", DeviceId = "DEV-01", MerchantId = "MRC-01", IpAddress = "112.198.44.12", City = "Manila", Country = "PH", Latitude = 14.5995, Longitude = 120.9842, Amount = 14.50m, TimestampUtc = now.AddMinutes(-52) },
            new() { Id = "TX-9002", AccountId = "ACC-1002", DeviceId = "DEV-02", MerchantId = "MRC-02", IpAddress = "118.200.14.88", City = "Singapore", Country = "SG", Latitude = 1.3521, Longitude = 103.8198, Amount = 189.00m, TimestampUtc = now.AddMinutes(-47) },
            new() { Id = "TX-9003", AccountId = "ACC-1008", DeviceId = "DEV-07", MerchantId = "MRC-06", IpAddress = "126.15.90.41", City = "Tokyo", Country = "JP", Latitude = 35.6762, Longitude = 139.6503, Amount = 22.00m, TimestampUtc = now.AddMinutes(-41) },
            new() { Id = "TX-9004", AccountId = "ACC-1007", DeviceId = "DEV-05", MerchantId = "MRC-08", IpAddress = "112.198.44.95", City = "Manila", Country = "PH", Latitude = 14.5995, Longitude = 120.9842, Amount = 64.20m, TimestampUtc = now.AddMinutes(-35) },

            // Scenario A: Impossible Travel on ACC-1001 (Manila -> London in 18 minutes + luxury watch)
            new() { Id = "TX-9005", AccountId = "ACC-1001", DeviceId = "DEV-04", MerchantId = "MRC-05", IpAddress = "185.220.101.45", City = "London", Country = "GB", Latitude = 51.5072, Longitude = -0.1276, Amount = 2850.00m, TimestampUtc = now.AddMinutes(-34) },

            // Scenario B: Velocity Burst on ACC-1004 (3 rapid gift card purchases in 4 minutes)
            new() { Id = "TX-9006", AccountId = "ACC-1004", DeviceId = "DEV-04", MerchantId = "MRC-07", IpAddress = "211.36.142.19", City = "Seoul", Country = "KR", Latitude = 37.5665, Longitude = 126.9780, Amount = 450.00m, TimestampUtc = now.AddMinutes(-24) },
            new() { Id = "TX-9007", AccountId = "ACC-1004", DeviceId = "DEV-04", MerchantId = "MRC-07", IpAddress = "211.36.142.19", City = "Seoul", Country = "KR", Latitude = 37.5665, Longitude = 126.9780, Amount = 490.00m, TimestampUtc = now.AddMinutes(-22) },
            new() { Id = "TX-9008", AccountId = "ACC-1004", DeviceId = "DEV-04", MerchantId = "MRC-07", IpAddress = "211.36.142.19", City = "Seoul", Country = "KR", Latitude = 37.5665, Longitude = 126.9780, Amount = 1650.00m, TimestampUtc = now.AddMinutes(-20) },

            // Scenario C: 3-Account Shared-Device & Shared-IP Fraud Ring hitting Vortex Crypto Exchange
            new() { Id = "TX-9009", AccountId = "ACC-1003", DeviceId = "DEV-RING", MerchantId = "MRC-04", IpAddress = "45.133.172.90", City = "Frankfurt", Country = "DE", Latitude = 50.1109, Longitude = 8.6821, Amount = 1950.00m, TimestampUtc = now.AddMinutes(-14) },
            new() { Id = "TX-9010", AccountId = "ACC-1005", DeviceId = "DEV-RING", MerchantId = "MRC-04", IpAddress = "45.133.172.90", City = "Frankfurt", Country = "DE", Latitude = 50.1109, Longitude = 8.6821, Amount = 2400.00m, TimestampUtc = now.AddMinutes(-11) },
            new() { Id = "TX-9011", AccountId = "ACC-1006", DeviceId = "DEV-RING", MerchantId = "MRC-04", IpAddress = "45.133.172.90", City = "Frankfurt", Country = "DE", Latitude = 50.1109, Longitude = 8.6821, Amount = 3120.00m, TimestampUtc = now.AddMinutes(-8) },

            // More normal traffic
            new() { Id = "TX-9012", AccountId = "ACC-1002", DeviceId = "DEV-02", MerchantId = "MRC-03", IpAddress = "118.200.14.88", City = "Singapore", Country = "SG", Latitude = 1.3521, Longitude = 103.8198, Amount = 310.00m, TimestampUtc = now.AddMinutes(-5) },
        };

        return (accounts, devices, merchants, transactions);
    }
}
