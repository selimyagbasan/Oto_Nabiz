namespace OtoNabiz.Core;

public enum OrderStatus { Open, Completed, Cancelled }

/// <summary>Servis kaydı: bir aracın servise kabulü, kalemleri ve ödeme durumu.</summary>
public class WorkOrder : Entity, ITutarHesaplanabilir
{
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public DateTime Date { get; set; } = DateTime.Today;
    public int Mileage { get; set; }
    public string Complaint { get; set; } = "";
    public string Findings { get; set; } = "";
    public OrderStatus Status { get; set; }
    public bool Paid { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public List<ServisKalemi> Lines { get; set; } = [];

    /// <summary>Çok biçimlilik: her kalem kendi tutarını kendi kuralıyla hesaplar.</summary>
    public decimal TutarHesapla() => Lines.Sum(x => x.TutarHesapla());
    public decimal Total => TutarHesapla();

    public void EnsureOpen()
    {
        if (Status != OrderStatus.Open)
            throw new BusinessException("Yalnızca açık servis kaydı düzenlenebilir.", 409);
    }

    public void Complete()
    {
        EnsureOpen();
        if (Lines.Count == 0) throw new BusinessException("En az bir servis kalemi gerekli.");
        Status = OrderStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        EnsureOpen();
        Status = OrderStatus.Cancelled;
    }

    public void SetPaid(bool paid)
    {
        if (Status != OrderStatus.Completed)
            throw new BusinessException("Yalnızca tamamlanan servise ödeme işlenir.");
        if (Paid == paid) return;
        Paid = paid;
        PaidAt = paid ? DateTimeOffset.UtcNow : null;
    }
}
