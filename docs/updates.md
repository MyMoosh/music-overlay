# İmzalı güncellemeler

Her sürümde src/Updates.cs içindeki AssemblyVersion değerini artır. Örneğin v1.4.1 için 1.4.1.0 kullan. Sürüm notunu docs/v1.4.1.md olarak kaydet. Etiketi göndermek GitHub üzerinde bir taslak hazırlar.

Yayın anahtarının bulunduğu Windows hesabında aynı etiketin kaynak kodu ile PowerShell üzerinden çalıştır.

```powershell
.\build.ps1
.\spotify\build.ps1
.\tests\run.ps1
.\tests\compat.ps1
.\package-release.ps1
```

Paketleme iki uygulamanın kurucularını karşılaştırır, imzalar ve güncelleme kontrollerini çalıştırır. Başarıdan sonra bin/release içindeki yedi dosyayı adlarını değiştirmeden aynı GitHub Releases taslağına yükle. Her iki kurucu, iki uygulama EXE dosyası, iki .update dosyası ve SHA256SUMS.txt bulunmalı. Yüklenen dosyaların özetlerini karşılaştır. Taslağı en son kararlı sürüm olarak yayımla. Tek bir uygulama değişmiş olsa bile ikisinin de dosyaları gereklidir.

Windows CNG anahtarı MyMoosh.MusicOverlay.Release.1 kullanıcı hesabına bağlıdır. Özel anahtar dışarı aktarılamaz. Hesabı veya bilgisayarı değiştirmeden önce mevcut anahtar ile yeni açık anahtarı içeren geçiş sürümünü imzala. Anahtar kaybolursa eski istemciler için yeniden elle kurulum gerekir. Güncelleme imzası Windows Authenticode yayıncı sertifikası sağlamaz.

Widget, GitHub Releases üzerinden uygulama adı, dört parçalı sürüm ve SHA-256 özeti içeren RSA imzalı bildirimi kontrol eder. Ağ bağlantısı kurulamazsa kurulu sürüm çalışmaya devam eder. Paket başlatılmadan önce yeniden doğrulanır. Yeni uygulama açılış onayından önce çıkarsa önceki EXE dosyası geri yüklenir. Uygulama yanıt vermeden çalışır durumda kalırsa işlem sonlandırılmaz. Hatalar yerel medya günlüğüne yazılır. Bu durumda widget kapatıldıktan sonra uygun kurucu elle çalıştırılabilir.
