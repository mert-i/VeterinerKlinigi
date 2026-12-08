using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

// Veterinerin belirli bir gündeki çalışma aralığı.
// Her kayıt tek bir veterinere aittir (N-1).
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçilmelidir.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [ForeignKey(nameof(VeterinerId))]
    public Veteriner Veteriner { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç Saati")]
    [DataType(DataType.Time)]
    public TimeSpan BaslangicSaati { get; set; }

    [Display(Name = "Bitiş Saati")]
    [DataType(DataType.Time)]
    public TimeSpan BitisSaati { get; set; }
}
