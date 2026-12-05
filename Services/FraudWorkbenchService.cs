using Sentinel.Models;

namespace Sentinel.Services;

public sealed record WorkbenchKpis(
    int TotalTransactions,
    int FlaggedCount,
    int CriticalCount,
    decimal FlaggedVolumeUsd,
    int OpenCases,
    int FrozenAccounts);

public sealed class FraudWorkbenchService
{
    private readonly object _gate = new();
    private readonly RiskScoringEngine _engine;

    private readonly Dictionary<string, Account> _accounts = new();
    private readonly Dictionary<string, Device> _devices = new();
    private readonly Dictionary<string, Merchant> _merchants = new();
    private readonly List<Transaction> _transactions = [];
    private readonly List<FraudCase> _cases = [];
    private readonly List<AuditEntry> _auditLog = [];

    private int _caseCounter = 400;
    private int _txCounter = 9100;
    private int _auditCounter = 100;

    public RiskRuleConfig RuleConfig { get; } = new();

    public event Action? OnChange;

    public FraudWorkbenchService(RiskScoringEngine engine)
    {
        _engine = engine;
        Seed();
    }

    private void Seed()
    {
        var (accounts, devices, merchants, transactions) = SeedDataFactory.CreateInitialDataset();

        foreach (var a in accounts) _accounts[a.Id] = a;
        foreach (var d in devices) _devices[d.Id] = d;
        foreach (var m in merchants) _merchants[m.Id] = m;

        foreach (var tx in transactions.OrderBy(t => t.TimestampUtc))
        {
            IngestInternal(tx, notify: false);
        }

        AppendAuditInternal("SYSTEM", "WorkbenchInitialized", "ENGINE-V1",
            $"Seeded {_accounts.Count} accounts, {_transactions.Count} transactions, and {_cases.Count} flagged cases.");
    }

    public Transaction IngestTransaction(Transaction tx)
    {
        lock (_gate)
        {
            IngestInternal(tx, notify: true);
            return tx;
        }
    }

    private void IngestInternal(Transaction tx, bool notify)
    {
        var account = _accounts[tx.AccountId];
        var device = _devices[tx.DeviceId];
        var merchant = _merchants[tx.MerchantId];

        var (score, level, hits) = _engine.Evaluate(tx, account, device, merchant, _transactions, RuleConfig);
        tx.RiskScore = score;
        tx.RiskLevel = level;
        tx.RuleHits = hits;

        if (level is RiskLevel.Elevated or RiskLevel.Critical)
        {
            var existingOpenCase = _cases.FirstOrDefault(c => c.AccountId == tx.AccountId && c.Status != CaseStatus.Resolved);
            if (existingOpenCase is not null)
            {
                tx.CaseId = existingOpenCase.Id;
                if (score > existingOpenCase.PeakRiskScore)
                {
                    existingOpenCase.PeakRiskScore = score;
                    existingOpenCase.RiskLevel = level;
                }
            }
            else
            {
                var caseId = $"CASE-{++_caseCounter}";
                tx.CaseId = caseId;
                _cases.Insert(0, new FraudCase
                {
                    Id = caseId,
                    PrimaryTransactionId = tx.Id,
                    AccountId = tx.AccountId,
                    CreatedAtUtc = tx.TimestampUtc,
                    PeakRiskScore = score,
                    RiskLevel = level,
                    Status = CaseStatus.Open,
                    Disposition = CaseDisposition.Pending
                });
            }
        }

        _transactions.Insert(0, tx);

        if (notify)
        {
            NotifyStateChanged();
        }
    }

    public string NextTransactionId()
    {
        lock (_gate)
        {
            return $"TX-{++_txCounter}";
        }
    }

    public IReadOnlyList<Transaction> GetTransactions()
    {
        lock (_gate) { return _transactions.ToList(); }
    }

    public IReadOnlyList<FraudCase> GetCases()
    {
        lock (_gate) { return _cases.ToList(); }
    }

    public FraudCase? GetCaseById(string? caseId)
    {
        if (string.IsNullOrWhiteSpace(caseId)) return null;
        lock (_gate) { return _cases.FirstOrDefault(c => c.Id == caseId); }
    }

    public void SaveCaseBrief(string? caseId, string brief)
    {
        if (string.IsNullOrWhiteSpace(caseId)) return;
        lock (_gate)
        {
            var c = _cases.FirstOrDefault(x => x.Id == caseId);
            if (c is not null)
            {
                c.AiBriefSummary = brief;
            }
        }
    }

    public void SaveCaseSar(string? caseId, string sar)
    {
        if (string.IsNullOrWhiteSpace(caseId)) return;
        lock (_gate)
        {
            var c = _cases.FirstOrDefault(x => x.Id == caseId);
            if (c is not null)
            {
                c.SarReportMarkdown = sar;
            }
        }
    }

    public void ApplyDisposition(string accountId, string? caseId, CaseDisposition disposition, string? analystNotes = null, string actor = "Senior Analyst")
    {
        lock (_gate)
        {
            if (!_accounts.TryGetValue(accountId, out var account)) return;

            account.Status = disposition switch
            {
                CaseDisposition.Frozen => AccountStatus.Frozen,
                CaseDisposition.Challenged => AccountStatus.Challenged,
                CaseDisposition.Approved => AccountStatus.Active,
                _ => account.Status
            };

            var targetCase = !string.IsNullOrWhiteSpace(caseId)
                ? _cases.FirstOrDefault(c => c.Id == caseId)
                : _cases.FirstOrDefault(c => c.AccountId == accountId && c.Status != CaseStatus.Resolved);

            if (targetCase is not null)
            {
                targetCase.Disposition = disposition;
                targetCase.Status = CaseStatus.Resolved;
                targetCase.AnalystNotes = string.IsNullOrWhiteSpace(analystNotes) ? targetCase.AnalystNotes : analystNotes.Trim();
                targetCase.ResolvedAtUtc = DateTime.UtcNow;
            }

            var noteSuffix = string.IsNullOrWhiteSpace(analystNotes) ? "" : $" | Note: {analystNotes.Trim()}";
            AppendAuditInternal(
                actor,
                $"Disposition:{disposition}",
                targetCase?.Id ?? accountId,
                $"Account {accountId} ({account.HolderName}) set to {account.Status}.{noteSuffix}");
        }

        NotifyStateChanged();
    }

    public int FreezeAccountsRing(IEnumerable<string> accountIds, string reason, string actor = "Senior Analyst")
    {
        var frozen = new List<string>();
        lock (_gate)
        {
            foreach (var id in accountIds.Distinct())
            {
                if (!_accounts.TryGetValue(id, out var account)) continue;
                account.Status = AccountStatus.Frozen;
                frozen.Add(id);

                foreach (var c in _cases.Where(x => x.AccountId == id && x.Status != CaseStatus.Resolved))
                {
                    c.Disposition = CaseDisposition.Frozen;
                    c.Status = CaseStatus.Resolved;
                    c.AnalystNotes = reason;
                    c.ResolvedAtUtc = DateTime.UtcNow;
                }
            }

            if (frozen.Count > 0)
            {
                AppendAuditInternal(
                    actor,
                    "RingFreeze",
                    string.Join(", ", frozen),
                    $"Bulk-froze {frozen.Count} linked ring account(s). Reason: {reason}");
            }
        }

        if (frozen.Count > 0) NotifyStateChanged();
        return frozen.Count;
    }

    public void ApplyRuleConfigAndRescore(RiskRuleConfig updated, string actor = "Risk Ops")
    {
        lock (_gate)
        {
            RuleConfig.VelocityWindowMinutes = updated.VelocityWindowMinutes;
            RuleConfig.VelocityMaxTransactions = updated.VelocityMaxTransactions;
            RuleConfig.VelocityPoints = updated.VelocityPoints;
            RuleConfig.ImpossibleTravelMaxSpeedKmh = updated.ImpossibleTravelMaxSpeedKmh;
            RuleConfig.ImpossibleTravelPoints = updated.ImpossibleTravelPoints;
            RuleConfig.HighAmountMultiplier = updated.HighAmountMultiplier;
            RuleConfig.HighAmountAbsoluteFloor = updated.HighAmountAbsoluteFloor;
            RuleConfig.HighAmountPoints = updated.HighAmountPoints;
            RuleConfig.SharedDeviceMinAccounts = updated.SharedDeviceMinAccounts;
            RuleConfig.SharedDevicePoints = updated.SharedDevicePoints;
            RuleConfig.SharedIpMinAccounts = updated.SharedIpMinAccounts;
            RuleConfig.SharedIpPoints = updated.SharedIpPoints;
            RuleConfig.HighRiskMerchantPoints = updated.HighRiskMerchantPoints;
            RuleConfig.NewDeviceHighValuePoints = updated.NewDeviceHighValuePoints;
            RuleConfig.ElevatedThreshold = updated.ElevatedThreshold;
            RuleConfig.CriticalThreshold = updated.CriticalThreshold;

            var chronological = _transactions.OrderBy(t => t.TimestampUtc).ToList();
            var replayed = new List<Transaction>(chronological.Count);

            foreach (var tx in chronological)
            {
                var (score, level, hits) = _engine.Evaluate(
                    tx,
                    _accounts[tx.AccountId],
                    _devices[tx.DeviceId],
                    _merchants[tx.MerchantId],
                    replayed,
                    RuleConfig);

                tx.RiskScore = score;
                tx.RiskLevel = level;
                tx.RuleHits = hits;
                replayed.Add(tx);
            }

            AppendAuditInternal(
                actor,
                "RulesConfigUpdated",
                "RISK-ENGINE",
                $"Re-scored {_transactions.Count} transactions (Elevated>={RuleConfig.ElevatedThreshold}, Critical>={RuleConfig.CriticalThreshold}, HighAmtFloor=${RuleConfig.HighAmountAbsoluteFloor:N0}, VelocityMax={RuleConfig.VelocityMaxTransactions}/{RuleConfig.VelocityWindowMinutes}m).");
        }

        NotifyStateChanged();
    }

    public IReadOnlyList<Account> GetAccounts()
    {
        lock (_gate) { return _accounts.Values.OrderBy(a => a.Id).ToList(); }
    }

    public IReadOnlyList<Device> GetDevices()
    {
        lock (_gate) { return _devices.Values.OrderBy(d => d.Id).ToList(); }
    }

    public IReadOnlyList<Merchant> GetMerchants()
    {
        lock (_gate) { return _merchants.Values.OrderBy(m => m.Id).ToList(); }
    }

    public IReadOnlyList<AuditEntry> GetAuditLog()
    {
        lock (_gate) { return _auditLog.ToList(); }
    }

    public Account GetAccount(string id)
    {
        lock (_gate) { return _accounts[id]; }
    }

    public Device GetDevice(string id)
    {
        lock (_gate) { return _devices[id]; }
    }

    public Merchant GetMerchant(string id)
    {
        lock (_gate) { return _merchants[id]; }
    }

    public WorkbenchKpis GetKpis()
    {
        lock (_gate)
        {
            var flagged = _transactions.Where(t => t.RiskLevel != RiskLevel.Low).ToList();
            return new WorkbenchKpis(
                TotalTransactions: _transactions.Count,
                FlaggedCount: flagged.Count,
                CriticalCount: flagged.Count(t => t.RiskLevel == RiskLevel.Critical),
                FlaggedVolumeUsd: flagged.Sum(t => t.Amount),
                OpenCases: _cases.Count(c => c.Status != CaseStatus.Resolved),
                FrozenAccounts: _accounts.Values.Count(a => a.Status == AccountStatus.Frozen)
            );
        }
    }

    private void AppendAuditInternal(string actor, string action, string targetId, string details)
    {
        _auditLog.Insert(0, new AuditEntry
        {
            Id = $"AUD-{++_auditCounter}",
            TimestampUtc = DateTime.UtcNow,
            Actor = actor,
            Action = action,
            TargetId = targetId,
            Details = details
        });
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
