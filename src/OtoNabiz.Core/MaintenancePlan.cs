namespace OtoNabiz.Core;

/// <summary>Tarih ve/veya kilometre eşiğine bağlı bakım planı.</summary>
public class MaintenancePlan : Entity
{
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public string Title { get; set; } = "";
    public DateTime? DueDate { get; set; }
    public int? DueMileage { get; set; }
    public bool Done { get; set; }

    public bool IsDue(DateTime today) =>
        !Done && (DueDate?.Date <= today.Date || DueMileage <= Vehicle.Mileage);
}
