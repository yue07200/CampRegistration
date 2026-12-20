using System.ComponentModel.DataAnnotations;
namespace CampRegistration.Models;
public class Registration
{
    public int RegistrationId { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int SessionId { get; set; }
    public CampSession Session { get; set; } = null!;
    [Required, StringLength(50)] public string ContactName { get; set; } = "";
    [Required, StringLength(20)] public string ContactPhone { get; set; } = "";
    [Required, StringLength(100)] public string ContactEmail { get; set; } = "";
    public DateTime RegisteredAt { get; set; }
    [Required, StringLength(20)] public string Status { get; set; } = "Pending";
    public ICollection<RegistrationEvent> Events { get; set; } = new List<RegistrationEvent>();
}
