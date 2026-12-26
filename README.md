<div align="center">
<img src="assets/MusicMini.png" width="84" alt="Music Mini">
<h1>Music Mini</h1>

Windows 11 için oyun üzerinde kullanılabilen, yarı saydam YouTube Music kumandası.

**[Windows için indir](https://github.com/MyMoosh/youtubemusicfreewidget-/releases/latest/download/MusicMini-Setup.exe)** · [Kurulum videosu](https://youtube.com/shorts/m8-C2w8IstU?si=iKUHVoSqv5-iPaTj) · [Sürümler](https://github.com/MyMoosh/youtubemusicfreewidget-/releases)

<img src="docs/controls.png" alt="Şarkı kontrolleri, süre ve ses çubukları" width="411">
</div>

## İlk çalıştırma

1. Windows 11 x64 üzerinde Chrome ile [YouTube Music](https://music.youtube.com/) sitesini aç. Adres çubuğundaki yükleme simgesini veya **⋮ → Yayınla, kaydet ve paylaş → Sayfayı uygulama olarak yükle** seçeneğini kullan. Uygulama zaten yüklüyse bu adımı geç.
2. **MusicMini-Setup.exe** dosyasını çalıştır. Masaüstü ve Windows başlangıcı seçeneklerini belirle. Kurulum kullanıcı hesabının altında yapılır. YouTube Music bulunamazsa kurulum ekranında video bağlantısı görünür.
3. Başlat menüsünden **YouTube Music Mini** uygulamasını aç. İlk şarkıyı YouTube Music’te başlat. Oyunlarda kenarlıksız tam ekranı tercih et.

Kurulum dosyası dijital olarak imzalanmadı. İndirdiğin dosyanın SHA-256 değerini sürümdeki SHA256SUMS.txt ile karşılaştırabilirsin.

## Kullanım

| Küçük görünüm | Sağ tık menüsü |
| --- | --- |
| ![Küçük oynatıcı](docs/compact.png) | ![Widget menüsü](docs/menu.png) |

Görseller uygulamanın kendi çizim kodundan örnek şarkı bilgileriyle üretildi.

| Hareket | Sonuç |
| --- | --- |
| Fareyi üzerine getir | Önceki, oynat/duraklat, sonraki, süre ve ses kontrolleri açılır. |
| Alt + K | Oyun kilidini değiştirir. Kilitliyken tıklamalar oyuna geçer. Bildirim alanındaki simge de kilidi açar. |
| Başlığı sürükle ve raptiyeye bas | Widget’ın yerini değiştirir ve sabitler. |
| Büyütece bas | Küçük YouTube Music penceresinde arama kutusuna odaklanır. |
| Başlığa veya küçük penceredeki aşağı oka bas | Müzik penceresini gizler. Başlığa tekrar basınca geri gelir. |
| Dişliye bas | Altı tema, boyut ve saydamlık seçeneklerini gösterir. |

## Bilinen sınırlar

- Widget, Chrome ile kurulan YouTube Music web uygulamasını Windows medya oturumu üzerinden kontrol eder. Kullanıcının oturumu Chrome’da kalır. Music Mini şarkı indirmez ve abonelik özellikleri sağlamaz.
- Ses kaydırıcısı aynı çıkıştaki diğer Chrome sekmelerini de etkileyebilir. İleri geri sarma, medya oturumunun sunduğu desteğe bağlıdır.
- Küçük pencere açılırken YouTube Music sayfasının yakınlaştırma düzeyi değişebilir. Chrome bu ayarı aynı site için saklayabilir. Ctrl + 0 varsayılan yakınlaştırmayı geri getirir.
- Arama ve gizleme düğmeleri Chrome sürümü, dil ve ekran ölçeğinden etkilenebilir. Özel tam ekran oyunlarda pencerenin görünürlüğü garanti edilmez. Farklı bilgisayarlarda kapsamlı uyumluluk testi yapılmadı.

## Güncelleme ve kaldırma

Sağ tık menüsünden YouTube Music’i görev çubuğuna geri getir ve widget’ı kapat. Güncellemek için yeni kurulum dosyasını çalıştır. Kaldırmak için **%LOCALAPPDATA%\Programs\MusicMini** klasörünü ve oluşturduğun **YouTube Music Mini** kısayollarını masaüstünden, Başlat menüsünden ve varsa **shell:startup** klasöründen sil. Görünüm ve konum ayarları uygulama klasöründedir.

## Kaynaktan derleme

Windows x64, .NET Framework 4.x derleyicisi ve Windows sistemindeki WinMetadata dosyaları gerekir. Depo kökünde PowerShell ile aşağıdaki komutu çalıştır.

```powershell
.\build.ps1
```

Çıktılar **bin** klasöründe oluşur. Betik, kurulum dosyasındaki gömülü uygulamanın derlenen EXE ile eşleştiğini kontrol eder. Ana kod [Mini.cs](src/Mini.cs), ses denetimi [Volume.cs](src/Volume.cs), kurulum ekranı [Setup.cs](installer/Setup.cs) dosyasındadır.

Music Mini bağımsız bir projedir. Google veya YouTube ile resmî bir bağlantısı yoktur.
