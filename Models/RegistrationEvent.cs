using System.ComponentModel.DataAnnotations;

namespace CampRegistration.Models;

public class RegistrationEvent
{
    public long EventId { get; set; }
    public int RegistrationId { get; set; }
    public Registration Registration { get; set; } = null!;
    public int? ActorUserId { get; set; }
    public AppUser? ActorUser { get; set; }
    [Required, StringLength(50)] public string ActorName { get; set; } = "";
    [Required, StringLength(20)] public string ActorRole { get; set; } = "";
    [Required, StringLength(30)] public string EventType { get; set; } = "";
    public DateTimeOffset OccurredAtUtc { get; set; }
    [StringLength(20)] public string? PreviousStatus { get; set; }
    [Required, StringLength(20)] public string NewStatus { get; set; } = "";
    [StringLength(50)] public string? BeforeContactName { get; set; }
    [StringLength(20)] public string? BeforeContactPhone { get; set; }
    [StringLength(100)] public string? BeforeContactEmail { get; set; }
    [Required, StringLength(50)] public string ContactName { get; set; } = "";
    [Required, StringLength(20)] public string ContactPhone { get; set; } = "";
    [Required, StringLength(100)] public string ContactEmail { get; set; } = "";
    [Required, StringLength(100)] public string CampName { get; set; } = "";
    [Required, StringLength(100)] public string CampLocation { get; set; } = "";
    public DateTime ActivityDate { get; set; }
    [StringLength(500)] public string? Note { get; set; }
}
