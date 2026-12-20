using CampRegistration.Models;

namespace CampRegistration.ViewModels;

public class RegistrationHistoryViewModel
{
    public Registration SelectedRegistration { get; set; } = null!;
    public bool IsAdmin { get; set; }
    public IReadOnlyList<Registration> Applications { get; set; } = Array.Empty<Registration>();
    public IReadOnlyList<RegistrationEvent> Events { get; set; } = Array.Empty<RegistrationEvent>();
}
