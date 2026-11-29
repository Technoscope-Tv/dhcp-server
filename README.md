# Technoscope DHCP Sunucusu

**Dante ve ses ağları için DHCP sunucusu** · *DHCP server for Dante and audio networks* · *DHCP-Server für Dante- und Audionetze*

by **Kamil Özgen · Technoscope**

🇹🇷 [Türkçe](#türkçe) · 🇬🇧 [English](#english) · 🇩🇪 [Deutsch](#deutsch)

---

## Türkçe

Windows bilgisayarınızı küçük bir DHCP sunucusuna çevirir: seçtiğiniz ağ kartından bağlı cihazlara (Dante cihazları, mikserler, bilgisayarlar) otomatik IP dağıtır. Router olmayan izole ağlar için yapıldı.

### Özellikler
- **4 ağ, aynı anda:** Control, Dante Primary, Dante Secondary ve adını sizin koyduğunuz bir sekme (örneğin AES67). Her biri kendi ağ kartında çalışır.
- **Hazır ayarlar:** 172.21.10/20/30/40.x, /24, gateway .1, aralık .100–.199. Hepsi değiştirilebilir.
- **Kira süresi:** 1 saat, 12 saat, 1 gün, 7 gün ya da süresiz
- **Adres alan cihazlar listesi:** IP, cihaz adı, üretici (Audinate, Yamaha, Shure…), MAC. Excel'e aktarılabilir.
- **Güvenlik kilitleri:** Ağda başka bir DHCP sunucusu varsa başlamaz, çalışırken fark ederse kendini durdurur. Statik IP'li cihazların adreslerini dağıtmaz. Program kapanınca durur.
- **Kullanım kılavuzu:** programda **?** ya da **F1** (internetsiz) · [Türkçe](kilavuz/tr.md) · [English](kilavuz/en.md) · [Deutsch](kilavuz/de.md)
- **Türkçe, English, Deutsch** · koyu / açık tema
- **DNS Sunucusu ile birlikte:** adres alan cihazların isimleri [Technoscope DNS Sunucusu](https://github.com/Technoscope-Tv/dns-sunucusu)'na kendiliğinden eklenir (`kamera5.yayin`); istenirse cihazlara DNS sunucusu ve alan adı da dağıtılır

> **Önemli:** Şirket ağında ya da modem/router bulunan bir ağda kullanmayın. Program bu durumda zaten çalışmayı reddeder.

### İndirme ve kullanım
1. [**Releases**](https://github.com/Technoscope-Tv/dhcp-sunucusu/releases/latest) sayfasından son sürümün zip dosyasını indirin, açın, exe'ye çift tıklayın.
2. Yönetici izni ister; **Evet**'e tıklayın.
3. Sekmeyi seçin, ağ kartını seçin, **Başlat**'a basın.

Kurulum gerekmez. Windows 10 ve 11'de çalışır. Program imzasız olduğu için Windows "bilinmeyen yayıncı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

---

## English

Turns your Windows PC into a small DHCP server that hands out IP addresses to devices on the selected network card (Dante devices, mixers, computers). Made for isolated networks without a router.

### Features
- **4 networks at once:** Control, Dante Primary, Dante Secondary and a tab you name yourself (e.g. AES67), each on its own network card
- **Presets:** 172.21.10/20/30/40.x, /24, gateway .1, range .100–.199, all editable
- **Lease time:** 1 hour, 12 hours, 1 day, 7 days or unlimited
- **Device list:** IP, device name, manufacturer, MAC; export to Excel
- **Safety locks:** won't start if another DHCP server exists and stops itself if one appears; skips addresses used by static devices; stops when the program closes
- **User manual:** **?** or **F1** in the program (offline) · [English](kilavuz/en.md)
- **Türkçe, English, Deutsch** · dark / light theme
- **Works with DNS Server:** names of devices that get an address are added to [Technoscope DNS Server](https://github.com/Technoscope-Tv/dns-sunucusu) automatically; optionally hands out the DNS server and domain too

> **Important:** Do not use it on a company network or a network with a modem/router. The program refuses to run there anyway.

Download the zip from [**Releases**](https://github.com/Technoscope-Tv/dhcp-sunucusu/releases/latest), unzip, run the exe and click **Yes** for administrator rights. No installation needed. Windows 10/11.

---

## Deutsch

Macht Ihren Windows-PC zu einem kleinen DHCP-Server, der Geräten an der gewählten Netzwerkkarte (Dante-Geräte, Mischpulte, Computer) automatisch IP-Adressen vergibt. Für isolierte Netze ohne Router.

### Funktionen
- **4 Netze gleichzeitig:** Control, Dante Primary, Dante Secondary und ein selbst benannter Tab (z. B. AES67), jeweils auf eigener Netzwerkkarte
- **Voreinstellungen:** 172.21.10/20/30/40.x, /24, Gateway .1, Bereich .100–.199, alles änderbar
- **Lease-Dauer:** 1 Stunde, 12 Stunden, 1 Tag, 7 Tage oder unbegrenzt
- **Geräteliste:** IP, Gerätename, Hersteller, MAC; Excel-Export
- **Sicherheitssperren:** startet nicht, wenn es schon einen DHCP-Server gibt, und stoppt sich selbst, wenn einer auftaucht; überspringt Adressen statischer Geräte; stoppt beim Schließen
- **Handbuch:** **?** oder **F1** im Programm (offline) · [Deutsch](kilavuz/de.md)
- **Türkçe, English, Deutsch** · dunkles / helles Design
- **Zusammen mit dem DNS-Server:** Namen der Geräte mit vergebener Adresse erscheinen automatisch im [Technoscope DNS-Server](https://github.com/Technoscope-Tv/dns-sunucusu); auf Wunsch werden auch DNS-Server und Domäne verteilt

> **Wichtig:** Nicht im Firmennetz oder in einem Netz mit Modem/Router verwenden. Das Programm verweigert dort ohnehin den Start.

Zip unter [**Releases**](https://github.com/Technoscope-Tv/dhcp-sunucusu/releases/latest) herunterladen, entpacken, exe starten und Administratorrechte mit **Ja** bestätigen. Keine Installation nötig. Windows 10/11.

---

Kaynak kodu zip içinde ve bu sayfada · *Source code in the zip and on this page* · *Quellcode im Zip und auf dieser Seite*

Üretici listesi: IEEE OUI kaydı, [Wireshark](https://www.wireshark.org/)'ın `manuf` dosyası üzerinden.

© 2026 Kamil Özgen · Technoscope — [MIT License](LICENSE)
