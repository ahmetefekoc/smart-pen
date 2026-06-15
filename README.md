# SmartPen Classroom

Windows için ekran üzeri çizim aracı. Sunum ve ders sırasında herhangi bir uygulamanın üstünde çizim yapmanızı sağlar (Epic Pen / Fatih Kalem tarzı).

## Özellikler

### Çizim araçları
- **Kalem** — serbest çizim
- **Fosforlu kalem** — yarı saydam vurgulama
- **Ok** — yön gösterme
- **Silgi** — çizgi silme
- **Lazer işaretçi** — sunum modu

### Arayüz
- Sürüklenebilir dikey toolbar
- 8 hazır renk + aktif renk göstergesi
- Dikey kalınlık kaydırıcısı (1–40)
- System tray ikonu (arka planda çalışır)
- Çoklu monitör desteği

### Kaydetme
- Ekran + çizimleri birleştirerek **PNG** olarak kaydetme

## Klavye kısayolları

| Kısayol | İşlev |
|---------|--------|
| `Ctrl + Shift + D` | Çizimi aç / kapat |
| `Ctrl + Z` | Son çizgiyi geri al |
| `P` | Kalem |
| `H` | Fosforlu kalem |
| `A` | Ok |
| `E` | Silgi |
| `L` | Lazer |

> Çizimi kapatmak için toolbar'daki yeşil/turuncu toggle butonuna tekrar basın.

## Gereksinimler

- Windows 10 / 11
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

## Kurulum ve çalıştırma

```bash
# Depoyu klonla
git clone https://github.com/KULLANICI_ADIN/smartpen-classroom.git
cd smartpen-classroom

# Derle
dotnet build

# Çalıştır
dotnet run --project SmartPen.UI
```

Visual Studio ile:
1. `SmartPenClassroom.sln` dosyasını açın
2. `SmartPen.UI` projesini başlangıç projesi yapın
3. `F5` ile çalıştırın

## Kullanım

1. Uygulama açılınca sol tarafta **toolbar** görünür; system tray'de ikon kalır.
2. Yeşil/turuncu butona basarak **çizim modunu** açın.
3. Ekranda istediğiniz yerde çizin.
4. Aynı butona tekrar basarak çizimi kapatın — alttaki uygulamalarla normal çalışmaya devam edersiniz.
5. Tray menüsünden çizimleri temizleyebilir veya uygulamadan çıkabilirsiniz.

## Proje yapısı

```
SmartPenClassroom/
├── SmartPen.UI/                 # WPF arayüz (ana uygulama)
│   ├── DrawingOverlay.xaml      # Tam ekran çizim katmanı
│   ├── ToolbarWindow.xaml       # Araç çubuğu penceresi
│   ├── App.xaml                 # Giriş noktası + tray ikonu
│   └── Services/
│       ├── GlobalHotkeyService.cs
│       ├── ScreenCaptureService.cs
│       ├── OverlayRegionHelper.cs
│       └── WindowZOrderHelper.cs
├── SmartPen.ViewModels/         # ViewModel katmanı
├── SmartPen.Models/             # Modeller (DrawingTool vb.)
├── SmartPen.Services/           # İş mantığı servisleri
├── SmartPen.Core/               # Yardımcı sınıflar
└── SmartPenClassroom.sln
```

## Teknolojiler

- .NET 9
- WPF (Windows Presentation Foundation)
- Win32 P/Invoke (click-through, z-order, pencere bölgesi)
- Microsoft.Extensions.DependencyInjection

## Mimari notu

Uygulama iki ayrı topmost pencereden oluşur:

- **DrawingOverlay** — tüm ekranı kaplayan şeffaf çizim katmanı
- **ToolbarWindow** — her zaman erişilebilir araç çubuğu

Çizim kapalıyken overlay tıklamalara şeffaf geçer (`WS_EX_TRANSPARENT`). Toolbar alanı overlay'den Win32 pencere bölgesi ile ayrılır; böylece çizim sırasında da toolbar tıklanabilir kalır.

## Yol haritası

- [ ] Dikdörtgen, daire, metin araçları
- [ ] JPG / PDF dışa aktarma
- [ ] Özel uygulama ikonu
- [ ] Ayarların kalıcı kaydı (renk, kalınlık, toolbar konumu)
- [ ] Undo/Redo genişletmesi

## Katkıda bulunma

Issue açabilir veya pull request gönderebilirsiniz.

## Lisans

Bu proje eğitim amaçlı geliştirilmiştir.
