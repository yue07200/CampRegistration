using System.ComponentModel.DataAnnotations;
namespace CampRegistration.Models;
public class CampSession
{
    public int SessionId { get; set; }
    public int CampId { get; set; }
    public Camp Camp { get; set; } = null!;
    public DateTime ActivityDate { get; set; }
    public DateTime RegistrationStart { get; set; }
    public DateTime RegistrationEnd { get; set; }
    [Range(1, 10000)] public int Capacity { get; set; }
    public bool IsCancelled { get; set; }
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
