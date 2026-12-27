<div align="center">
<h1>Music Overlay – Spotify & YouTube Music</h1>
<p>Windows 11 için iki küçük, saydam müzik kumandası. Oyundan çıkmadan şarkı değiştir, ses seviyesini ayarla ve ara.</p>
<img src="docs/controls.png" width="620" alt="Mor kristal temasıyla oynatma, süre ve ses kontrolleri">
<p><strong>Mor kristal · %10 saydamlık</strong><br>İki widget da ilk kurulumda bu görünümle açılır. Kayıtlı ayarların güncellemede korunur.</p>
<table>
<tr>
<td align="center" width="300"><img src="assets/YouTubeMusicOverlay.png" width="88" alt="YouTube Music Overlay"><br><strong>YouTube Music Overlay</strong><br>Chrome web uygulaması<br><br><a href="https://github.com/MyMoosh/music-overlay/releases/latest/download/YouTubeMusicOverlay-Setup.exe"><b>YouTube Music Overlay indir (.exe)</b></a></td>
<td align="center" width="300"><img src="spotify/assets/SpotifyOverlay.png" width="88" alt="Spotify Overlay"><br><strong>Spotify Overlay</strong><br>Spotify masaüstü uygulaması<br><br><a href="https://github.com/MyMoosh/music-overlay/releases/latest/download/SpotifyOverlay-Setup.exe"><b>Spotify Overlay indir (.exe)</b></a></td>
</tr>
</table>
<p><a href="https://github.com/MyMoosh/music-overlay/releases/latest">Sürüm notları ve SHA-256 değerleri</a> · Windows 11 x64</p>

</div>

## Mor kristal

<div align="center">
<img src="docs/compact.png" width="360" alt="Fare uzaktayken görünen küçük oynatıcı">
</div>

Fareyi uzaklaştırdığında yalnızca parça bilgileri görünür. Üzerine geldiğinde oynatma, ses ve süre kontrolleri açılır. Menülerin zemini widget’ın saydamlığından bağımsızdır.

<div align="center">
<strong>Dişli menüsü</strong><br>
<img src="docs/settings.png" width="481" alt="Widget üzerindeki dişli menüsü ve Menüyü kapat seçeneği">
</div>

**Menüyü kapat** yalnızca ayarları kapatır. Widget açık kalır. Uygulamadan çıkmak için sağ tık menüsünde **Widget’ı kapat** seçeneğini kullan.

<div align="center">
<strong>Sağ tık menüsü ve tema seçenekleri</strong><br>
<img src="docs/menu.png" height="268" alt="Koyu zeminli sağ tık menüsü"> &nbsp; <img src="docs/themes.png" height="268" alt="Altı tema arasından seçili Mor kristal">
</div>

Dişliden **Tema** veya **Saydamlık** seçeneğini değiştir. **Varsayılan görünüme dön** ile Mor kristal, %10 saydamlık ve %100 boyut geri gelir.

_Görseller widget’ın kendi çizim koduyla oluşturuldu. Şarkı bilgileri ve arka plan örnektir._

## Kurulum

İstediğin widget’ı indir. İkisini de kurabilirsin. Masaüstü kısayolu ve Windows açılışında başlatma seçenekleri birbirinden bağımsızdır.

- **YouTube Music Overlay** için `YouTubeMusicOverlay-Setup.exe` dosyasını çalıştır. Kurucu gerekirse [YouTube Music](https://music.youtube.com/) yükleme penceresini Chrome’da açmayı dener. Yüklemeyi onayla. Pencere açılmazsa [kurulum videosuna](https://youtube.com/shorts/m8-C2w8IstU?si=iKUHVoSqv5-iPaTj) bak.
- **Spotify Overlay** için `SpotifyOverlay-Setup.exe` dosyasını çalıştır. Spotify eksikse kurucu [resmi indirme sayfasını](https://www.spotify.com/download/windows/) açar. Spotify’ı yükleyip oturum aç. Kurucu uygulamayı algıladığında devam eder.

Başlat menüsünden widget’ı aç. Widget ana ekranın ortasında açılır. Kısayola yeniden tıklarsan merkeze döner. Müzik penceresi öne gelmez. Oynatıcı son parçayı bildiriyorsa bilgileri widget’ta görürsün. Henüz parça seçilmediyse başlığa tıklayıp müzik uygulamasından bir şarkı seç. Kurulum dosyaları dijital olarak imzalanmadı. Windows uyarı gösterebilir. Sürümdeki `SHA256SUMS.txt` dosyası her iki kurucunun SHA-256 değerlerini içerir.

## Kontroller

| Hareket | İşlev |
| --- | --- |
| Üzerine gel | Oynatma, şarkı süresi ve ses kontrollerini gösterir. |
| Başlığı sürükle ve raptiyeye bas | Konumu bu oturum için değiştirir ve sabitler. |
| Başlığa veya büyütece bas | Müzik penceresini öne getirir veya aramayı açar. |
| Küçük penceredeki aşağı oka bas | Müzik penceresini gizler. |
| Dişliye bas veya sağ tıkla | Altı tema, boyut ve saydamlık seçeneklerini gösterir. |
| Alt + K | Oyun kilidini değiştirir. Kilitliyken tıklamalar oyuna geçer. |

Her iki uygulamada da **Alt + K** oyun kilidini açar ve kapatır. Kısayol kullanımda ise sağ tık menüsünden **Oyun kilidi** seçeneğini kullan. Kilidi kaldırmak için Windows bildirim alanındaki widget simgesine tıklayabilirsin. **Ayarlar → Kullanım kılavuzu** bölümünde tüm kontrolleri bulabilirsin.

## Bilinen sınırlar

- İki widget da Windows medya oturumunu kullanır. Şarkıda ileri geri sarma desteği oynatıcıya bağlıdır. Oyunlarda kenarlıksız tam ekran önerilir. Özel tam ekran modunda görünürlük garanti edilmez.
- YouTube Music Overlay ses ayarı diğer Chrome sekmelerini de etkileyebilir. Sayfa yakınlaştırmasını sıfırlamak için Ctrl + 0 kullan. Chrome sürümü ve dil ayarı otomatik kurulumu etkileyebilir.
- Spotify Overlay masaüstü uygulamasının sesini ayarlar. Spotify’ın pencere boyutu ve arama davranışı sürüme göre değişebilir. Bu ilk Spotify sürümü farklı bilgisayarlarda kapsamlı olarak denenmedi.

## Güncelleme ve kaldırma

1.4.0 öncesi sürümler için kurucuyu bir kez daha çalıştır. 1.4.0 ve sonrasında kurulu widget günde bir kez GitHub üzerinden kendi güncellemesini kontrol eder. Oyun kilidi açıkken veya ön planda tam ekran bir pencere varken kontrolü erteler. İmzalı yeni sürümü arka planda indirir ve sonraki uygun açılışta uygular. Ayarlar korunur. [Yayın ve doğrulama adımları](docs/updates.md)

Kaldırmak için müzik penceresini sağ tık menüsünden görev çubuğuna geri getir ve widget’ı kapat. Ardından aşağıdaki ilgili klasörü ve uygulamanın masaüstü, Başlat menüsü ve varsa `shell:startup` kısayollarını sil. Klasörü silmek görünüm ayarlarını da kaldırır.

| Widget | Kurulum klasörü | Kaynak | Derleme |
| --- | --- | --- | --- |
| YouTube Music Overlay | `%LOCALAPPDATA%\Programs\YouTubeMusicOverlay` | [Widget](src/Mini.cs) · [Kurucu](installer/Setup.cs) | `.\build.ps1` |
| Spotify Overlay | `%LOCALAPPDATA%\Programs\SpotifyOverlay` | [Widget](spotify/src/Mini.cs) · [Kurucu](spotify/installer/Setup.cs) | `.\spotify\build.ps1` |

Derleme komutlarını depo kökünde PowerShell ile çalıştır. Windows x64, .NET Framework 4.x derleyicisi ve Windows WinMetadata dosyaları gerekir. Çıktılar ilgili projenin `bin` klasörüne yazılır.

Bu bağımsız projenin Google, YouTube veya Spotify ile resmî bağlantısı yoktur. Widget’lar şarkı indirmez ve abonelik özellikleri sağlamaz.
