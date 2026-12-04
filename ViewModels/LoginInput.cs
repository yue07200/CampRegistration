using System.ComponentModel.DataAnnotations;
namespace CampRegistration.ViewModels;
public class LoginInput
{
    [Required(ErrorMessage = "請填寫電子郵件。"), EmailAddress(ErrorMessage = "請填寫有效的電子郵件。"), Display(Name = "電子郵件")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "請填寫密碼。"), DataType(DataType.Password), Display(Name = "密碼")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
