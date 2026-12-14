using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Admin randevu listesi sayfası için filtre kriterlerini ve sonuçları taşır.
public class AdminRandevuIndexViewModel
{
    [Display(Name = "Durum")]
    public RandevuDurumu? Durum { get; set; }

    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Başlangıç Tarihi")]
    public DateTime? BaslangicTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Bitiş Tarihi")]
    public DateTime? BitisTarihi { get; set; }

    public List<RandevuListeOgesiViewModel> Randevular { get; set; } = [];
}
