using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

//randevunun yaşam döngüsündeki durumu
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,

    [Display(Name = "İptal edildi")]
    IptalEdildi = 4
}
