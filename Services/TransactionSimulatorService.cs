using Sentinel.Models;

namespace Sentinel.Services;

public sealed record CityLocation(string City, string Country, double Lat, double Lon, string SampleIpPrefix);

public sealed class TransactionSimulatorService : IDisposable
{
    private readonly FraudWorkbenchService _workbench;
    private readonly Random _rng = new();
    private readonly object _gate = new();

    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    public bool IsRunning { get; private set; }
    public string LastEventBanner { get; private set; } = "Simulator idle — start live feed or inject an attack scenario.";

    public event Action? OnSimulatorStateChanged;

    public static readonly IReadOnlyList<CityLocation> Cities =
    [
        new("Manila", "PH", 14.5995, 120.9842, "112.198.44"),
        new("Singapore", "SG", 1.3521, 103.8198, "118.200.14"),
        new("Tokyo", "JP", 35.6762, 139.6503, "126.15.90"),
        new("Seoul", "KR", 37.5665, 126.9780, "211.36.142"),
        new("London", "GB", 51.5072, -0.1276, "185.220.101"),
        new("Frankfurt", "DE", 50.1109, 8.6821, "45.133.172"),
        new("New York", "US", 40.7128, -74.0060, "64.233.160"),
        new("Lagos", "NG", 6.5244, 3.3792, "197.210.70"),
    ];

    public TransactionSimulatorService(FraudWorkbenchService workbench)
    {
        _workbench = workbench;
    }

    public void ToggleStream()
    {
        if (IsRunning) Stop();
        else Start();
    }

    public void Start()
    {
        lock (_gate)
        {
            if (IsRunning) return;
            IsRunning = true;
            LastEventBanner = "Live payment telemetry stream active (emitting every 2.2s).";
            _cts = new CancellationTokenSource();
            _loopTask = RunLoopAsync(_cts.Token);
        }
        OnSimulatorStateChanged?.Invoke();
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (!IsRunning) return;
            IsRunning = false;
            LastEventBanner = "Live payment telemetry paused.";
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
        OnSimulatorStateChanged?.Invoke();
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(2200));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                EmitOrganicTransaction();
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on Stop()
        }
    }

    private void EmitOrganicTransaction()
    {
        var accounts = _workbench.GetAccounts();
        var merchants = _workbench.GetMerchants();
        var devices = _workbench.GetDevices();

        var account = accounts[_rng.Next(accounts.Count)];
        var isAnomaly = _rng.NextDouble() < 0.22;

        if (!isAnomaly)
        {
            var lowMerchants = merchants.Where(m => m.RiskTier != MerchantRiskTier.High).ToList();
            var merchant = lowMerchants[_rng.Next(lowMerchants.Count)];
            var normalDevices = devices.Where(d => !d.IsEmulatorOrVpn).ToList();
            var device = normalDevices[_rng.Next(normalDevices.Count)];
            var amount = Math.Round(account.AverageTransactionAmount * (decimal)(0.4 + _rng.NextDouble() * 1.1), 2);

            _workbench.IngestTransaction(new Transaction
            {
                Id = _workbench.NextTransactionId(),
                AccountId = account.Id,
                DeviceId = device.Id,
                MerchantId = merchant.Id,
                IpAddress = $"103.42.{_rng.Next(10, 240)}.{_rng.Next(10, 240)}",
                City = account.HomeCity,
                Country = account.HomeCountry,
                Latitude = account.HomeLat,
                Longitude = account.HomeLon,
                Amount = amount,
                TimestampUtc = DateTime.UtcNow
            });
        }
        else
        {
            var highMerchants = merchants.Where(m => m.RiskTier == MerchantRiskTier.High).ToList();
            var merchant = highMerchants[_rng.Next(highMerchants.Count)];
            var city = Cities[_rng.Next(Cities.Count)];
            var amount = Math.Round(1200m + (decimal)(_rng.NextDouble() * 2800), 2);

            _workbench.IngestTransaction(new Transaction
            {
                Id = _workbench.NextTransactionId(),
                AccountId = account.Id,
                DeviceId = "DEV-RING",
                MerchantId = merchant.Id,
                IpAddress = $"{city.SampleIpPrefix}.{_rng.Next(10, 220)}",
                City = city.City,
                Country = city.Country,
                Latitude = city.Lat,
                Longitude = city.Lon,
                Amount = amount,
                TimestampUtc = DateTime.UtcNow
            });
        }
    }

    public async Task InjectFraudRingAttackAsync()
    {
        LastEventBanner = "ALERT: Coordinated 3-account shared-device crypto ring attack injected!";
        OnSimulatorStateChanged?.Invoke();

        var targets = new[] { ("ACC-1002", 2650m), ("ACC-1007", 3180m), ("ACC-1008", 4120m) };
        foreach (var (accountId, amount) in targets)
        {
            _workbench.IngestTransaction(new Transaction
            {
                Id = _workbench.NextTransactionId(),
                AccountId = accountId,
                DeviceId = "DEV-RING",
                MerchantId = "MRC-04",
                IpAddress = "45.133.172.90",
                City = "Frankfurt",
                Country = "DE",
                Latitude = 50.1109,
                Longitude = 8.6821,
                Amount = amount,
                TimestampUtc = DateTime.UtcNow
            });

            await Task.Delay(350);
        }
    }

    public async Task InjectImpossibleTravelAsync()
    {
        LastEventBanner = "ALERT: Impossible travel attack injected (Manila -> New York in seconds)!";
        OnSimulatorStateChanged?.Invoke();

        _workbench.IngestTransaction(new Transaction
        {
            Id = _workbench.NextTransactionId(),
            AccountId = "ACC-1007",
            DeviceId = "DEV-05",
            MerchantId = "MRC-01",
            IpAddress = "112.198.44.95",
            City = "Manila",
            Country = "PH",
            Latitude = 14.5995,
            Longitude = 120.9842,
            Amount = 12.75m,
            TimestampUtc = DateTime.UtcNow
        });

        await Task.Delay(450);

        _workbench.IngestTransaction(new Transaction
        {
            Id = _workbench.NextTransactionId(),
            AccountId = "ACC-1007",
            DeviceId = "DEV-04",
            MerchantId = "MRC-05",
            IpAddress = "64.233.160.88",
            City = "New York",
            Country = "US",
            Latitude = 40.7128,
            Longitude = -74.0060,
            Amount = 3450.00m,
            TimestampUtc = DateTime.UtcNow.AddSeconds(1)
        });
    }

    public Transaction SubmitCustomTransaction(
        string accountId,
        string deviceId,
        string merchantId,
        CityLocation location,
        string ipAddress,
        decimal amount)
    {
        var tx = _workbench.IngestTransaction(new Transaction
        {
            Id = _workbench.NextTransactionId(),
            AccountId = accountId,
            DeviceId = deviceId,
            MerchantId = merchantId,
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? $"{location.SampleIpPrefix}.42" : ipAddress.Trim(),
            City = location.City,
            Country = location.Country,
            Latitude = location.Lat,
            Longitude = location.Lon,
            Amount = amount,
            TimestampUtc = DateTime.UtcNow
        });

        LastEventBanner = $"Custom test TX {tx.Id} scored {tx.RiskScore}/100 ({tx.RiskLevel}).";
        OnSimulatorStateChanged?.Invoke();
        return tx;
    }

    public void Dispose() => Stop();
}
