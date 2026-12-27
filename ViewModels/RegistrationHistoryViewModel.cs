using CampRegistration.Models;

namespace CampRegistration.ViewModels;

public class RegistrationHistoryViewModel
{
    public Registration SelectedRegistration { get; set; } = null!;
    public IReadOnlyList<Registration> Applications { get; set; } = Array.Empty<Registration>();
    public IReadOnlyList<RegistrationEvent> Events { get; set; } = Array.Empty<RegistrationEvent>();

    public static string CurrentStatusText(string status, CampSession session, DateTime now)
    {
        if (session.IsCancelled && status != "SessionCancelled")
            return $"{StatusText(status)}（場次已取消）";

        if (status == "Pending" && session.ActivityDate <= now)
            return "未及審核（活動已開始）";

        return StatusText(status);
    }

    public static string StatusText(string? status) => status switch
    {
        "Pending" => "審核中",
        "Approved" => "已錄取",
        "Rejected" => "未錄取",
        "Cancelled" => "會員已取消",
        "SessionCancelled" => "場次已取消",
        null => "—",
        _ => status
    };
}
