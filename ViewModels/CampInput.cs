using System.ComponentModel.DataAnnotations;
namespace CampRegistration.ViewModels;
public class CampInput
{
    [Display(Name = "營隊名稱"), Required(ErrorMessage = "請填寫營隊名稱。"), StringLength(100, ErrorMessage = "營隊名稱最多 100 字。")]
    public string Name { get; set; } = "";
    [Display(Name = "活動地點"), Required(ErrorMessage = "請填寫活動地點。"), StringLength(100, ErrorMessage = "活動地點最多 100 字。")]
    public string Location { get; set; } = "";
    [Display(Name = "營隊介紹"), Required(ErrorMessage = "請填寫營隊介紹。"), StringLength(4000, ErrorMessage = "營隊介紹最多 4000 字。")]
    public string Description { get; set; } = "";
    [Display(Name = "公開上架")] public bool IsPublished { get; set; } = true;
    public int Version { get; set; }
}
