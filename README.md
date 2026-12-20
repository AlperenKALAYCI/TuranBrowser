# Turan Browser

[English quick start](#english-quick-start) · [Sürüm geçmişi](#sürüm-geçmişi) · [Sorun bildir](https://github.com/AlperenKALAYCI/TuranBrowser/issues)

**Turan Browser**, Windows 10/11 x64 için Microsoft Edge WebView2 tabanlı bir masaüstü tarayıcısıdır. Sekmeleri çalışma alanlarına ayırabilir, iki sayfayı yan yana açabilir ve RAM kullanımını tarayıcıdan izleyebilirsiniz.

**Güncel kararlı sürüm: [v2.4.2](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v2.4.2)**

[Windows kurulum EXE’si](https://github.com/AlperenKALAYCI/TuranBrowser/releases/download/v2.4.2/TURAN_Coin_2.4.2_Setup_x64.exe) · [Taşınabilir ZIP](https://github.com/AlperenKALAYCI/TuranBrowser/releases/download/v2.4.2/TURAN_Coin_2.4.2_Windows_x64.zip) · [Tüm yayımlar](https://github.com/AlperenKALAYCI/TuranBrowser/releases)

## Kararlı sürümde öne çıkanlar

| Alan | Kullanım |
| --- | --- |
| Sekmeler ve çalışma alanları | Dikey sekmeler, gruplar, bölünmüş ekran ve oturum kurtarma. |
| Gezinme ve okuma | Favoriler, geçmiş, indirme yöneticisi, okuma modu ve F11 tam ekran. |
| Bellek | RAM paneli, sekme uyutma ve **Bellekten çıkar**. Bellekten çıkarılan sayfalarda kaydedilmemiş formlar kaybolabilir. |
| Reklam ve izleyiciler | Yerleşik filtreler ve ayrı uBlock Origin Lite eklentisi. **Ctrl+Shift+D → uBlock Origin Lite → Kur**. Değişiklikten sonra sayfayı yenileyin. Tüm sitelerde, özellikle video platformlarında her reklamın engellenmesi garanti edilmez. |
| Bağlantı | Vekil sunucu ayarları ve IPv4/IPv6 karşılaştırması. VPN değildir; DNS veya WebRTC sızıntı kontrolü yapmaz. |
| TURAN Asistan ve Coin | Asistan isteğe bağlıdır; uzaktaki sağlayıcıya yalnızca onayladığınız metni gönderin. Coin paneli salt okunur sorgular içindir; canlı WalletConnect eşleştirmesi kararlı pakette kapalıdır. |

## Kurulum ve güncelleme

- **Gereksinimler:** Windows 10/11 x64, [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) ve [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).
- **EXE:** Release sayfasında **Assets** bölümündeki Windows kurucusunu açın. Tarihsel dosya adındaki `TURAN_Coin` ibaresi normaldir.
- **ZIP:** Arşivin tamamını ayrı bir klasöre çıkarın ve `Turan.exe` dosyasını açın. Taşınabilir sürümü yeni ZIP ile elle güncelleyin.
- **Kurulu kararlı sürüm:** Üç nokta → **Güncellemeleri kontrol et**. Önizlemeler kararlı kanaldan dağıtılmaz. Sürüm değiştirmeden önce profil yedeği alın; ayrı önizleme profilleri otomatik birleşmez.
- **Dosya doğrulaması:** Kararlı paket kod imzası taşımaz; Windows uyarı gösterebilir. Paketleri resmî Releases sayfasından alın ve PowerShell `Get-FileHash -Algorithm SHA256 <dosya>` çıktısını Assets altındaki ilgili özetle karşılaştırın. Özet, yayıncı imzasının yerine geçmez. GitHub’ın otomatik **Source code** arşivleri kurulum paketi değildir.

## Sürüm geçmişi

Önizlemeler deneme içindir; günlük kullanım için kararlı paketi tercih edin. Özellikler kendi sürümüne aittir.

| Sürüm (eskiden yeniye) | Öne çıkan değişiklik |
| --- | --- |
| [1.0.0 arşivi](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/archive-1.0.0) | İlk dağıtım: sekmeler, favoriler, geçmiş ve yerel parola kasası. |
| [1.1.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v1.1.0) · [1.1.1](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v1.1.1) · [1.1.2](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v1.1.2) | Windows kurulumu, profil korumalı kaldırma ve doğrulamalı güncelleme kontrolü. |
| [1.2.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v1.2.0) | Tam ekran, varsayılan tarayıcı, bağlantı yönlendirme ve profil kurtarma. |
| [1.3.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-1.3.0) · [1.4.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-1.4.0) · [1.5.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-1.5.0) · [1.6.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-1.6.0) önizlemeleri | Adres çubuğu ve sekmeler, seçili veri aktarımı ve yedek, filtreler ve izinler, TURAN Asistan. |
| [2.0.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v2.0.0) | Tarayıcı ve asistan özellikleri ile salt okunur Coin paneli. |
| [2.1.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.1.0) · [2.2.0](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.2.0) önizlemeleri | Vekil sunucu ve IP kontrolü, çalışma alanları, bölünmüş ekran, okuma ve arayüz araçları. |
| [2.2.1](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v2.2.1) | RAM ve sekme belleği, hassas alanların ekran görüntüsü koruması. |
| [2.3.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.3.0) | Yerleşik reklam/izleyici filtreleri, site istisnaları ve yerel eklenti mağazası. |
| [2.4.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.4.0) | Oturum geri yükleme, sekme sınırları ve ihtiyaca göre yükleme. |
| [2.4.1 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.4.1) | Turan Browser markası ve sekme site simgeleri. |
| [2.4.2 kararlı](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v2.4.2) | uBlock Origin Lite ve kararlı kurulumun yükseltme doğrulaması. |
| [2.4.2 pencere önizlemesi](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.4.2-windows) | Ayrı normal ve gizli pencereler. Bu paket 2.4.2 kararlı ile aynı değil. |
| [2.5.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.5.0) | Gizlilik Merkezi, izin tercihleri ve erişilebilirlik iyileştirmeleri. |
| [2.6.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.6.0) | Site izinleri, kamera/mikrofon göstergeleri ve tek seferlik kararlar. |
| [2.8.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.8.0) | Geri bildirim önizlemesi, yerel başvuru taslakları ve güncelleme incelemesi. |
| [2.8.1 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.8.1) | Kişisel/iş profili, şifreli gezinme verileri ve seçili temizleme. |
| [2.9.0 önizleme](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/preview-2.9.0) | Hizmetler ve Paylaşım paneli, OpenAI gönderim başına onay ve salt okunur Coin. |
| 3.0.0 · 3.0.1 (henüz yayımlanmadı) | 3.0.0: GPC tercihi ve yayın kontrolleri. 3.0.1: hızlı ilk sayfa/sekme hazırlığı ve **Turan Browser.exe** işlem adı; Microsoft WebView2 alt işlemleri kendi adını korur. |

## Gizlilik ve destek

- Kararlı 2.4.2’de tarama geçmişi ve yer imleri parola kasasından ayrı tutulur; şifreli gezinme verileri farklı bir önizleme sürümüne aittir.
- Sorun bildirirken sürüm, Windows sürümü ve tekrarlama adımlarını paylaşın. Parola, API anahtarı, özel anahtar, gezinme geçmişi veya profil yedeği eklemeyin.
- [Üçüncü taraf bildirimleri](THIRD-PARTY-NOTICES.txt).

## English quick start

Turan Browser is a WebView2-based browser for Windows 10/11 x64. The [current stable release, v2.4.2](https://github.com/AlperenKALAYCI/TuranBrowser/releases/tag/v2.4.2), includes workspaces, split view, per-tab memory tools, built-in filtering and uBlock Origin Lite as an optional extension. English UI translation is not complete. Install from the EXE, or extract the entire ZIP and run `Turan.exe`. Both require .NET Framework 4.8 and WebView2 Evergreen Runtime. Use **three-dot menu → Check for updates** for installed stable builds; update portable builds manually. Packages are unsigned; SHA-256 files check integrity, not publisher identity. Preview builds are not distributed through the stable update channel. Versions 3.0.0 and 3.0.1 are not yet publicly available.
