using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulamanın EF Core veritabanı bağlamı.
// Identity tabloları IdentityDbContext üzerinden gelir; giriş sayfaları sonraki günde eklenecek.
public class UygulamaDbContext : IdentityDbContext<IdentityUser>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> secenekler)
        : base(secenekler)
    {
    }

    public DbSet<Klinik> Klinikler { get; set; } = null!;

    public DbSet<Hizmet> Hizmetler { get; set; } = null!;

    public DbSet<Veteriner> Veterinerler { get; set; } = null!;

    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler { get; set; } = null!;

    public DbSet<HayvanSahibi> HayvanSahipleri { get; set; } = null!;

    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; } = null!;

    public DbSet<AsiKaydi> AsiKayitlari { get; set; } = null!;

    public DbSet<Randevu> Randevular { get; set; } = null!;

    public DbSet<MuayeneNotu> MuayeneNotlari { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity şeması (kullanıcı, rol, anahtar tabloları) önce kurulmalı.
        base.OnModelCreating(modelBuilder);

        IliskileriYapilandir(modelBuilder);
        BaslangicVerisiniEkle(modelBuilder);
    }

    // Silme davranışı: yalnızca aşı kaydı, müsaitlik ve muayene notu üst kaydıyla birlikte silinir.
    // Diğer bire-çok ilişkilerde bağlı kayıt varken üst kayıt silinemez (Restrict).
    private static void IliskileriYapilandir(ModelBuilder modelBuilder)
    {
        // Veteriner ile hizmet arasındaki çoka-çok ilişki. Ara tablo satırları EF tarafından yönetilir.
        modelBuilder.Entity<Veteriner>()
            .Property(v => v.Aktif)
            .HasDefaultValue(true);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(ara => ara.ToTable("VeterinerHizmet"));

        modelBuilder.Entity<Klinik>()
            .HasMany(k => k.Hizmetler)
            .WithOne(h => h.Klinik)
            .HasForeignKey(h => h.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Klinik>()
            .HasMany(k => k.Veterinerler)
            .WithOne(v => v.Klinik)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Klinik>()
            .HasMany(k => k.Randevular)
            .WithOne(r => r.Klinik)
            .HasForeignKey(r => r.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HayvanSahibi>()
            .HasMany(s => s.EvcilHayvanlar)
            .WithOne(e => e.HayvanSahibi)
            .HasForeignKey(e => e.HayvanSahibiId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EvcilHayvan>()
            .HasMany(e => e.AsiKayitlari)
            .WithOne(a => a.EvcilHayvan)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EvcilHayvan>()
            .HasMany(e => e.Randevular)
            .WithOne(r => r.EvcilHayvan)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Musaitlikler)
            .WithOne(m => m.Veteriner)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Randevular)
            .WithOne(r => r.Veteriner)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hizmet>()
            .HasMany(h => h.Randevular)
            .WithOne(r => r.Hizmet)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu başına tek muayene notu. RandevuId benzersiz yabancı anahtardır.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.MuayeneNotu)
            .WithOne(n => n.Randevu)
            .HasForeignKey<MuayeneNotu>(n => n.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    // Sabit kimlikli başlangıç verisi. Migration ile veritabanına yazılır.
    private static void BaslangicVerisiniEkle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Pati Veteriner Kliniği",
            Adres = "Atatürk Caddesi No:12, Kadıköy, İstanbul",
            Telefon = "02161234567",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(18, 0, 0)
        });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet
            {
                Id = 1,
                Ad = "Muayene",
                Aciklama = "Genel sağlık muayenesi",
                SureDakika = 30,
                Ucret = 500m,
                KlinikId = 1
            },
            new Hizmet
            {
                Id = 2,
                Ad = "Aşı",
                Aciklama = "Koruyucu aşı uygulaması",
                SureDakika = 20,
                Ucret = 350m,
                KlinikId = 1
            },
            new Hizmet
            {
                Id = 3,
                Ad = "Kısırlaştırma",
                Aciklama = "Cerrahi kısırlaştırma işlemi",
                SureDakika = 90,
                Ucret = 3500m,
                KlinikId = 1
            },
            new Hizmet
            {
                Id = 4,
                Ad = "Diş Temizliği",
                Aciklama = "Diş taşı temizliği ve ağız bakımı",
                SureDakika = 45,
                Ucret = 1500m,
                KlinikId = 1
            },
            new Hizmet
            {
                Id = 5,
                Ad = "Tıraş ve Bakım",
                Aciklama = "Tüy tıraşı ve genel bakım",
                SureDakika = 60,
                Ucret = 800m,
                KlinikId = 1
            });
    }
}
