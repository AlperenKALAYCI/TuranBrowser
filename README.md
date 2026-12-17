<p align="center"><img src="src/Turan.png" width="108" height="108" alt="TURAN Coin"></p>

# TuranBrowser

Windows x64 için Türkçe, sekmeli bir masaüstü tarayıcısı. C# ve WPF arayüzü ilk web adresi açıldığında Microsoft Edge WebView2 motorunu başlatır.

## 1.2.0 yenilikleri

- F11 ve video tam ekranı.
- Açılır pencereler ve Windows varsayılan tarayıcı kaydı.
- İzinli dış uygulama bağlantıları için kullanıcı onayı.
- Profil yedeği ve beklenmedik kapanıştan sonra sekme kurtarma.

## Kullanım

**Kurulum ile (önerilen)**

1. GitHub'da **Releases** bölümüne gir ve `TURAN_Coin_X.Y.Z_Setup_x64.exe` dosyasını indir.
2. Çalıştır. Varsayılan olarak yönetici yetkisi gerekmeden kullanıcı bazlı kurulur. Başlat menüsü kısayolu eklenir, masaüstü kısayolu isteğe bağlıdır.
3. Yeni sürümün kurulumunu eskisinin üstüne çalıştırman yeterli. Açık uygulama otomatik kapatılır. Kaldırırken profil verileri (yer imleri, geçmiş, parola kasası) varsayılan olarak korunur, silme sorulur.

Sessiz kurulum için: `TURAN_Coin_1.2.0_Setup_x64.exe /VERYSILENT /NORESTART` (tüm kullanıcılar için `/ALLUSERS`, yönetici gerekir).

**Taşınabilir (ZIP)**

1. Windows x64 ZIP dosyasını indir.
2. Tüm arşivi aynı klasöre çıkar. Üç DLL dosyasını uygulamayla birlikte tut.
3. `Turan.exe` dosyasını çalıştır. Önceki sürüm açıksa önce kapat.

Kurulum sihirbazı .NET Framework 4.8 yoksa durur, WebView2 Runtime yoksa indirme sayfasını açmayı önerir. Her iki paket de kod imzası taşımadığı için Windows SmartScreen uyarı gösterebilir; `.sha256` dosyasıyla doğrulayabilirsin.

Windows 10 veya 11 x64, [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) ve güncel [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) gerekir. TURAN uygulaması kod imzası taşımıyor.

## Güncellemeler

1.1.1 ve daha eski sürümlerden geçiş için 1.2.0 kurulumunu bir kez elle çalıştır.
1.1.2 ve sonrası, açılıştan kısa süre sonra ve uygulama açıkken düzenli olarak
GitHub'daki kararlı sürümleri kontrol eder. Elle kontrol: **Üç nokta → Güncellemeleri kontrol et**.
Kurulu sürüm güncellemeyi onayla indirir, SHA-256 bütünlük kontrolü yapar ve ikinci
onayla normal Windows kurulumunu açar. Taşınabilir sürümde resmi GitHub sürüm
sayfası açılır; ZIP'i kullanıcı yeniler. Taslaklar ve ön sürümler alınmaz.

## Temel özellikler

- Sekmelerle bütünleşik küçültme, büyütme, geri yükleme ve kapatma düğmeleri. Boş üst şeritten pencereyi taşıyabilirsin.
- Koyu üç nokta menüsü, yer imleri, geçmiş, indirmeler ve parola kasası.
- Varsayılan Google araması. **Ayarlar ve gizlilik → Arama motoru** bölümünden DuckDuckGo veya Bing seçilebilir. 1.0 profilindeki DuckDuckGo ayarı güncellemede bir kez Google'a geçer. Bing seçimi korunur.
- Arka plan sekmelerini uyutma ve isteğe bağlı oturum geri yükleme.
- Alt şeritte **TURAN** değeri, ana uygulamanın ve erişilebilen WebView2 işlemlerinin çalışma kümeleri toplamını gösterir. Paylaşılan sayfalar birden fazla sayılabilir. **Sistem RAM** çubuğu tüm bilgisayarın fiziksel bellek doluluğunu gösterir. Örnekleme aralığı üç saniyedir. Simge durumunda ölçüm durur.

[Kullanım kılavuzu](src/KULLANIM.txt) · [Sürüm geçmişi](CHANGELOG.md) · [Üçüncü taraf bileşenleri](THIRD-PARTY-NOTICES.txt)

## Yerel veriler

Profil dizini `%LOCALAPPDATA%\TuranCoin\Browser`. Favoriler ve gezinme geçmişi şifresiz profil dosyasında saklanır. Uygulama form verilerini otomatik toplamaz. Kasa kayıtları elle eklenir. Kasa ve yedekler için farklı parolalar kullanabilirsin. Unutulan ana parola kurtarılamaz.

Kasa bağımsız güvenlik denetiminden geçmedi. Gerçek hesap bilgilerini, profil klasörünü, özel anahtarları ya da yedek dosyalarını Git'e veya hata raporlarına ekleme.

## Dağıtım

Bu depoda üçüncü taraf bileşenlerinin şartları [bildirim dosyasında](THIRD-PARTY-NOTICES.txt) belirtilir. Proje sahibi kaynak kodu için ayrıca bir açık kaynak lisansı seçmemiştir.
