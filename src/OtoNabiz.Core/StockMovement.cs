namespace OtoNabiz.Core;

/// <summary>
/// Değiştirilemeyen stok hareketi. <see cref="RequestId"/> aynı isteğin
/// iki kez işlenmesini engeller (tekrar gönderime karşı koruma).
/// </summary>
public class StockMovement : Entity
{
    public Guid RequestId { get; set; }
    public int PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int? WorkOrderId { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public decimal Quantity { get; set; }
    public string Note { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
