using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Sentinel.Models;

namespace Sentinel.Services;

public sealed record CopilotStreamChunk(string Text, bool IsFallback, string ModelLabel);

public sealed class GeminiCopilotService
{
    private readonly HttpClient _http;

    public GeminiCopilotService(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(45);
    }

    public string ConfiguredModel =>
        Environment.GetEnvironmentVariable("GEMINI_MODEL")?.Trim() is { Length: > 0 } m
            ? m
            : "gemini-3.1-flash-lite-preview";

    public bool HasApiKey => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY"));

    public IAsyncEnumerable<CopilotStreamChunk> StreamInvestigationBriefAsync(
        Transaction tx,
        Account account,
        Device device,
        Merchant merchant,
        EntityGraphSnapshot? graph,
        CancellationToken ct = default)
    {
        var prompt = BuildBriefPrompt(tx, account, device, merchant, graph);
        return StreamGeminiOrFallbackAsync(prompt, () => BuildFallbackBrief(tx, account, device, merchant, graph), ct);
    }

    public IAsyncEnumerable<CopilotStreamChunk> StreamSarReportAsync(
        Transaction tx,
        Account account,
        Device device,
        Merchant merchant,
        EntityGraphSnapshot? graph,
        CancellationToken ct = default)
    {
        var prompt = BuildSarPrompt(tx, account, device, merchant, graph);
        return StreamGeminiOrFallbackAsync(prompt, () => BuildFallbackSar(tx, account, device, merchant, graph), ct);
    }

    private async IAsyncEnumerable<CopilotStreamChunk> StreamGeminiOrFallbackAsync(
        string prompt,
        Func<string> fallbackFactory,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")?.Trim();
        var model = ConfiguredModel;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            await foreach (var chunk in StreamFallbackAsync(fallbackFactory(), "Deterministic Fallback (No API Key)", ct))
            {
                yield return chunk;
            }
            yield break;
        }

        HttpResponseMessage? response = null;
        string? streamError = null;

        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:streamGenerateContent?alt=sse&key={Uri.EscapeDataString(apiKey)}";
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = prompt } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.2,
                    maxOutputTokens = 900
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                streamError = $"Gemini HTTP {(int)response.StatusCode}";
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            streamError = ex.Message;
        }

        if (response is null || streamError is not null)
        {
            response?.Dispose();
            await foreach (var chunk in StreamFallbackAsync(fallbackFactory(), $"Fallback ({streamError ?? "Offline"})", ct))
            {
                yield return chunk;
            }
            yield break;
        }

        using (response)
        {
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);

            var emittedAny = false;
            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var json = line["data:".Length..].Trim();
                if (string.IsNullOrEmpty(json) || json == "[DONE]")
                {
                    continue;
                }

                var text = ExtractCandidateText(json);
                if (!string.IsNullOrEmpty(text))
                {
                    emittedAny = true;
                    yield return new CopilotStreamChunk(text, IsFallback: false, ModelLabel: $"{model} · Live");
                }
            }

            if (!emittedAny && !ct.IsCancellationRequested)
            {
                await foreach (var chunk in StreamFallbackAsync(fallbackFactory(), "Fallback (Empty Stream)", ct))
                {
                    yield return chunk;
                }
            }
        }
    }

    private static string? ExtractCandidateText(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var first = candidates[0];
            if (!first.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.GetArrayLength() == 0)
            {
                return null;
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var t))
                {
                    sb.Append(t.GetString());
                }
            }
            return sb.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static async IAsyncEnumerable<CopilotStreamChunk> StreamFallbackAsync(
        string fullText,
        string label,
        [EnumeratorCancellation] CancellationToken ct)
    {
        const int chunkSize = 24;
        for (var i = 0; i < fullText.Length; i += chunkSize)
        {
            ct.ThrowIfCancellationRequested();
            var slice = fullText.Substring(i, Math.Min(chunkSize, fullText.Length - i));
            yield return new CopilotStreamChunk(slice, IsFallback: true, ModelLabel: label);
            await Task.Delay(14, ct);
        }
    }

    private static string BuildContextBlock(Transaction tx, Account account, Device device, Merchant merchant, EntityGraphSnapshot? graph)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Transaction ID: {tx.Id} | Case ID: {tx.CaseId ?? "None"} | Timestamp: {tx.TimestampUtc:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Amount: ${tx.Amount:N2} {tx.Currency} | Account Avg: ${account.AverageTransactionAmount:N2}");
        sb.AppendLine($"Account: {account.Id} ({account.HolderName}, {account.Email}, Card *{account.CardLast4}, Home: {account.HomeCity}, {account.HomeCountry}, Status: {account.Status})");
        sb.AppendLine($"Checkout Location: {tx.City}, {tx.Country} | IP: {tx.IpAddress}");
        sb.AppendLine($"Device: {device.Id} ({device.Fingerprint}, {device.OsName}, {device.Browser}, Emulator/VPN: {device.IsEmulatorOrVpn})");
        sb.AppendLine($"Merchant: {merchant.Id} ({merchant.Name}, {merchant.Category}, {merchant.Country}, RiskTier: {merchant.RiskTier})");
        sb.AppendLine($"Composite Risk Score: {tx.RiskScore}/100 ({tx.RiskLevel})");
        sb.AppendLine("Triggered Rules:");
        if (tx.RuleHits.Count == 0)
        {
            sb.AppendLine("- None");
        }
        else
        {
            foreach (var hit in tx.RuleHits)
            {
                sb.AppendLine($"- {hit.Title} (+{hit.Points} pts): {hit.Evidence}");
            }
        }

        if (graph is not null)
        {
            var linked = graph.Nodes
                .Where(n => n.Kind == GraphNodeKind.LinkedAccount)
                .Select(n => $"{n.EntityId} ({n.Label})")
                .ToList();
            sb.AppendLine($"Entity-Link Graph: FraudRingDetected={graph.IsFraudRingDetected}, LinkedAccounts={graph.LinkedAccountCount}, SharedDevices={graph.SharedDeviceCount}, SharedIPs={graph.SharedIpCount}, ClusterExposure=${graph.TotalClusterExposureUsd:N2}");
            if (linked.Count > 0)
            {
                sb.AppendLine($"Linked Ring Accounts: {string.Join(", ", linked)}");
            }
        }

        return sb.ToString();
    }

    private static string BuildBriefPrompt(Transaction tx, Account account, Device device, Merchant merchant, EntityGraphSnapshot? graph) =>
        $"""
        You are Sentinel AI, a senior FinTech fraud investigator copilot.
        Analyze ONLY the verified telemetry below. Never invent transaction IDs, devices, or facts not present in the data.

        {BuildContextBlock(tx, account, device, merchant, graph)}

        Write a crisp, high-signal Case Investigation Brief using plain text headings (no markdown code fences):
        RECOMMENDED DISPOSITION: [APPROVE | CHALLENGE (2FA) | FREEZE ACCOUNT] — one-line justification
        SUMMARY: 2 concise sentences synthesizing the risk signals and entity graph.
        KEY EVIDENCE:
        - 3 to 4 bullet points citing exact IDs (TX, Account, Device, IP, Merchant) and amounts.
        NEXT STEPS:
        - 2 concrete analyst actions.
        """;

    private static string BuildSarPrompt(Transaction tx, Account account, Device device, Merchant merchant, EntityGraphSnapshot? graph) =>
        $"""
        You are a FinTech AML/Fraud Compliance Officer drafting a Suspicious Activity Report (SAR) based ONLY on the verified telemetry below.

        {BuildContextBlock(tx, account, device, merchant, graph)}

        Produce a formal, concise SAR document with these exact sections:
        1. FILING HEADER (Case ID, Date UTC, Priority)
        2. SUBJECT & INSTRUMENT PROFILE
        3. SUSPICIOUS ACTIVITY NARRATIVE (objective, chronological, citing exact rule hits and amounts)
        4. LINKED ENTITY & NETWORK EXPOSURE (reference shared devices/IPs and linked accounts if any)
        5. RECOMMENDED COMPLIANCE ACTION
        """;

    private static string BuildFallbackBrief(Transaction tx, Account account, Device device, Merchant merchant, EntityGraphSnapshot? graph)
    {
        var disposition = tx.RiskLevel switch
        {
            RiskLevel.Critical => "FREEZE ACCOUNT — Multiple high-severity fraud indicators exceed critical threshold.",
            RiskLevel.Elevated => "CHALLENGE (2FA) — Behavioral anomaly warrants step-up identity verification.",
            _ => "APPROVE — Transaction aligns with account baseline and shows no ring linkage."
        };

        var sb = new StringBuilder();
        sb.AppendLine($"RECOMMENDED DISPOSITION: {disposition}");
        sb.AppendLine();
        sb.AppendLine($"SUMMARY: Transaction {tx.Id} for ${tx.Amount:N2} at {merchant.Name} scored {tx.RiskScore}/100 ({tx.RiskLevel}). " +
                      (graph?.IsFraudRingDetected == true
                          ? $"Entity-link analysis confirms a multi-account cluster ({graph.LinkedAccountCount + 1} accounts, ${graph.TotalClusterExposureUsd:N2} total exposure)."
                          : $"Account {account.Id} ({account.HolderName}) shows isolated activity with {tx.RuleHits.Count} triggered rule(s)."));
        sb.AppendLine();
        sb.AppendLine("KEY EVIDENCE:");
        foreach (var hit in tx.RuleHits)
        {
            sb.AppendLine($"- [{hit.Title} +{hit.Points}] {hit.Evidence}");
        }
        if (tx.RuleHits.Count == 0)
        {
            sb.AppendLine($"- Checkout in {tx.City}, {tx.Country} via {device.Id} matches historical baseline (${account.AverageTransactionAmount:N2} avg).");
        }
        sb.AppendLine();
        sb.AppendLine("NEXT STEPS:");
        sb.AppendLine(tx.RiskLevel == RiskLevel.Critical
            ? $"- Freeze {account.Id} and review linked accounts sharing {device.Id} / {tx.IpAddress}."
            : $"- Monitor {account.Id} for follow-up velocity spikes over the next 24 hours.");
        sb.AppendLine("- Log analyst disposition in the immutable audit trail.");
        return sb.ToString();
    }

    private static string BuildFallbackSar(Transaction tx, Account account, Device device, Merchant merchant, EntityGraphSnapshot? graph)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"1. FILING HEADER");
        sb.AppendLine($"   Case Reference: {tx.CaseId ?? "UNASSIGNED"} | Primary TX: {tx.Id} | Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC | Priority: {tx.RiskLevel}");
        sb.AppendLine();
        sb.AppendLine($"2. SUBJECT & INSTRUMENT PROFILE");
        sb.AppendLine($"   Account: {account.Id} — {account.HolderName} ({account.Email}), Card ending *{account.CardLast4}, Home: {account.HomeCity}, {account.HomeCountry}.");
        sb.AppendLine();
        sb.AppendLine($"3. SUSPICIOUS ACTIVITY NARRATIVE");
        sb.AppendLine($"   On {tx.TimestampUtc:yyyy-MM-dd HH:mm:ss} UTC, subject initiated a ${tx.Amount:N2} {tx.Currency} transaction at {merchant.Name} ({merchant.Category}, {merchant.Country}) from {tx.City}, {tx.Country} (IP {tx.IpAddress}, Device {device.Id}). Risk engine scored {tx.RiskScore}/100 across {tx.RuleHits.Count} rule hit(s).");
        sb.AppendLine();
        sb.AppendLine($"4. LINKED ENTITY & NETWORK EXPOSURE");
        sb.AppendLine(graph?.IsFraudRingDetected == true
            ? $"   2-hop entity traversal linked {graph.LinkedAccountCount} additional account(s) via {graph.SharedDeviceCount} shared device(s) and {graph.SharedIpCount} shared IP(s). Total cluster exposure: ${graph.TotalClusterExposureUsd:N2}."
            : $"   No cross-account device or IP ring detected at time of filing.");
        sb.AppendLine();
        sb.AppendLine($"5. RECOMMENDED COMPLIANCE ACTION");
        sb.AppendLine(tx.RiskLevel == RiskLevel.Critical
            ? "   Immediate account freeze, card revocation, and escalation to AML/Fraud Operations for FinCEN/FIU filing."
            : "   Place temporary step-up verification hold and retain evidence in case audit trail.");
        return sb.ToString();
    }
}
