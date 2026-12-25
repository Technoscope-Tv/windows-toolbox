# Technoscope Windows Kokpit · Kullanım kılavuzu {#baslangic}

Windows 10 ve 11 · by Kamil Özgen · Technoscope

Windows'un menülerin arkasında kalan ayar pencerelerini tek tıkla açar. **Onarım** sekmesinde de bozulan Windows dosyalarını düzelten, yer açan araçlar vardır.

- Sekmeler soldadır. Program, en son açık bıraktığınız sekmeyle açılır.
- Ses, Ağ, Ekran ve Sistem sekmelerindeki düğmeler sadece Windows'un kendi penceresini açar, kendileri hiçbir ayarı değiştirmez.
- Onarım düğmeleri (Geri Dönüşüm Kutusu dışında) önce ne yapacağını yazar ve sorar.
- Başlıktaki **?** düğmesi ya da **F1** bu kılavuzu açık olan sekmenin bölümünde açar.

Pencereyi kenarından çekerek büyütebilir ya da ekranı kaplatabilirsiniz; kartlar yana dizilir ve boyut hatırlanır.

## Kurulum {#kurulum}

1. GitHub'daki **Releases** sayfasından son `Technoscope_Windows_Kokpit_vX.Y.zip` dosyasını indirin.
2. Zip'i bir klasöre açın ve exe'ye çift tıklayın. Kurulum gerekmez.
3. Program imzasız olduğu için Windows "bilinmeyen yayıncı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

> Yıldızlar, kendi komutlarınız, dil ve tema `%AppData%\Technoscope\WindowsToolbox.txt` dosyasında saklanır.

## Sık Kullanılan {#fav}

Her düğmenin sağ üst köşesinde bir yıldız vardır. Yıldıza tıklayınca düğme bu sekmede de görünür. Yeniden tıklayınca çıkar.

## Ses {#ses}

| Düğme | Ne açar |
|---|---|
| Hoparlörler | Ses penceresi, varsayılan çıkış cihazı |
| Mikrofonlar | Ses penceresi, varsayılan kayıt cihazı |
| Windows sesleri | Uyarı ve olay sesleri |
| İletişim | Görüşme sırasında diğer sesleri kısma ayarı |
| Ses karıştırıcısı | Program başına ses seviyesi |
| Ses ayarları, Uygulama sesleri | Yeni Ayarlar ekranındaki ses sayfaları |
| Mikrofon ve kamera izinleri | Hangi programların kullanabileceği |

## Ağ ve Cihazlar {#ag}

Ağ bağdaştırıcıları, güvenlik duvarı, Bluetooth, Aygıt Yöneticisi, fare ve oyun kolları.

## Ekran ve Dil {#ekran}

Ekran ayarları, güç planı, tarih ve saat, bölge biçimleri, dil ve klavye.

## Sistem {#sistem}

Görev Yöneticisi, Kaynak İzleyicisi, program kaldırma, sistem özellikleri, açılışta başlayanlar, Windows Update, hizmetler, Görev Zamanlayıcı, Olay Görüntüleyicisi, Disk Yönetimi, sistem bilgisi ve DirectX tanılama.

> **Disk Yönetimi**'nde bölüm silmek diskteki her şeyi siler. Ne yaptığınızdan emin değilseniz bir şey değiştirmeyin.

## Onarım {#onarim}

| Ne zaman | Düğme | Ne çalışır |
|---|---|---|
| Windows garip davranıyorsa | **Windows'u onar** | `DISM /RestoreHealth`, ardından `sfc /scannow` |
| Sadece hızlı tarama | **Dosya taraması** | `sfc /scannow` |
| Disk şüphesi | **Diski kontrol et** | `chkdsk C: /scan` |
| Bazı siteler açılmıyorsa | **İnternet adreslerini yenile** | `ipconfig /flushdns` |
| İnternet hiç yoksa, son çare | **Ağı sıfırla** | `netsh winsock reset` |
| Ses kaybolduysa | **Sesi yeniden başlat** | Windows ses hizmeti |
| Görev çubuğu donduysa | **Masaüstünü yenile** | explorer.exe yeniden başlar |
| Yer açmak için | **Geçici dosyaları sil** | Aşağıya bakın |
| Yer açmak için | **Güncelleme artıklarını sil** | `DISM /StartComponentCleanup` |

- Yönetici izni gereken onarımlar ayrı bir pencerede çalışır. Yüzde bir süre aynı yerde kalabilir. Bitince pencerede **BİTTİ** yazar, bir tuşa basınca kapanır.
- **Yayın ya da kayıt sırasında onarım ve temizlik yapmayın.** "Sesi yeniden başlat" bütün programların sesini keser.
- **Ağı sıfırla** bilgisayarı yeniden başlatınca geçerli olur. VPN ya da güvenlik programının yeniden kurulması gerekebilir.

### Geçici dosyaları sil

- Önce silinebilecek boyutu gösterir, onaylarsanız siler. Silinenler Geri Dönüşüm Kutusu'na gitmez.
- Sadece `%LocalAppData%\Temp` klasörüne bakar.
- Son 24 saatte oluşan ya da değişen dosyalar ve o an kullanılan dosyalar kalır.
- **İndirilenler klasörüne, belgelere, tarayıcı geçmişine ve şifrelere dokunmaz.**

## Sağ Tık Menüsü {#klasor}

Üstte **Eklediklerim**, **Görünenler** ve **Yeni listesi** düğmeleri bu sekmenin üç bölümüdür.

Sık açtığınız klasörleri, dosyaları ve programları masaüstünün sağ tık menüsüne koyar.

1. **Klasör ekle** ya da **Dosya / program ekle**'ye basıp seçin.
2. Masaüstünde boş bir yere sağ tıklayın: ekledikleriniz iki çizgi arasında görünür.

- Kartın köşesindeki resim simgesiyle ayrı bir ikon verin: Windows simgeleri ya da kendi PNG, JPG, ICO, EXE dosyanız.
- Menü Windows'un kayıt defterine yazılır; program kapalıyken de çalışır.
- Windows 11'de **Diğer seçenekleri göster** altındadır; **Shift + sağ tık** ile doğrudan açılır.
- Çöp kutusu simgesi yalnız menüden çıkarır, hiçbir şeyi silmez.
- En fazla 16 öğe eklenir.

Kartın sağ altındaki **oklar** girdiyi menüde yukarı ya da aşağı taşır.

## Sağ Tık Menüsü: Görünenler {#gizle}

Programların masaüstü sağ tık menüsüne eklediği girdileri listeler. Karta tıklayınca gizlenir, yeniden tıklayınca geri gelir.

- Üstte **Görünenler**, altta soluk çizilen **Gizliler** durur. Gizlediğiniz girdi aşağıya iner.
- Liste yalnız masaüstü menüsünde gerçekten satırı olan girdileri ve sizin gizlediklerinizi gösterir.
- Sağdaki **ön izleme**, masaüstünde sağ tıklayınca çıkacak menüyü yaklaşık olarak gösterir; bir şeyi gizleyince ya da ekleyince hemen değişir.
- Hiçbir program silinmez; yalnız sizin kullanıcınız için gizlenir.
- **Eklenti** türü girdiler (ekran kartı, arşiv programı gibi) için **Masaüstünü yenile**'ye basın. Bunlar dosyaların sağ tık menüsünden de kalkar.
- Görünüm, Sırala, Yenile, Yapıştır gibi Windows'un kendi satırları kaldırılamaz.

## Sağ Tık Menüsü: Yeni listesi {#yeni}

Masaüstünde sağ tık, **Yeni** altında çıkan türler. Karta tıklayınca gizlenir ve alttaki **Gizliler** bölümüne iner; yeniden tıklayınca geri gelir. Sağdaki ön izleme **Yeni** alt menüsünü gösterir. Çoğu satır için Windows yönetici izni sorar. Menü hemen değişmezse **Masaüstünü yenile**'ye basın. **Klasör** ve **Kısayol** kaldırılamaz. **Tür ekle** ile kendi türünüzü koyarsınız: uzantıyı yazın; isterseniz bir şablon dosya seçin, yeni dosya onun kopyası olur. Eklediklerinizi kartın çöp kutusu siler. Kalem düğmesiyle menüde görünecek adı kendiniz verirsiniz (klasör ve dosya kartlarında da). Bu ad, Dosya Gezgini'nin "Tür" sütununda da görünür.

## Kendi komutlarınız {#kendi}

**Sık Kullanılan** sekmesinde **Komut ekle**'ye basın, bir ad ve komut yazın. Komut, Win + R penceresine yazdığınızın aynısıdır: bir program (`notepad`), bir dosya ya da klasör yolu, bir web adresi olabilir. Çöp kutusu simgesi komutu listeden siler, programın kendisine dokunmaz.

## Dil ve tema {#ayarlar}

- **Dil:** başlıktaki listeden Türkçe, English ya da Deutsch.
- **Tema:** başlıktaki ☾ / ☀ düğmesi koyu ve açık tema arasında geçiş yapar. İlk açılışta Windows'un temasına uyulur.

## Güncelleme {#guncelleme}

Program açılışta internetten yeni sürüm olup olmadığına bir kez bakar. İnternet yoksa hiçbir şey göstermez.

- Yeni sürüm varsa başlıkta sarı bir bağlantı çıkar: **Yeni sürüm vX.Y hazır · Güncelle**.
- Bağlantıya basınca program onay ister. **Evet** derseniz yeni sürümü indirir, aynı klasöre koyar, açar ve eski exe'yi siler.
- Program kendiliğinden hiçbir şey kurmaz. Ayarlarınız korunur.
- Üstteki **Güncellemeleri denetle** düğmesi istediğiniz an bakar ve sonucu söyler.
- Soldaki **Masaüstüne kısayol** düğmesi programın kısayolunu oluşturur; güncellemeden sonra kısayol yeni sürüme kendiliğinden geçer.

## İletişim {#iletisim}

Soru ve öneriler için programdaki **İletişim** bağlantısı ya da info@technoscopetv.com. Yeni sürümler: [github.com/Technoscope-Tv/windows-toolbox](https://github.com/Technoscope-Tv/windows-toolbox). Videolar: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
