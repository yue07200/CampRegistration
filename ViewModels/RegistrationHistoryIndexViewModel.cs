using CampRegistration.Models;

namespace CampRegistration.ViewModels;

public class RegistrationHistoryIndexViewModel
{
    public IReadOnlyList<RegistrationHistoryItemViewModel> Items { get; set; } = Array.Empty<RegistrationHistoryItemViewModel>();
}

public class RegistrationHistoryItemViewModel
{
    public Registration LatestRegistration { get; set; } = null!;
    public int ApplicationCount { get; set; }
}
