namespace F1Telemetry.Domain.Entities;

public class RaceControlEvent
{
    public Guid Id { get; set; } // PK
    public int SessionKey { get; set; } // FK para Session
    public DateTime Date { get; set; }
    public int? LapNumber { get; set; }
    public string Category { get; set; } = string.Empty; // Ex: "Flag", "SafetyCar", "Drs", "Other"
    public string? Flag { get; set; } // Ex: "GREEN", "YELLOW", "DOUBLE YELLOW", "RED", "CHEQUERED"
    public string? Scope { get; set; } // Ex: "Track", "Sector", "Driver"
    public int? DriverNumber { get; set; }
    public string Message { get; set; } = string.Empty;

    // Propriedade de Navegação
    public Session Session { get; set; } = null!;
}
