using Sentinel.Models;

namespace Sentinel.Services;

public sealed class EntityGraphBuilder
{
    private readonly FraudWorkbenchService _workbench;

    public EntityGraphBuilder(FraudWorkbenchService workbench)
    {
        _workbench = workbench;
    }

    public EntityGraphSnapshot BuildForTransaction(Transaction focalTx)
    {
        var allTx = _workbench.GetTransactions();
        var focalAccount = _workbench.GetAccount(focalTx.AccountId);

        var focalAccountTxs = allTx.Where(t => t.AccountId == focalTx.AccountId).ToList();

        // Hop 1: Devices, IPs, and Merchants touched by the focal account
        var focalDeviceIds = focalAccountTxs.Select(t => t.DeviceId).Distinct().ToList();
        var focalIps = focalAccountTxs.Select(t => t.IpAddress).Distinct().ToList();
        var focalMerchantIds = focalAccountTxs.Select(t => t.MerchantId).Distinct().Take(4).ToList();

        // Hop 2: Other accounts sharing any device or IP with the focal account
        var sharedDeviceMap = new Dictionary<string, List<string>>();
        foreach (var devId in focalDeviceIds)
        {
            var others = allTx
                .Where(t => t.DeviceId == devId && t.AccountId != focalTx.AccountId)
                .Select(t => t.AccountId)
                .Distinct()
                .ToList();
            sharedDeviceMap[devId] = others;
        }

        var sharedIpMap = new Dictionary<string, List<string>>();
        foreach (var ip in focalIps)
        {
            var others = allTx
                .Where(t => t.IpAddress == ip && t.AccountId != focalTx.AccountId)
                .Select(t => t.AccountId)
                .Distinct()
                .ToList();
            sharedIpMap[ip] = others;
        }

        var linkedAccountIds = sharedDeviceMap.Values.SelectMany(v => v)
            .Concat(sharedIpMap.Values.SelectMany(v => v))
            .Distinct()
            .Take(6)
            .ToList();

        var nodes = new List<GraphNode>();
        var edges = new List<GraphEdge>();

        // Canvas coordinate space: 860 x 360
        // Column layout:
        // Left (x=120): Merchants
        // Center-Left (x=310): Focal Account
        // Center-Right (x=520): Devices & IPs (shared bridges)
        // Far-Right (x=735): Linked Ring Accounts

        // 1. Focal Account Node
        var focalNodeId = $"acc:{focalAccount.Id}";
        nodes.Add(new GraphNode
        {
            Id = focalNodeId,
            EntityId = focalAccount.Id,
            Label = focalAccount.HolderName,
            Subtitle = $"{focalAccount.Id} · *{focalAccount.CardLast4}",
            Kind = GraphNodeKind.FocalAccount,
            X = 310,
            Y = 180,
            IsSuspicious = focalTx.RiskLevel == RiskLevel.Critical || linkedAccountIds.Count > 0,
            ConnectedAccountCount = linkedAccountIds.Count + 1,
            Details = $"Home: {focalAccount.HomeCity}, {focalAccount.HomeCountry} | Status: {focalAccount.Status} | Avg TX: ${focalAccount.AverageTransactionAmount:N2}"
        });

        // 2. Merchant Nodes (Left column)
        PlaceColumn(focalMerchantIds, x: 115, minY: 60, maxY: 300, (merchantId, x, y) =>
        {
            var m = _workbench.GetMerchant(merchantId);
            var mNodeId = $"mrc:{m.Id}";
            var isSusp = m.RiskTier == MerchantRiskTier.High;
            nodes.Add(new GraphNode
            {
                Id = mNodeId,
                EntityId = m.Id,
                Label = Truncate(m.Name, 18),
                Subtitle = $"{m.Category} · {m.Country}",
                Kind = GraphNodeKind.Merchant,
                X = x,
                Y = y,
                IsSuspicious = isSusp,
                Details = $"{m.Name} ({m.Category}, {m.Country}) | Risk Tier: {m.RiskTier}"
            });

            var txCount = focalAccountTxs.Count(t => t.MerchantId == m.Id);
            edges.Add(new GraphEdge
            {
                SourceId = focalNodeId,
                TargetId = mNodeId,
                Label = txCount > 1 ? $"{txCount} tx" : "tx",
                IsSuspicious = isSusp
            });
        });

        // 3. Bridge Nodes: Devices + IPs (Center-Right column)
        var bridgeItems = new List<(string Key, bool IsDevice)>();
        foreach (var d in focalDeviceIds.Take(3)) bridgeItems.Add((d, true));
        foreach (var ip in focalIps.Take(3)) bridgeItems.Add((ip, false));

        PlaceColumn(bridgeItems, x: 525, minY: 55, maxY: 305, (item, x, y) =>
        {
            if (item.IsDevice)
            {
                var dev = _workbench.GetDevice(item.Key);
                var linked = sharedDeviceMap[item.Key];
                var dNodeId = $"dev:{dev.Id}";
                var isShared = linked.Count > 0;
                var isSusp = isShared || dev.IsEmulatorOrVpn;

                nodes.Add(new GraphNode
                {
                    Id = dNodeId,
                    EntityId = dev.Id,
                    Label = dev.Id,
                    Subtitle = dev.IsEmulatorOrVpn ? "Emulator / VPN" : dev.OsName,
                    Kind = GraphNodeKind.Device,
                    X = x,
                    Y = y,
                    IsSuspicious = isSusp,
                    ConnectedAccountCount = linked.Count + 1,
                    Details = $"Fingerprint: {dev.Fingerprint} | {dev.OsName} / {dev.Browser} | Shared by {linked.Count + 1} account(s)"
                });

                edges.Add(new GraphEdge
                {
                    SourceId = focalNodeId,
                    TargetId = dNodeId,
                    Label = isShared ? "SHARED DEV" : "device",
                    IsSuspicious = isSusp
                });
            }
            else
            {
                var ip = item.Key;
                var linked = sharedIpMap[ip];
                var ipNodeId = $"ip:{ip}";
                var isShared = linked.Count > 0;

                nodes.Add(new GraphNode
                {
                    Id = ipNodeId,
                    EntityId = ip,
                    Label = ip,
                    Subtitle = isShared ? $"Shared ({linked.Count + 1} accts)" : "Checkout IP",
                    Kind = GraphNodeKind.IpAddress,
                    X = x,
                    Y = y,
                    IsSuspicious = isShared,
                    ConnectedAccountCount = linked.Count + 1,
                    Details = $"IP {ip} observed across {linked.Count + 1} distinct account(s)"
                });

                edges.Add(new GraphEdge
                {
                    SourceId = focalNodeId,
                    TargetId = ipNodeId,
                    Label = isShared ? "SHARED IP" : "ip",
                    IsSuspicious = isShared
                });
            }
        });

        // 4. Linked Ring Accounts (Far-Right column)
        PlaceColumn(linkedAccountIds, x: 745, minY: 60, maxY: 300, (accId, x, y) =>
        {
            var acc = _workbench.GetAccount(accId);
            var accNodeId = $"acc:{acc.Id}";
            nodes.Add(new GraphNode
            {
                Id = accNodeId,
                EntityId = acc.Id,
                Label = acc.HolderName,
                Subtitle = $"{acc.Id} · {acc.HomeCity}",
                Kind = GraphNodeKind.LinkedAccount,
                X = x,
                Y = y,
                IsSuspicious = true,
                Details = $"Linked ring account | {acc.Email} | Status: {acc.Status} | Click to jump to account transactions"
            });

            foreach (var (devId, linked) in sharedDeviceMap)
            {
                if (linked.Contains(accId) && nodes.Any(n => n.Id == $"dev:{devId}"))
                {
                    edges.Add(new GraphEdge
                    {
                        SourceId = $"dev:{devId}",
                        TargetId = accNodeId,
                        Label = "ring link",
                        IsSuspicious = true
                    });
                }
            }

            foreach (var (ip, linked) in sharedIpMap)
            {
                if (linked.Contains(accId) && nodes.Any(n => n.Id == $"ip:{ip}"))
                {
                    edges.Add(new GraphEdge
                    {
                        SourceId = $"ip:{ip}",
                        TargetId = accNodeId,
                        Label = "ring link",
                        IsSuspicious = true
                    });
                }
            }
        });

        var clusterAccountIds = linkedAccountIds.Append(focalTx.AccountId).ToHashSet();
        var clusterExposure = allTx
            .Where(t => clusterAccountIds.Contains(t.AccountId) && t.RiskLevel != RiskLevel.Low)
            .Sum(t => t.Amount);

        return new EntityGraphSnapshot
        {
            FocalAccountId = focalTx.AccountId,
            FocalTransactionId = focalTx.Id,
            Nodes = nodes,
            Edges = edges,
            LinkedAccountCount = linkedAccountIds.Count,
            SharedDeviceCount = sharedDeviceMap.Count(kv => kv.Value.Count > 0),
            SharedIpCount = sharedIpMap.Count(kv => kv.Value.Count > 0),
            TotalClusterExposureUsd = clusterExposure
        };
    }

    private static void PlaceColumn<T>(IReadOnlyList<T> items, double x, double minY, double maxY, Action<T, double, double> place)
    {
        if (items.Count == 0) return;
        if (items.Count == 1)
        {
            place(items[0], x, (minY + maxY) / 2.0);
            return;
        }

        var step = (maxY - minY) / (items.Count - 1);
        for (var i = 0; i < items.Count; i++)
        {
            place(items[i], x, minY + i * step);
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
}
