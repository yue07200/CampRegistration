using System.ComponentModel.DataAnnotations;

namespace CampRegistration.ViewModels;

public class ProfileInput
{
    [Display(Name = "電子郵件（帳號）")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "請填寫姓名。"), StringLength(50, ErrorMessage = "姓名不可超過 50 個字元。"), Display(Name = "姓名")]
    public string Name { get; set; } = "";

    [StringLength(20, ErrorMessage = "聯絡電話不可超過 20 個字元。"), Display(Name = "聯絡電話")]
    public string? Phone { get; set; }

    [DataType(DataType.Password), MinLength(6, ErrorMessage = "新密碼至少需要 6 個字元。"), Display(Name = "新密碼（不修改請留空）")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password), Compare("NewPassword", ErrorMessage = "兩次輸入的新密碼不一致。"), Display(Name = "確認新密碼")]
    public string? ConfirmNewPassword { get; set; }
}