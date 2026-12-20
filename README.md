# TuranBrowser

Windows 10 ve 11 (x64) için, Microsoft Edge WebView2 tabanlı masaüstü tarayıcısı. Sekmeleri çalışma alanlarına ayırabilir, iki sayfayı yan yana açabilir ve RAM kullanımını tarayıcıdan izleyebilirsiniz.

**Güncel kararlı sürüm: v2.2.1**

[Windows x64 kurulumunu indir (.exe)](https://github.com/AlperenKALAYCI/TuranBrowser/releases/download/v2.2.1/TURAN_Coin_2.2.1_Setup_x64.exe) · [Taşınabilir paketi indir (.zip)](https://github.com/AlperenKALAYCI/TuranBrowser/releases/download/v2.2.1/TURAN_Coin_2.2.1_Windows_x64.zip) · [Tüm sürümler ve önizlemeler](https://github.com/AlperenKALAYCI/TuranBrowser/releases)

## v2.2.1’de neler var?

- **Sekmeler ve çalışma alanları:** Dikey sekmeler, sekme grupları, bölünmüş ekran ve oturum kurtarma.
- **Okuma ve gezinme:** Okuma modu, sayfa karartma, F11 ile tam ekran, yer imleri, geçmiş ve indirme yöneticisi.
- **Kısayollar ve görünüm:** Komut paleti, QR kod oluşturma, ekran görüntüsü, fare hareketleri, temalar ve arayüz ölçeği. İngilizce arayüz çevirisi henüz tamamlanmadı.
- **Bellek yönetimi:** RAM paneli, sekme uyutma ve **Bellekten çıkar** seçeneği. Bellekten çıkarılan bir sayfada kaydedilmemiş form verileri kaybolabilir.
- **Bağlantı araçları:** Vekil sunucu ayarları, bağlantı göstergesi ve IPv4/IPv6 karşılaştırması. Bunlar VPN değildir ve DNS veya WebRTC sızıntı testi yapmaz.
- **Coin paneli:** Fiyat ve açık adres bakiyesi gibi salt okunur sorgular. Canlı WalletConnect eşleştirmesi kararlı sürümde kapalıdır.

## Kurulum ve güncelleme

**Gereksinimler:** Windows 10/11 x64, [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) ve [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).

| Paket | Ne yapmalıyım? |
| --- | --- |
| **Kurulum (.exe)** | Kurulum dosyasını çalıştırın ve sihirbazı izleyin. Varsayılan kullanıcı bazlı kurulum yönetici yetkisi gerektirmez. |
| **Taşınabilir (.zip)** | Arşivin tamamını bir klasöre çıkarın ve `Turan.exe` dosyasını açın. Güncelleme için yeni ZIP’i elle indirip ayıklayın. |
| **Mevcut kurulum** | **Üç nokta → Güncellemeleri kontrol et**. İndirme ve kurulum için onay istenir. Güncelleyici kararlı sürümleri alır; önizlemeleri almaz. |

Kararlı sürümden yükseltme sırasında mevcut profil, yer imleri, geçmiş ve parola kasası korunur. Ayrı önizleme profilleri otomatik olarak birleştirilmez. Güncelleme menüsü olmayan eski sürümlerde güncel `.exe` paketini elle çalıştırabilirsiniz.

**İndirmeyi doğrulama:** Paketler dijital olarak imzalanmadığı için Windows uyarı gösterebilir. Yalnızca resmî [kararlı sürüm sayfasından](https://github.com/AlperenKALAYCI/TuranBrowser/releases/latest) indirin. PowerShell’de `Get-FileHash .\TURAN_Coin_2.2.1_Setup_x64.exe -Algorithm SHA256` çıktısını **Assets** altındaki ilgili `.sha256` dosyasıyla karşılaştırın. SHA-256 dosya bütünlüğünü kontrol eder; dijital imza yerine geçmez.

## Veriler ve geri bildirim

- Kararlı profil `%LOCALAPPDATA%\TuranCoin\Browser` altında saklanır. Yer imleri ve geçmiş, parola kasasından ayrı ve şifresiz saklanır. Parola kasası bağımsız bir güvenlik denetiminden geçmedi; unutulan ana parola kurtarılamaz.
- Hata bildirirken [Issues](https://github.com/AlperenKALAYCI/TuranBrowser/issues) bölümüne sürüm numarasını, Windows sürümünü ve hatanın nasıl oluştuğunu yazın. Profil dosyası, tarama geçmişi, şifre veya özel anahtar paylaşmayın.
- Kurulum için **Assets** bölümündeki EXE veya ZIP’i kullanın. GitHub’ın otomatik **Source code** arşivleri v2.2.1 kurulum paketinin derleme kaynakları değildir. Üçüncü taraf bileşenleri için [bildirim dosyasına](./THIRD-PARTY-NOTICES.txt) bakın.

## English quick start

TuranBrowser is a WebView2-based browser for Windows 10 and 11 x64. The [latest stable release](https://github.com/AlperenKALAYCI/TuranBrowser/releases/latest) includes vertical tabs, tab groups, workspaces, split view, reading mode and per-tab memory controls. English UI translation is not complete yet.

Download the Windows installer or extract the entire portable ZIP and run `Turan.exe`. Both packages require .NET Framework 4.8 and the WebView2 Evergreen Runtime. In an installed copy, use **three-dot menu → Check for updates**. Portable builds must be refreshed manually. The packages are unsigned; SHA-256 files are available under **Assets**.
