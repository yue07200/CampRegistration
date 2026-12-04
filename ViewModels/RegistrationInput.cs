using System.ComponentModel.DataAnnotations;

namespace CampRegistration.ViewModels;

public class RegistrationInput
{
    public int SessionId { get; set; }
    public string CampName { get; set; } = "";
    public string CampLocation { get; set; } = "";
    public DateTime ActivityDate { get; set; }

    [Required(ErrorMessage = "請填寫聯絡人姓名。"), StringLength(50, ErrorMessage = "姓名不可超過 50 個字元。"), Display(Name = "聯絡人姓名")]
    public string ContactName { get; set; } = "";

    [Required(ErrorMessage = "請填寫聯絡電話。"), StringLength(20, ErrorMessage = "聯絡電話不可超過 20 個字元。"), Display(Name = "聯絡電話")]
    public string ContactPhone { get; set; } = "";

    [Required(ErrorMessage = "請填寫聯絡電子郵件。"), EmailAddress(ErrorMessage = "請填寫有效的電子郵件。"), StringLength(100, ErrorMessage = "電子郵件不可超過 100 個字元。"), Display(Name = "聯絡電子郵件")]
    public string ContactEmail { get; set; } = "";
}