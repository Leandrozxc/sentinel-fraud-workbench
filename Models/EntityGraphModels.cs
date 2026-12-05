namespace Sentinel.Models;

public enum GraphNodeKind
{
    FocalAccount,
    LinkedAccount,
    Device,
    IpAddress,
    Merchant
}

public sealed class GraphNode
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string Subtitle { get; init; }
    public required GraphNodeKind Kind { get; init; }
    public required double X { get; set; }
    public required double Y { get; set; }
    public bool IsSuspicious { get; init; }
    public int ConnectedAccountCount { get; init; }
    public string? EntityId { get; init; }
    public string? Details { get; init; }
}

public sealed class GraphEdge
{
    public required string SourceId { get; init; }
    public required string TargetId { get; init; }
    public required string Label { get; init; }
    public bool IsSuspicious { get; init; }
}

public sealed class EntityGraphSnapshot
{
    public required string FocalAccountId { get; init; }
    public required string FocalTransactionId { get; init; }
    public required List<GraphNode> Nodes { get; init; }
    public required List<GraphEdge> Edges { get; init; }
    public required int LinkedAccountCount { get; init; }
    public required int SharedDeviceCount { get; init; }
    public required int SharedIpCount { get; init; }
    public required decimal TotalClusterExposureUsd { get; init; }
    public bool IsFraudRingDetected => LinkedAccountCount > 0 && (SharedDeviceCount > 0 || SharedIpCount > 0);
}
