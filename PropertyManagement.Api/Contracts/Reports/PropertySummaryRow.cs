namespace PropertyManagement.Api.Contracts.Reports;

public sealed class PropertySummaryRow
{
    public int PropertyId { get; set; }

    public string PropertyName { get; set; } = string.Empty;

    public int OpenRequests { get; set; }

    public int ClosedRequests { get; set; }

    public decimal? AvgResolutionHours { get; set; }

    public decimal TotalVisitCost { get; set; }
}
