using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CampRegistration.ViewModels;

public class SessionInput
{
    public int CampId { get; set; }
    public string CampName { get; set; } = "";
    public string? EditVersion { get; set; }

    [BindRequired, Required(ErrorMessage = "請填寫活動日期。"), DataType(DataType.DateTime), Display(Name = "活動日期與時間")]
    public DateTime ActivityDate { get; set; } = DateTime.Today.AddDays(14).AddHours(9);

    [BindRequired, Required(ErrorMessage = "請填寫報名開始時間。"), DataType(DataType.DateTime), Display(Name = "報名開始時間")]
    public DateTime RegistrationStart { get; set; } = DateTime.Now;

    [BindRequired, Required(ErrorMessage = "請填寫報名截止時間。"), DataType(DataType.DateTime), Display(Name = "報名截止時間")]
    public DateTime RegistrationEnd { get; set; } = DateTime.Today.AddDays(10).AddHours(23).AddMinutes(59);

    [BindRequired, Required(ErrorMessage = "請填寫名額上限。"), Range(1, 10000, ErrorMessage = "名額上限必須介於 1 到 10000 之間。"), Display(Name = "名額上限")]
    public int Capacity { get; set; } = 30;
}