using OpenCvSharp;

namespace FaceRecognition
{
    // Görüntüdeki yüzlerin yerini bulan sınıf (OpenCV Haar Cascade)
    public class FaceDetector : IDisposable
    {
        private readonly CascadeClassifier classifier;

        public FaceDetector(string modelPath)
        {
            // Model dosyası yoksa anlaşılır bir hata fırlat
            if (!File.Exists(modelPath))
                throw new FileNotFoundException("Yüz algılama model dosyası bulunamadı.", modelPath);

            classifier = new CascadeClassifier(modelPath);

            if (classifier.Empty())
                throw new InvalidOperationException("Yüz algılama model dosyası okunamadı: " + modelPath);
        }

        // Görüntüdeki tüm yüzlerin dikdörtgenlerini döndürür
        public Rect[] DetectFaces(Mat image)
        {
            using Mat gray = new Mat();

            if (image.Channels() == 1)
                image.CopyTo(gray);
            else
                Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);   // algılama gri görüntüde yapılır

            Cv2.EqualizeHist(gray, gray);   // ışık farklarını dengele

            return classifier.DetectMultiScale(
                gray,
                scaleFactor: 1.1,     // her adımda görüntüyü %10 küçülterek farklı boyutlarda yüz ara
                minNeighbors: 5,      // yanlış algılamaları azaltmak için en az 5 komşu eşleşme iste
                minSize: new OpenCvSharp.Size(80, 80));   // 80x80 pikselden küçük yüzleri yok say
        }

        public void Dispose()
        {
            classifier.Dispose();
        }
    }
}