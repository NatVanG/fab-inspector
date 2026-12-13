namespace FabInspector.Fabric
{
    /// <summary>Fabric-specific services and identity for an inspection run.</summary>
    public sealed record FabricInspectionContext : InspectionContext
    {
        public required HttpClient HttpClient { get; init; }
        public required string FabricWorkspaceId { get; init; }
        public string? FabricItem { get; set; }
        public required ITokenProvider TokenProvider { get; init; }

        public static FabricInspectionContext Require(string operatorName)
        {
            return InspectionContextHolder.Require(operatorName) as FabricInspectionContext
                ?? throw new InvalidOperationException(
                    $"Operator '{operatorName}' requires a Fabric inspection context.");
        }
    }
}
