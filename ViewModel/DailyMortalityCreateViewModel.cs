
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class DailyMortalityCreateViewModel
{
    [Range(1, int.MaxValue,
        ErrorMessage = "عدد النافق يجب أن يكون أكبر من صفر")]
    public int DeadCount { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateOnly RecordDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}
