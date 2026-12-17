# Sürüm geçmişi

## 1.2.0 · 17 Aralık 2026

- Video tam ekranı ve F11.
- Açılır pencereler `window.opener` bağlantısını korur (Google ile giriş gibi akışlar).
- Komut satırından URL, açık pencereye iletme ve varsayılan tarayıcı kaydı.
- `mailto`, `tel`, Zoom, Teams, WhatsApp ve Telegram bağlantıları onayla açılır.
- Bozuk profil yedekten geri yüklenir; beklenmedik kapanışta sekmeler geri açılabilir.
- Site içi gezinmeler geçmişe yazılır.
- Kurulu sürüm için 1.1.2 sürümünden gelen doğrulamalı güncelleme korunur; otomatik kontrol ayarlardan kapatılabilir.

## 1.1.2 · 15 Aralık 2026

- Açılışta ve tarayıcı açıkken düzenli GitHub sürüm kontrolü; menüden elle kontrol.
- Kurulu sürümde onaylı indirme, SHA-256 denetimi ve normal kurulum sihirbazına geçiş.
- Taşınabilir sürüm için resmi sürüm sayfasına yönlendirme.

## 1.1.1 · 15 Aralık 2026

- Windows kurulum testinde, kaldırma sonrasında uygulama dosyaları ve kayıt girdileri ayrı ayrı doğrulanır.
- Kullanıcının eklediği dosyalar ve profil verileri sessiz kaldırmada korunur.

## 1.1.0 · 15 Aralık 2026

- Pencere denetimleri sekme şeridine taşındı. Ayarlar ve kasa pencerelerine koyu başlık eklendi.
- Üç nokta menüsü, sekme listesi ve sekme sağ tık menüsü yenilendi.
- Varsayılan arama motoru Google oldu. 1.0 profilinde DuckDuckGo varsayılanı ve elle seçilmiş DuckDuckGo ayırt edilemediğinden ikisi de bir kez Google'a geçer. Bing korunur. Sonraki tercihler kaydedilir.
- Durum çubuğuna TURAN ve WebView2 çalışma kümesi toplamı ile sistem RAM doluluğu eklendi.
- Windows paketi derlendikten sonra doğrudan arşivden test ediliyor. GitHub Actions, sürüm etiketiyle ZIP ve SHA-256 yayımlayacak şekilde yapılandırıldı.
- Inno Setup ile Türkçe kurulum sihirbazı eklendi (`TURAN_Coin_X.Y.Z_Setup_x64.exe`): yönetici gerektirmeden kullanıcı bazlı kurulum, Başlat menüsü ve isteğe bağlı masaüstü kısayolu, eski sürümün üstüne güncelleme, .NET Framework 4.8 ve WebView2 denetimi, kaldırırken profil verisini silme sorusu. Derleme betiği kurulumu sessizce kurup sınar ve kaldırır. Release işi kurulum exe'sini ZIP ile birlikte yayımlar. `release.ps1` etiket ve yayın adımlarını tek komuta indirir.

## 1.0.0 · 15 Aralık 2026

İlk sürümde çoklu sekme, tasarruf modu, favoriler, geçmiş, indirmeler, manuel parola kasası ve şifreli yedekler sunuldu.
