using System.ComponentModel.DataAnnotations;

namespace CampRegistration.ViewModels;

public class RegisterInput
{
    [Required(ErrorMessage = "請填寫姓名。"), StringLength(50, ErrorMessage = "姓名不可超過 50 個字元。"), Display(Name = "姓名")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "請填寫電子郵件。"), EmailAddress(ErrorMessage = "請填寫有效的電子郵件。"), StringLength(100, ErrorMessage = "電子郵件不可超過 100 個字元。"), Display(Name = "電子郵件")]
    public string Email { get; set; } = "";

    [StringLength(20, ErrorMessage = "聯絡電話不可超過 20 個字元。"), RegularExpression(@"^\+?(?=(?:[ ()-]*[0-9]){7,15}[ ()-]*$)[0-9 ()-]+$", ErrorMessage = "請輸入有效的聯絡電話（7 至 15 位數字，可包含區碼、空格或連字號）。"), Display(Name = "聯絡電話（選填）")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "請填寫密碼。"), DataType(DataType.Password), MinLength(6, ErrorMessage = "密碼至少需要 6 個字元。"), Display(Name = "密碼")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "請再次確認密碼。"), DataType(DataType.Password), Compare("Password", ErrorMessage = "兩次輸入的密碼不一致。"), Display(Name = "確認密碼")]
    public string ConfirmPassword { get; set; } = "";
}