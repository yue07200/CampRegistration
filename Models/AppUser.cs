using System.ComponentModel.DataAnnotations;
namespace CampRegistration.Models;
public class AppUser
{
    public int UserId { get; set; }
    [Required, StringLength(50)] public string Name { get; set; } = "";
    [Required, StringLength(100)] public string Email { get; set; } = "";
    [StringLength(20)] public string Phone { get; set; } = "";
    [Required, StringLength(20)] public string Role { get; set; } = "Member";
    [Required] public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
