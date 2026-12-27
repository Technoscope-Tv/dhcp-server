# Technoscope DHCP Server · Kullanım kılavuzu {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Ana ekran](https://technoscopetv.com/assets/img/dhcp-acik.webp)

## Ne işe yarar? {#ne}

Bu program Windows bilgisayarı **DHCP sunucusuna** çevirir: ağa bağlanan Dante cihazları, ses masaları, kameralar ve bilgisayarlar adreslerini kendiliğinden alır. Router'ı olmayan yayın ve ses ağları için yapıldı. Dört ayrı ağı aynı anda, her birini kendi ağ kartında çalıştırabilir.

Program açıkken çalışır, kapatınca durur. Kurulum gerekmez.

> **Önemli:** Şirket ağında ya da modem/router bulunan bir ağda kullanmayın. Program bu ağlarda zaten başlamayı reddeder (bkz. [Güvenlik kilitleri](#kilitler)).

## Hızlı başlangıç {#hizli}

1. Zip'i indirin, açın, exe'ye çift tıklayın. Yönetici izni sorulursa **Evet** deyin.
2. Bir sekme seçin (ör. **Dante Primary**).
3. **Ağ kartı** listesinden o ağa bağlı kartı seçin.
4. Ayarları kontrol edin ya da **Varsayılan ayarlar**'a basın.
5. **Başlat**'a basın. Kartın adresi ayarlarla uyuşmuyorsa program karta sabit adres vermeyi önerir; **Evet** deyin.

Cihazlar adres istedikçe **Adres alan cihazlar** listesinde görünür.

> Windows "bilinmeyen yayıncı" uyarısı verirse: **Ek bilgi → Yine de çalıştır**.

## Sekmeler {#sekmeler}

Her sekme ayrı bir DHCP sunucusudur ve ayrı bir ağ kartında çalışır. Hazır ayarlar:

| Sekme | Ağ |
|---|---|
| Control | 172.21.10.x |
| Dante Primary | 172.21.20.x |
| Dante Secondary | 172.21.30.x |
| Genel | 172.21.40.x (adını **Sekme adı** alanından değiştirebilirsiniz, ör. AES67) |

Aynı kart iki sekmede kullanılamaz. Dili ya da temayı değiştirmek için önce bütün sunucuları durdurun.

## Ayarlar {#ayarlar-alanlar}

| Alan | Açıklama |
|---|---|
| Ağ kartı | Sunucunun çalışacağı kart. **Yenile** listeyi tazeler. |
| Bu bilgisayarın adresi | Kartın sabit adresi, ör. `172.21.20.2`. Dağıtılacak aralığın dışında olmalı. |
| Varsayılan ayarlar | Sekmenin hazır değerlerini geri yükler. |
| Dağıtılacak aralık | Cihazlara verilecek adresler, ör. `.100` – `.199`. |
| Subnet mask | Genelde `255.255.255.0` (/24). |
| Gateway ver | İşaretliyse cihazlara gateway adresi de verilir (ör. `.1`). Gateway aralığın dışında olmalı ve bu bilgisayarın adresi olamaz. |
| DNS sunucusu ver | İşaretliyse cihazlara DNS sunucusu adresi (seçenek 6) ve **Alan adı** (seçenek 15, ör. `yayin`) verilir. Adres boşsa bu bilgisayarın adresi kullanılır; [DNS Server](https://github.com/Technoscope-Tv/dns-server) aynı bilgisayarda çalışıyorsa böyle bırakın. |
| Kira süresi | 1 saat, 12 saat, 1 gün, 7 gün ya da süresiz. Sahada **1 gün** ya da **süresiz** uygundur. |

**Başlat**'a basınca kartın adresi ayarlarla uyuşmuyorsa program karta bu adresi sabit olarak verir (gateway yazılmaz). Kartın eski ayarı silinir; sorulduğunda onaylarsınız.

## Adres alan cihazlar {#liste}

Listede IP adresi, cihaz adı, üretici (Audinate, Yamaha, Shure…), MAC adresi ve kira bitişi görünür.

- Cihaz adı, cihazın DHCP isteğinde bildirdiği addır; yoksa program birkaç saniye sonra mDNS / NetBIOS ile bulmaya çalışır.
- **Excel'e aktar** listeyi renkli, filtreli bir `.xlsx` dosyasına kaydeder.
- Aynı cihaz yeniden bağlandığında aynı adresi alır.

## Güvenlik kilitleri {#kilitler}

- **Kart zaten DHCP'den adres almışsa** başlamaz: o ağda başka bir DHCP sunucusu var demektir.
- **Başlamadan önce 3 saniye ağı dinler;** başka bir DHCP sunucusu cevap verirse başlamaz.
- **Çalışırken** başka bir DHCP sunucusu fark ederse kendini durdurur ve uyarır.
- **Statik IP'li cihazların** adreslerini dağıtmaz; adresi ARP ile yoklar, doluysa atlar.
- Program kapanınca sunucular durur.

## DNS Server ile birlikte {#dns}

Adres alan cihazların listesi `C:\ProgramData\Technoscope\DhcpKiralar.txt` dosyasında paylaşılır. Aynı bilgisayarda [Technoscope DNS Server](https://github.com/Technoscope-Tv/dns-server) (v1.1+) çalışıyorsa bu cihazlar DNS'e isimleriyle kendiliğinden eklenir, ör. `cam-studio-b.yayin`. Sunucu durunca liste temizlenir.

> **DNS sunucusu ver** kutusunu işaretleyin: cihazlar DNS sunucusunu ve alan adını DHCP'den alır, isimler elle ayar yapmadan çalışır.


## Güncelleme {#guncelleme}

Program açılışta internetten yeni sürüm olup olmadığına bir kez bakar. İnternet yoksa hiçbir şey göstermez.

- Yeni sürüm varsa başlıkta "by Kamil Özgen · Technoscope" yazısının yerinde sarı bir bağlantı çıkar: **Yeni sürüm vX.Y hazır · Güncelle**.
- Bağlantıya basınca program onay ister. **Evet** derseniz yeni sürümü indirir, aynı klasöre koyar, yeni sürümü açar ve eski exe'yi siler.
- Program kendiliğinden hiçbir şey kurmaz. Siz basmadıkça bir şey değişmez.
- DHCP sunucusu çalışıyorsa önce durdurun.
- Ayarlarınız korunur.
- Program yazılamayan bir klasördeyse sürüm sayfası tarayıcıda açılır; yeni zip'i oradan indirin.
- Sağ üstteki **Güncellemeleri denetle** bağlantısı istediğiniz an yeni sürüme bakar.
- Alttaki **Masaüstüne kısayol oluştur** düğmesi masaüstüne **DHCP** adlı kısayol koyar. Program güncellenince kısayol da yeni sürüme geçer.
- **Çarpıya basınca kapanmasın, saatin yanında çalışsın** kutusu işaretliyse pencereyi çarpıyla kapatınca program saatin yanında çalışmaya devam eder. Simgeye tıklayınca pencere gelir, sağ tıkta **Çıkış** vardır.
- Program ikinci kez açılmaz; açık olan pencere öne gelir.
- **Windows ile başlat** işaretliyse program Windows oturumu açılınca başlar (izin sorusu çıkmaz). **Windows açılışında saatin yanında başlasın** da işaretliyse pencere açılmadan saatin yanında bekler. DHCP dağıtımı kendiliğinden başlamaz; **Başlat**a siz basarsınız.

## Sorun giderme {#sorunlar}

**"67 numaralı port kullanımda"**
Windows Mobil Erişim Noktası, Internet Bağlantı Paylaşımı ya da başka bir DHCP programı açık olabilir. Kapatıp yeniden deneyin.

**"Bu ağda zaten bir DHCP sunucusu var"**
Ağda router ya da başka bir DHCP sunucusu var. Bu programa gerek yoktur; çakışma olmasın diye başlatılmaz.

**Cihaz adres almıyor**
Kablo ve kartı kontrol edin; cihazın DHCP'ye ayarlı olduğundan emin olun. Programı yönetici olarak çalıştırın (güvenlik duvarı kuralı). Dante cihazları DHCP bulamazsa 169.254 adresine düşer; sunucu başladıktan sonra cihazı yeniden başlatın.

**Kartın adresi ayarlanamadı**
Programı yönetici olarak çalıştırın. Kartı Windows ayarlarından kontrol edin ya da [IP Setup](https://github.com/Technoscope-Tv/ip-setup) ile elle sabit adres verin.

## Ayar dosyası {#ayarlar}

Sekmelerin ayarları, dil ve tema `%AppData%\Technoscope\DhcpSunucu.txt` dosyasında saklanır.

## İletişim {#iletisim}

Soru ve öneriler için programdaki **İletişim** bağlantısı ya da info@technoscopetv.com. Yeni sürümler: [github.com/Technoscope-Tv/dhcp-server](https://github.com/Technoscope-Tv/dhcp-server). Videolar: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
