# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## 📌 Proje ve Öğrenci Bilgileri

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası:** B231210012
- **Adı Soyadı:** Mert İNCE
- **Ders Grubu:** 1A
- **GitHub Bağlantısı:** https://github.com/mert-i/VeterinerKlinigi

---

## 📝 Proje Hakkında

Bu proje, Web Programlama dersi dönem ödevi kapsamında ASP.NET Core MVC (.NET 10 LTS) altyapısı kullanılarak geliştirilmiştir. Sistem, veteriner kliniklerinin sunduğu hizmetleri veteriner hekimlerin uzmanlık ve müsaitlik durumlarını evcil hayvanların muayene/aşı geçmişini ve hayvan sahiplerinin randevularını yönetebilecek niteliktedir. Ayrıca bir yapay zekâ asistanının sistem verilerini sorgulamasına ve işlem yapmasına olanak tanıyan MCP (Model Context Protocol) sunucusu entegrasyonu içermektedir.

---

## 🛠️ Kullanılan Teknolojiler

- **Çatı ve Dil:** ASP.NET Core MVC & Web API (.NET 10 LTS, C# 14)
- **Veri Erişimi ve Veritabanı:** Entity Framework Core 10, SQLite (`Microsoft.EntityFrameworkCore.Sqlite`)
- **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity (Cookie tabanlı MVC oturumu + `/mcp` ucu için özel `Basic` kimlik doğrulama işleyicisi)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (`Streamable HTTP` aktarımı)
- **Arayüz:** Razor Views, Bootstrap 5, jQuery Validation (istemci ve sunucu tarafı doğrulama)

---

## 🚀 Kurulum ve Çalıştırma

1. **.NET 10 SDK** kurulu olduğundan emin olun.
2. Proje kök dizininde uygulamayı başlatın:

```bash
dotnet run
```

3. Uygulama ilk açılışta `BaslangicVerisi.HazirlaAsync` üzerinden bekleyen EF Core migration'larını otomatik uygular; varsayılan rolleri (`Admin`, `Veteriner`, `HayvanSahibi`), yönetici hesabını, klinik ve hizmet verilerini oluşturur. `Development` ortamında ek olarak demo veterinerler, müsaitlikler, hayvan sahibi, evcil hayvanlar, aşı kayıtları ve örnek randevu verisi otomatik yüklenir.
4. Tarayıcıdan [launchSettings.json](Properties/launchSettings.json) profiline göre `http://localhost:5287` (veya `https://localhost:7089`) adresini açın.

---

## 👥 Demo Hesaplar ve Rol Yetkileri

| Rol | Ad Soyad / Açıklama | E-posta | Şifre | Temel Yetkiler |
| --- | --- | --- | --- | --- |
| `Admin` | Sistem Yöneticisi | `b231210012@sakarya.edu.tr` | `sau` | Yönetim özeti, klinik bilgileri, hizmet CRUD, veteriner CRUD (Identity hesabı ve `Çalışıyor`/`Çalışmıyor` durumu ile), veteriner müsaitlikleri, tüm randevuları filtreleme/iptal etme/silme, admin rapor API'si ve şifre değiştirme |
| `Veteriner` | Dr. Ahmet Yılmaz | `veteriner1@klinik.com` | `123` | Yalnızca kendi randevularını görüntüleme, `Bekliyor` randevuları onaylama/reddetme, `Bekliyor`/`Onaylandi` randevuları iptal etme, saati gelmiş randevulara muayene notu yazma (`Tamamlandi` geçişi), randevulu hayvanların aşı geçmişini görme/aşı ekleme ve kendi profil/şifre yönetimi |
| `Veteriner` | Dr. Zeynep Kaya | `veteriner2@klinik.com` | `123` | Yukarıdaki `Veteriner` yetkilerinin tamamı |
| `HayvanSahibi` | Mehmet Demir | `sahip@klinik.com` | `123` | Kendi evcil hayvanlarını yaş girişiyle yönetme (fotoğraf yükleme dahil), aşı takibi, aktif hekimlerle adımlı randevu alma, `Bekliyor` randevuyu iptal etme (`IptalEdildi`), muayene notu görüntüleme, kendi profil/şifre yönetimi ve `/mcp` üzerinden yapay zekâ araçlarına erişim |

---

## 🗄️ Veritabanı Modeli

Veritabanı şeması Entity Framework Core Code-First yaklaşımı ile modellenmiştir (`UygulamaDbContext`). İlişkisel bütünlük için kritik bire-çok bağlantılarda `Restrict` silme davranışı, alt kayıt niteliğindeki `VeterinerMusaitlik`, `AsiKaydi` ve `MuayeneNotu` tablolarında ise `Cascade` silme davranışı uygulanmıştır.

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "barindirir"
    Klinik ||--o{ Randevu : "ev_sahipligi_yapar"
    Veteriner }o--o{ Hizmet : "verebilir (VeterinerHizmet)"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlikleri"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "kapsar"
    HayvanSahibi ||--o{ EvcilHayvan : "sahiptir"
    EvcilHayvan ||--o{ AsiKaydi : "asi_kayitlari"
    EvcilHayvan ||--o{ Randevu : "randevulari"
    Randevu ||--o| MuayeneNotu : "muayene_notu"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string Eposta
        string IdentityUserId
        int KlinikId FK
        bool Aktif
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
    }

    HayvanSahibi {
        int Id PK
        string AdSoyad
        string Telefon
        string Eposta
        string Adres
        string IdentityUserId
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        decimal Kilo
        string FotografYolu
        int HayvanSahibiId FK
    }

    AsiKaydi {
        int Id PK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
        string Notlar
        int EvcilHayvanId FK
    }

    Randevu {
        int Id PK
        DateTime RandevuTarihi
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        int KlinikId FK
    }

    MuayeneNotu {
        int Id PK
        string Tani
        string TedaviVeAciklama
        DateTime OlusturulmaTarihi
        int RandevuId FK
    }
```

### İlişkilerin Özeti

- **Klinik – Hizmet / Veteriner / Randevu (1-N):** Her hizmet, veteriner ve randevu bir kliniğe bağlıdır.
- **Veteriner – Hizmet (N-N):** Bir veteriner birden fazla hizmet verebilir, bir hizmet birden fazla veteriner tarafından sunulabilir (`VeterinerHizmet` ara tablosu).
- **Veteriner – VeterinerMusaitlik (1-N):** Veterinerlerin haftanın günlerine göre çalışma saat aralıklarını tutar; her gün için en fazla bir kayıt oluşturulabilir.
- **HayvanSahibi – EvcilHayvan (1-N):** Her hayvan sahibi bir Identity kullanıcısıyla eşleşir ve yalnızca kendi evcil hayvanlarını yönetebilir.
- **EvcilHayvan – AsiKaydi (1-N):** Hayvana uygulanan geçmiş ve sonraki doz tarihli aşı kayıtlarını saklar.
- **Randevu – MuayeneNotu (1-0..1):** Her randevuda en fazla bir muayene notu bulunabilir (`RandevuId` tekil yabancı anahtardır).

### Öne Çıkan İş Kuralları

- **Randevu Durum Akışı:** Randevular `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi` ve `IptalEdildi` durumlarına sahiptir; tüm geçişler `RandevuServisi` içinde sunucu tarafında denetlenir (`Reddedildi`, `Tamamlandi` ve `IptalEdildi` son durumlardır). Mevcut randevuların tarih ve saati admin dahil hiçbir rol tarafından sonradan değiştirilemez.
- **Sabit Öğle Arası ve Hekim Aktifliği:** Tüm veterinerler ve günler için `12:00–13:00` öğle arasıdır; uygun saat üretiminde, web/API randevu oluşturmada ve MCP araçlarında bu aralıkla çakışan saatler elenir. `Çalışmıyor` (`Aktif = false`) durumundaki hekimlerden yeni randevu alınamaz; ancak geçmiş ve mevcut randevuları korunur.
- **Benzersiz Telefon ve İsteğe Bağlı Adres:** Telefon numaraları `ITelefonServisi` ile normalleştirilip (`+90` / baştaki `0` temizlenerek son 10 hane) `HayvanSahibi` ve `Veteriner` genelinde benzersiz doğrulanır. Kayıt ve profil formlarında adres alanı isteğe bağlıdır.

---

## ✨ Rol Bazlı Özellikler

### Ziyaretçi (Giriş Yapmamış Kullanıcı)
- Ana sayfada klinik bilgilerini, çalışma saatlerini ve sunulan hizmet listesini görüntüleme.
- Yeni hayvan sahibi hesabı oluşturma (`/Hesap/Kayit`; adres isteğe bağlı, telefon benzersizlik kontrollü) ve giriş yapma (`/Hesap/Giris`).
- Herkese açık REST API uçlarını sorgulama.

### Admin (`Admin` Rolü)
- Yönetim özet ekranında toplam randevu, bekleyen randevu, evcil hayvan ve veteriner sayılarını görüntüleme (`/Yonetim`).
- Klinik çalışma saatlerini ve iletişim bilgilerini görüntüleme/güncelleme (`/Klinik`).
- Hizmet ekleme, düzenleme ve silme (`/Hizmet`).
- Veteriner ekleme, düzenleme, silme ve hizmet eşleştirmesi; veteriner eklenirken hafta içi (`Pazartesi–Cuma`) otomatik `09:00–18:00` müsaitlik oluşturulması, düzenleme sayfasından `Çalışıyor / Çalışmıyor` (`Aktif`) durumunu değiştirme ve Identity hesabını yönetme (`/Veteriner`). Randevusu bulunan veteriner silinemez.
- Veteriner haftalık müsaitlik aralıklarını yönetme (`/VeterinerMusaitlik`; gün başına en fazla bir kayıt, `12:00–13:00` öğle arası bilgilendirmesi).
- Tüm randevuları durum (`İptal edildi` dahil), veteriner ve tarih aralığına göre filtreleme; `Bekliyor` veya `Onaylandi` durumundaki randevuları iptal etme (`IptalEdildi`) veya silme (`/AdminRandevu`). Mevcut randevuların tarih ve saati salt okunur olup değiştirilemez.
- Tamamlanan randevular üzerinden hizmet bazlı ciro rapor API'sine erişme.
- Sağ üst kullanıcı menüsünden (`KullaniciBilgisiViewComponent`) şifre değiştirme (`/Hesap/SifreDegistir`) ve çıkış yapma.

### Veteriner (`Veteriner` Rolü)
- Yalnızca kendisine atanmış randevuları listeleme (`/VeterinerRandevu`).
- `Bekliyor` durumundaki randevuları onaylama veya reddetme (onay pencereli); `Bekliyor` veya `Onaylandi` durumundaki kendi randevularını iptal etme (`IptalEdildi`).
- Randevu saati gelmiş `Onaylandi` / `Tamamlandi` durumundaki randevulara tanı ve tedavi notu ekleme/güncelleme (`/MuayeneNotu`); not kaydedildiğinde randevunun `Tamamlandi` durumuna geçmesi.
- Randevusu bulunan evcil hayvanların aşı kayıtlarını görüntüleme ve yeni aşı kaydı ekleme (`/AsiKaydi`).
- Sağ üst kullanıcı menüsü üzerinden (`Dr. AdSoyad`) kendi profilini görüntüleme/düzenleme ve şifre değiştirme (`/Profil`; e-posta salt okunur).

### Hayvan Sahibi (`HayvanSahibi` Rolü)
- Yalnızca kendine ait evcil hayvanları yaş girişiyle (`0–40`) ekleme, düzenleme, silme, detaylarını ve fotoğraflarını yönetme (`/EvcilHayvan`).
- Kendi hayvanlarının aşı geçmişini ve yaklaşan dozlarını yönetme (`/AsiKaydi`).
- Hizmet, aktif (`Çalışıyor`) veteriner, tarih ve sunucuda çakışma/öğle arası kontrollü uygun saat dilimi seçerek randevu alma (`/Randevu/Al`), `Bekliyor` durumundaki randevuyu iptal etme (`IptalEdildi`) ve tamamlanan randevuların muayene notunu görüntüleme.
- Sağ üst kullanıcı menüsü üzerinden kendi profilini (`AdSoyad`, `Telefon`, isteğe bağlı `Adres`; e-posta salt okunur) ve şifresini yönetme (`/Profil`).
- `/mcp` ucu üzerinden Basic kimlik doğrulamasıyla yapay zekâ araçlarını kullanma.

---

## 🌐 REST API Uçları

Tüm API uçları entity nesnelerini doğrudan döndürmez; yalnızca DTO projeksiyonu uygular.

| Yöntem | Adres | Yetki | Açıklama | Durum Kodları |
| --- | --- | --- | --- | --- |
| `GET` | `/api/hizmetler` | Herkese açık | Hizmetleri ada göre sıralı döndürür (`?ara=` ile ad filtresi) | `200` |
| `GET` | `/api/hizmetler/{id}` | Herkese açık | Belirtilen hizmetin DTO detayını döndürür | `200`, `404` |
| `GET` | `/api/veterinerler` | Herkese açık | Veterinerleri klinik adı ve sundukları hizmetlerle listeler (`?uzmanlik=` ile uzmanlık filtresi; hassas alanlar hariç) | `200` |
| `GET` | `/api/veterinerler/{id}` | Herkese açık | Belirtilen veterinerin DTO detayını döndürür | `200`, `404` |
| `GET` | `/api/uygun-saatler?hizmetId=&tarih=yyyy-MM-dd` | Herkese açık | Hizmet ve tarih için o hizmeti verebilen aktif (`Çalışıyor`) veterinerlerin `12:00–13:00` öğle arası hariç boş saat dilimlerini döndürür | `200`, `400`, `404` |
| `GET` | `/api/raporlar/hizmet-ozeti` | `Admin` (Cookie) | `Tamamlandi` durumundaki randevulara göre hizmet başına randevu sayısı ve toplam ciro özetini döndürür | `200`, `302` / `401`, `403` |

### Örnek İstek ve Yanıt (`/api/uygun-saatler`)

**İstek:**

```http
GET /api/uygun-saatler?hizmetId=1&tarih=2026-12-21 HTTP/1.1
Host: localhost:5287
```

**Örnek JSON Yanıt (`200 OK`):**

```json
{
  "basarili": true,
  "hizmetBulundu": true,
  "mesaj": null,
  "hizmetId": 1,
  "hizmetAd": "Muayene",
  "sureDakika": 30,
  "ucret": 500.0,
  "tarih": "2026-12-21",
  "veterinerler": [
    {
      "veterinerId": 1,
      "adSoyad": "Dr. Ahmet Yılmaz",
      "uzmanlikAlani": "İç Hastalıkları ve Genel Muayene",
      "klinikAd": "Pati Veteriner Kliniği",
      "uygunSaatler": [
        { "baslangic": "09:00", "bitis": "09:30" },
        { "baslangic": "09:30", "bitis": "10:00" },
        { "baslangic": "10:00", "bitis": "10:30" }
      ]
    },
    {
      "veterinerId": 2,
      "adSoyad": "Dr. Zeynep Kaya",
      "uzmanlikAlani": "Cerrahi ve Bakım",
      "klinikAd": "Pati Veteriner Kliniği",
      "uygunSaatler": [
        { "baslangic": "09:00", "bitis": "09:30" },
        { "baslangic": "09:30", "bitis": "10:00" },
        { "baslangic": "10:00", "bitis": "10:30" }
      ]
    }
  ]
}
```

---

## 🤖 MCP (Model Context Protocol) Entegrasyonu

Uygulama, `ModelContextProtocol.AspNetCore` paketinin Streamable HTTP aktarımı ile `/mcp` adresinde MCP sunucusu sunar. Tüm araçlar iş kurallarını `IRandevuServisi` üzerinden çalıştırır ve yalnızca DTO döndürür.

### Kimlik Doğrulama (`/mcp`)

- Varsayılan MVC cookie kimlik doğrulaması korunur; `/mcp` ucu yalnızca `Basic` şeması ve `HayvanSahibi` rolü gerektirir (`McpHayvanSahibiPolitikasi`).
- İsteklerde `Authorization: Basic <base64(eposta:sifre)>` başlığı gönderilir.
- Doğrulama `UserManager.FindByEmailAsync` ve `CheckPasswordAsync` ile yapılır; başka bir kullanıcıya veya role ait veriler hiçbir araçtan döndürülmez.

### MCP Araçları

| Araç Adı | Parametreler | Açıklama |
| --- | --- | --- |
| `uygun_saatler` | `hizmetId` (`int`), `tarih` (`string`, `YYYY-AA-GG`) | Seçilen hizmet ve tarihte o hizmeti verebilen veterinerleri ve uygun saat dilimlerini listeler. |
| `asi_takvimi` | `hayvanAdi` (`string`) | Yalnızca giriş yapan hayvan sahibine ait evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür; hayvan kullanıcıya ait değilse bulunamadı mesajı verir. |
| `randevu_olustur` | `hayvanAdi` (`string`), `hizmetId` (`int`), `veterinerId` (`int`), `tarih` (`string`), `saat` (`string`, `SS:DD`) | Giriş yapan kullanıcının hayvanı için `Bekliyor` durumunda randevu oluşturur; saat çakışması, müsaitlik dışı zaman veya sahiplik hatasında Türkçe neden döner. |

### MCP Inspector ile Bağlantı Adımları

1. Uygulamayı çalıştırın (`dotnet run`).
2. `HayvanSahibi` rolündeki bir hesabın `eposta:sifre` bilgisini UTF-8 Base64 olarak kodlayın.
3. MCP Inspector'ı başlatın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. Inspector arayüzünde:
   - **Transport Type:** `Streamable HTTP`
   - **URL:** `http://localhost:5287/mcp`
   - **Authentication / Custom Headers:** `Authorization` başlığına `Basic <base64_deger>` ekleyin.
5. **Connect** düğmesine tıklayıp `Tools` sekmesinden `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` araçlarını çalıştırın.

---

## 🖼️ Ekran Görüntüleri

- **Ana Sayfa**
  ![Ana Sayfa](docs/ekran-goruntuleri/ana-sayfa.png)

- **Giriş Ekranı**
  ![Giriş Ekranı](docs/ekran-goruntuleri/giris.png)

- **Admin Paneli**
  ![Admin Paneli](docs/ekran-goruntuleri/admin-panel.png)

- **Evcil Hayvan Detay ve Aşı Takibi**
  ![Evcil Hayvan Detay](docs/ekran-goruntuleri/hayvan-detay.png)

- **Randevu Alma**
  ![Randevu Alma](docs/ekran-goruntuleri/randevu-al.png)

- **Veteriner Randevuları**
  ![Veteriner Randevuları](docs/ekran-goruntuleri/veteriner-randevular.png)

- **MCP Inspector**
  ![MCP Inspector](docs/ekran-goruntuleri/mcp-inspector.png)
