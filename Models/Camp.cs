using System.ComponentModel.DataAnnotations;
namespace CampRegistration.Models;
public class Camp
{
    public int CampId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(4000)] public string Description { get; set; } = "";
    [Required, StringLength(100)] public string Location { get; set; } = "";
    public bool IsPublished { get; set; } = true;
    [ConcurrencyCheck] public int Version { get; set; } = 1;
    public ICollection<CampSession> Sessions { get; set; } = new List<CampSession>();
}
