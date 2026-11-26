# YMH219 - OpenCV ile Yüz Algılama ve Tanıma

Nesne Tabanlı Programlama (YMH 219) dersi kapsamında C#, Windows Forms ve OpenCV (OpenCvSharp) ile geliştirilmiş bir yüz algılama ve tanıma uygulamasıdır. Kameradan veya seçilen bir resimden alınan görüntüdeki yüzler dikdörtgenle işaretlenir; kullanıcının topladığı yerel örneklerle eğitilen model, yüzün hangi etikete ait olduğunu güven skoruyla birlikte tahmin eder.

## Geliştirici
- **Ad Soyad:** Hatice Kırmızıgül
- **Öğrenci No:** 250541102

## Kullanılan Teknolojiler
- C#
- .NET 10 (Windows Forms)
- **NuGet paketleri:**
  - [OpenCvSharp4.Windows](https://www.nuget.org/packages/OpenCvSharp4.Windows) — OpenCV'nin .NET sarmalayıcısı ve Windows çalışma zamanı dosyaları
  - [OpenCvSharp4.Extensions](https://www.nuget.org/packages/OpenCvSharp4.Extensions) — OpenCV görüntülerini `Bitmap`'e çevirmek için
- **Yüz algılama:** OpenCV Haar Cascade (`haarcascade_frontalface_default.xml`)
- **Yüz tanıma:** LBPH (Local Binary Patterns Histograms) yüz tanıyıcı
- Visual Studio

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   `git clone https://github.com/Hatice711/YMH219-FaceRecognition.git`
2. `FaceRecognition.slnx` dosyasını Visual Studio ile açın. NuGet paketleri ilk derlemede otomatik olarak geri yüklenir.
3. **F5** tuşuna basarak projeyi çalıştırın. Yüz algılama modeli (`Models/haarcascade_frontalface_default.xml`) derleme sırasında programın yanına otomatik kopyalanır.
4. Kamera kullanımı için Windows Ayarları > Gizlilik ve güvenlik > **Kamera** bölümünde masaüstü uygulamalarına izin verilmiş olmalıdır.

> Gereksinim: Windows işletim sistemi, .NET 10 SDK ve (kamera ile kullanım için) bir web kamerası.

## Kullanım
1. **Kamerayı Başlat** veya **Görüntü Seç...** ile bir görüntü kaynağı seçin. Algılanan yüzler yeşil dikdörtgenle işaretlenir.
2. **Örnek Toplama:** bir etiket yazın (ör. `Hatice`) ve kameraya bakarken **Yüz Örneği Ekle** düğmesine birkaç kez basın (her etiket için 10-15 örnek önerilir). En az iki farklı etiket için örnek toplayın.
3. **Modeli Eğit** düğmesine basın.
4. Kameradaki her yüzün üzerinde tahmin edilen etiket ve güven skoru gösterilir; sağ panelde ayrıntılı tahmin bilgisi yer alır.

## Özellikler
- Kamera görüntüsünün canlı gösterimi (**Kamera Başlat / Durdur**)
- Bilgisayardan resim seçme (**Görüntü Seç**)
- Görüntüdeki **tüm yüzlerin** dikdörtgenle işaretlenmesi ve yüz sayısının gösterilmesi
- Uygulama içinden etiketli yüz örneği toplama (basit veri ekleme ekranı)
- LBPH ile model eğitimi; program açılışında daha önce toplanan örneklerle otomatik eğitim
- Her yüz için tahmin edilen **etiket** ve **güven skoru** (uzaklık değeri ile birlikte)
- Benzerliği düşük yüzlerin **"Bilinmiyor"** olarak işaretlenmesi

**Hata Yönetimi**
- Kamera açılamadığında veya bağlantı koptuğunda anlaşılır hata mesajı
- Yüz algılama model dosyası bulunamadığında / okunamadığında uyarı (uygulama kapanmadan çalışmaya devam eder)
- Okunamayan resim dosyalarında uyarı
- Etiketsiz, yüzsüz veya birden fazla yüz içeren görüntüden örnek eklenmeye çalışıldığında uyarı
- İki etiketten az örnekle eğitim yapılmaya çalışıldığında uyarı
- Türkçe karakter içeren dosya yollarında (ör. *Masaüstü*) sorunsuz çalışma

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `CameraService` | `VideoCapture` ile kamerayı açma, kare okuma ve kapatma |
| `FaceDetector` | Haar Cascade modeli ile görüntüdeki yüzlerin konumlarını bulma |
| `FaceDataset` | Etiketli yüz örneklerini klasörlerde saklama ve eğitim için yükleme |
| `FaceRecognizerService` | Yüzü hazırlama (kırpma, gri ton, 200x200, histogram eşitleme), LBPH eğitimi ve tahmin |
| `Form1` | Arayüz, olaylar, yüzlerin ve etiketlerin çizimi |

## Nasıl Çalışır?
1. **Algılama:** Görüntü gri tona çevrilir ve Haar Cascade ile farklı ölçeklerde taranarak yüz bölgeleri bulunur.
2. **Hazırlama:** Her yüz kırpılır, gri tona çevrilir, 200x200 piksele getirilir ve ışık farkları dengelenir.
3. **Tanıma:** LBPH, yüzü küçük bölgelere ayırıp her bölgedeki yerel desenlerin histogramını çıkarır. Yeni yüzün histogramı eğitim örnekleriyle karşılaştırılır; en yakın etiket seçilir. Uzaklık değeri `100 - uzaklık` formülüyle 0-100 arası güven skoruna çevrilir; uzaklık 80'in üzerindeyse yüz "Bilinmiyor" kabul edilir.

## Ekran Görüntüleri
### 1. Etiket: "Hatice"
![Hatice etiketiyle tanıma](FaceRecognition/screenshots/tanima_1.png)

### 2. Etiket: "Hatice Kulaklıklı"
![Hatice Kulaklıklı etiketiyle tanıma](FaceRecognition/screenshots/tanima_2.png)

## Kapsam ve Gizlilik
- Uygulama yalnızca ders kapsamında, **yerel ve gönüllü** örneklerle (öğrencinin kendi yüzünün farklı görünümleri) kullanılmıştır.
- Toplanan yüz örnekleri programın çalıştığı klasördeki `dataset` klasöründe yerel olarak saklanır ve `.gitignore` kapsamında olduğu için **depoya yüklenmez**.
- Uygulama görüntüleri hiçbir yere göndermez; tüm işlemler bilgisayarda yapılır.

## Bilinen Sınırlamalar / Geliştirme Notları
- Haar Cascade yalnızca **önden** bakan yüzleri iyi algılar; yan profil, düşük ışık veya kısmen kapalı yüzlerde algılama zayıflayabilir.
- LBPH, az sayıda örnekle çalışan basit bir yöntemdir; aynı kişinin birbirine çok benzeyen görünümleri (ör. kulaklıklı / kulaklıksız) arasındaki ayrımda doğruluk sınırlıdır. Daha fazla ve çeşitli örnek doğruluğu artırır.
- Güven skoru LBPH uzaklık değerinden türetilmiş yaklaşık bir değerdir, olasılık değildir.
- Daha yüksek doğruluk için derin öğrenme tabanlı modeller (ör. OpenCV DNN ile yüz gömme modelleri) kullanılabilir.
