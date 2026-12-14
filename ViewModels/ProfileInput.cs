using System.ComponentModel.DataAnnotations;

namespace CampRegistration.ViewModels;

public class ProfileInput
{
    public string? EditVersion { get; set; }
    [Display(Name = "電子郵件（帳號）")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "請填寫姓名。"), StringLength(50, ErrorMessage = "姓名不可超過 50 個字元。"), Display(Name = "姓名")]
    public string Name { get; set; } = "";

    [StringLength(20, ErrorMessage = "聯絡電話不可超過 20 個字元。"), RegularExpression(@"^\+?(?=(?:[ ()-]*[0-9]){7,15}[ ()-]*$)[0-9 ()-]+$", ErrorMessage = "請輸入有效的聯絡電話（7 至 15 位數字，可包含區碼、空格或連字號）。"), Display(Name = "聯絡電話")]
    public string? Phone { get; set; }

    [DataType(DataType.Password), Display(Name = "目前密碼（僅變更密碼時必填）")]
    public string? CurrentPassword { get; set; }

    [DataType(DataType.Password), MinLength(6, ErrorMessage = "新密碼至少需要 6 個字元。"), Display(Name = "新密碼（不修改請留空）")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password), Compare("NewPassword", ErrorMessage = "兩次輸入的新密碼不一致。"), Display(Name = "確認新密碼")]
    public string? ConfirmNewPassword { get; set; }
}