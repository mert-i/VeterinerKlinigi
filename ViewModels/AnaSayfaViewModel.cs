using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Ana sayfada gösterilecek klinik ve hizmet bilgilerini taşır.
public class AnaSayfaViewModel
{
    public string KlinikAd { get; set; } = "Veteriner Kliniği";

    public string? Adres { get; set; }

    public string? Telefon { get; set; }

    public TimeSpan? AcilisSaati { get; set; }

    public TimeSpan? KapanisSaati { get; set; }

    public List<Hizmet> Hizmetler { get; set; } = [];
}
