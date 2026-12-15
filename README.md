<p align="center"><img src="src/Turan.png" width="108" height="108" alt="TURAN Coin"></p>

# TuranBrowser

Windows x64 için Türkçe, sekmeli bir masaüstü tarayıcısı. C# ve WPF arayüzü ilk web adresi açıldığında Microsoft Edge WebView2 motorunu başlatır.

## Kullanım

**Kurulum ile (önerilen)**

1. GitHub'da **Releases** bölümüne gir ve `TURAN_Coin_X.Y.Z_Setup_x64.exe` dosyasını indir.
2. Çalıştır. Varsayılan olarak yönetici yetkisi gerekmeden kullanıcı bazlı kurulur. Başlat menüsü kısayolu eklenir, masaüstü kısayolu isteğe bağlıdır.
3. Yeni sürümün kurulumunu eskisinin üstüne çalıştırman yeterli. Açık uygulama otomatik kapatılır. Kaldırırken profil verileri (yer imleri, geçmiş, parola kasası) varsayılan olarak korunur, silme sorulur.

Sessiz kurulum için: `TURAN_Coin_1.1.1_Setup_x64.exe /VERYSILENT /NORESTART` (tüm kullanıcılar için `/ALLUSERS`, yönetici gerekir).

**Taşınabilir (ZIP)**

1. Windows x64 ZIP dosyasını indir.
2. Tüm arşivi aynı klasöre çıkar. Üç DLL dosyasını uygulamayla birlikte tut.
3. `Turan.exe` dosyasını çalıştır. Önceki sürüm açıksa önce kapat.

Kurulum sihirbazı .NET Framework 4.8 yoksa durur, WebView2 Runtime yoksa indirme sayfasını açmayı önerir. Her iki paket de kod imzası taşımadığı için Windows SmartScreen uyarı gösterebilir; `.sha256` dosyasıyla doğrulayabilirsin.

Windows 10 veya 11 x64, [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) ve güncel [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) gerekir. TURAN uygulaması kod imzası taşımıyor.

## 1.1.0 sürümü

- Sekmelerle bütünleşik küçültme, büyütme, geri yükleme ve kapatma düğmeleri. Boş üst şeritten pencereyi taşıyabilirsin.
- Koyu üç nokta menüsü, yer imleri, geçmiş, indirmeler ve parola kasası.
- Varsayılan Google araması. **Ayarlar ve gizlilik → Arama motoru** bölümünden DuckDuckGo veya Bing seçilebilir. 1.0 profilindeki DuckDuckGo ayarı güncellemede bir kez Google'a geçer. Bing seçimi korunur.
- Arka plan sekmelerini uyutma ve isteğe bağlı oturum geri yükleme.
- Alt şeritte **TURAN** değeri, ana uygulamanın ve erişilebilen WebView2 işlemlerinin çalışma kümeleri toplamını gösterir. Paylaşılan sayfalar birden fazla sayılabilir. **Sistem RAM** çubuğu tüm bilgisayarın fiziksel bellek doluluğunu gösterir. Örnekleme aralığı üç saniyedir. Simge durumunda ölçüm durur.

[Kullanım kılavuzu](src/KULLANIM.txt) · [Sürüm geçmişi](CHANGELOG.md) · [Üçüncü taraf bileşenleri](THIRD-PARTY-NOTICES.txt)

## Yerel veriler

Profil dizini `%LOCALAPPDATA%\TuranCoin\Browser`. Favoriler ve gezinme geçmişi şifresiz profil dosyasında saklanır. Uygulama form verilerini otomatik toplamaz. Kasa kayıtları elle eklenir. Kasa ve yedekler için farklı parolalar kullanabilirsin. Unutulan ana parola kurtarılamaz.

Kasa bağımsız güvenlik denetiminden geçmedi. Gerçek hesap bilgilerini, profil klasörünü, özel anahtarları ya da yedek dosyalarını Git'e veya hata raporlarına ekleme.

## Kaynaktan derleme

Windows x64, Visual Studio 2022 veya üzerinin **.NET masaüstü geliştirme** araçları, .NET Framework 4.8 hedefleme paketi, WebView2 Evergreen Runtime, PowerShell 7 ve kurulum exe'si için [Inno Setup 6.4+](https://jrsoftware.org/isdl.php) gerekir (`choco install innosetup`). Yalnızca ZIP istiyorsan `.\build.ps1 -SkipInstaller` kullan. İlk çalıştırmada NuGet üzerinden Microsoft.Web.WebView2 1.0.3967.48 bileşenleri alınır. İmza ve sürüm bilgileri denetlenir.

```powershell
.\build.ps1
```

Çevrimdışı derlemek için aynı sürümün açılmış Windows paketindeki üç Microsoft DLL dosyasının bulunduğu klasörü belirt.

```powershell
.\build.ps1 -SdkDirectory 'C:\TURAN\Windows'
```

Derlemeden sonra `src\Turan.csproj` Visual Studio ile açılabilir. Betik ZIP'i geçici bir alt klasöre çıkarıp uygulamanın `--test` modunu çalıştırır. Testler ayrı bir profil ve uygulama içi örnek web yanıtı kullanır. Canlı sitelerde oturum açma, indirme veya GitHub'a yayın bu testlere dahil değildir. Betik ardından `installer\Turan.iss` ile kurulum exe'sini derler, geçici bir klasöre sessiz kurar, kurulu kopyada `--test` çalıştırır ve sessizce kaldırır. Bilgisayarda TURAN zaten kuruluysa bu kurulum sınaması, mevcut kurulumu bozmamak için atlanır (`-SkipInstallTest` ile elle de atlanabilir). Doğrulanmış ZIP, kurulum exe'si ve SHA-256 dosyaları `artifacts` altında yer alır.

## GitHub'a ilk aktarım

GitHub'da boş bir depo oluştur. Aşağıdaki örnekte `KULLANICI` yerine kendi kullanıcı veya kuruluş adını yaz. Kaynak ZIP'i kullanıyorsan arşivi açıp **README.md ile aynı dizinde** çalış. `.github/workflows/windows-release.yml` dosyasının arşivden çıktığını kontrol et.

```powershell
git init -b main
git add .
git status --short
git commit -m "TURAN Coin Browser 1.1.1"
git remote add origin https://github.com/AlperenKALAYCI/TuranBrowser.git
git push -u origin main
```

Yerel depoda commit ve `v1.1.1` etiketi zaten varsa ilk dört komutu atla. GitHub Actions ana dalı derler. **Actions → Windows build and release** çalışmasının başarılı olduğunu doğrula.

## Release oluşturma

İlk satırı yalnızca etiket henüz yoksa çalıştır. İkinci satır etiketi uzak depoya gönderir ve başarılı testlerden sonra GitHub Release yayımlar.

```powershell
git tag v1.1.1
git push origin v1.1.1
```

Etiket ve push adımlarını elle yapmak yerine `.\release.ps1` kullanabilirsin. Önce `.\release.ps1 -DryRun` ile yerel build ve testi dener, `.\release.ps1` ise dalı gönderir, `vX.Y.Z` etiketini oluşturur ve gönderir. Sürüm etiketi mevcutsa, çalışma ağacı temiz değilse veya CHANGELOG'da sürüm başlığı yoksa durur.

- `main` dalına gönderimler, bu dala yönelik pull request'ler ve elle başlatılan işler yalnızca derleme, test ve paket üretir.
- `vX.Y.Z` etiketiyle gönderim, `VERSION` ve derleme sürümü eşleşiyorsa Release işini çalıştırır. Yalnızca yayın işi `contents: write` izni kullanır. İş akışına özel anahtar veya kişisel erişim belirteci ekleme.
- Kurulum exe'si ve ZIP yeniden doğrulanır, her biri kendi SHA-256 dosyasıyla birlikte yayımlanır. GitHub kaynak arşivini otomatik sunar. Daha önce yayımlanmış etiketi değiştirmek yerine yeni sürüm çıkar.

Sonraki sürüm için `VERSION`, `src/Program.cs` içindeki AssemblyVersion ve AssemblyInformationalVersion, pencere sürüm yazıları, kılavuz ve değişiklik geçmişini güncelle. Etiketi göndermeden önce örneğin `.\build.ps1 -Tag v1.1.1` ile doğrula.

## Dağıtım

Bu depoda üçüncü taraf bileşenlerinin şartları [bildirim dosyasında](THIRD-PARTY-NOTICES.txt) belirtilir. Proje sahibi kaynak kodu için ayrıca bir açık kaynak lisansı seçmemiştir.
