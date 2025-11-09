namespace VacationApi.Models;

// Entidades de dominio para PostgreSQL
public class VacationSlot
{
    public long Id { get; set; }
    public string PeriodId { get; set; } = string.Empty;
    public string DepartmentId { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty; // YYYY-MM-DD format
    public int SlotNo { get; set; } = 1;  // Para ordering como Node.js
    public string Status { get; set; } = "AVAILABLE"; // AVAILABLE, HELD, ALLOCATED
    public string? EmployeeId { get; set; }  // Solo cuando está ALLOCATED
    public DateTime? HeldUntil { get; set; }  // Para slots temporalmente retenidos
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class VacationAssignment
{
    public long Id { get; set; }
    public long SlotId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public string? IdempotencyKey { get; set; }
}

public class IdempotencyRecord
{
    public long Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
