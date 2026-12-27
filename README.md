<div align="center">
<h1>Music Mini & Spotify Mini</h1>
<p>Windows 11 için iki küçük, saydam müzik kumandası. Oyundan çıkmadan şarkı değiştir, ses seviyesini ayarla ve ara.</p>
<table>
<tr>
<td align="center" width="300"><img src="assets/MusicMini.png" width="88" alt="Music Mini"><br><strong>YouTube Music Mini</strong><br>Chrome web uygulaması<br><br><a href="https://github.com/MyMoosh/youtubemusicfreewidget-/releases/latest/download/MusicMini-Setup.exe"><b>YouTube Music Mini indir (.exe)</b></a></td>
<td align="center" width="300"><img src="spotify/assets/SpotifyMini.png" width="88" alt="Spotify Mini"><br><strong>Spotify Mini</strong><br>Spotify masaüstü uygulaması<br><br><a href="https://github.com/MyMoosh/youtubemusicfreewidget-/releases/latest/download/SpotifyMini-Setup.exe"><b>Spotify Mini indir (.exe)</b></a></td>
</tr>
</table>
<p><a href="https://github.com/MyMoosh/youtubemusicfreewidget-/releases/latest">Sürüm notları ve SHA-256 değerleri</a> · Windows 11 x64</p>
<img src="docs/controls.png" width="411" alt="Music Mini oynatma ve ses kontrolleri">
</div>

## Kurulum

İstediğin widget’ı indir. İkisini de kurabilirsin. Masaüstü kısayolu ve Windows açılışında başlatma seçenekleri birbirinden bağımsızdır.

- **YouTube Music Mini** için `MusicMini-Setup.exe` dosyasını çalıştır. Kurucu gerekirse [YouTube Music](https://music.youtube.com/) yükleme penceresini Chrome’da açmayı dener. Yüklemeyi onayla. Pencere açılmazsa [kurulum videosuna](https://youtube.com/shorts/m8-C2w8IstU?si=iKUHVoSqv5-iPaTj) bak.
- **Spotify Mini** için `SpotifyMini-Setup.exe` dosyasını çalıştır. Spotify eksikse kurucu [resmi indirme sayfasını](https://www.spotify.com/download/windows/) açar. Spotify’ı yükleyip oturum aç. Kurucu uygulamayı algıladığında devam eder.

Başlat menüsünden widget’ı aç ve ilk şarkıyı müzik uygulamasında başlat. Kurulum dosyaları dijital olarak imzalanmadı. Windows uyarı gösterebilir. Sürümdeki `SHA256SUMS.txt` dosyası her iki kurucunun SHA-256 değerlerini içerir.

## Kontroller

| Hareket | İşlev |
| --- | --- |
| Üzerine gel | Oynatma, şarkı süresi ve ses kontrollerini gösterir. |
| Başlığı sürükle ve raptiyeye bas | Konumu değiştirir ve sabitler. |
| Başlığa veya büyütece bas | Müzik penceresini öne getirir veya aramayı açar. |
| Küçük penceredeki aşağı oka bas | Müzik penceresini gizler. |
| Dişliye bas veya sağ tıkla | Altı tema, boyut ve saydamlık seçeneklerini gösterir. |
| Alt + K | Oyun kilidini değiştirir. Kilitliyken tıklamalar oyuna geçer. |

**İki widget aynı anda açıksa** Alt + K’yi önce açılan widget alır. Spotify Mini, Alt + K doluysa Alt + S’yi dener. YouTube Music Mini’yi önce başlatırsan iki kısayolu da kullanabilirsin. Etkin kısayolu sağ tık menüsünde görebilirsin. Bildirim alanındaki simge de kilidi açar.

| Music Mini küçük görünüm | Sağ tık menüsü |
| --- | --- |
| ![Küçük oynatıcı](docs/compact.png) | ![Widget menüsü](docs/menu.png) |

Görseller Music Mini’nin çizim kodundan örnek şarkı bilgileriyle üretildi.

## Bilinen sınırlar

- İki widget da Windows medya oturumunu kullanır. Şarkıda ileri geri sarma desteği oynatıcıya bağlıdır. Oyunlarda kenarlıksız tam ekran önerilir. Özel tam ekran modunda görünürlük garanti edilmez.
- YouTube Music Mini ses ayarı diğer Chrome sekmelerini de etkileyebilir. Sayfa yakınlaştırmasını sıfırlamak için Ctrl + 0 kullan. Chrome sürümü ve dil ayarı otomatik kurulumu etkileyebilir.
- Spotify Mini masaüstü uygulamasının sesini ayarlar. Spotify’ın pencere boyutu ve arama davranışı sürüme göre değişebilir. Bu ilk Spotify sürümü farklı bilgisayarlarda kapsamlı olarak denenmedi.

## Güncelleme ve kaldırma

Müzik penceresini sağ tık menüsünden görev çubuğuna geri getir ve widget’ı kapat. Güncellemek için ilgili kurucuyu yeniden çalıştır. Kaldırmak için aşağıdaki ilgili klasörü ve uygulamanın masaüstü, Başlat menüsü ve varsa `shell:startup` kısayollarını sil. Klasörü silmek görünüm ve konum ayarlarını da kaldırır.

| Widget | Kurulum klasörü | Kaynak | Derleme |
| --- | --- | --- | --- |
| YouTube Music Mini | `%LOCALAPPDATA%\Programs\MusicMini` | [Widget](src/Mini.cs) · [Kurucu](installer/Setup.cs) | `.\build.ps1` |
| Spotify Mini | `%LOCALAPPDATA%\Programs\SpotifyMini` | [Widget](spotify/src/Mini.cs) · [Kurucu](spotify/installer/Setup.cs) | `.\spotify\build.ps1` |

Derleme komutlarını depo kökünde PowerShell ile çalıştır. Windows x64, .NET Framework 4.x derleyicisi ve Windows WinMetadata dosyaları gerekir. Çıktılar ilgili projenin `bin` klasörüne yazılır.

Bu bağımsız projenin Google, YouTube veya Spotify ile resmî bağlantısı yoktur. Widget’lar şarkı indirmez ve abonelik özellikleri sağlamaz.
