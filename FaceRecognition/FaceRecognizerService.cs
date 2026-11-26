using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition
{
    // LBPH algoritmasıyla yüz tanıma: eğitim ve tahmin
    public class FaceRecognizerService : IDisposable
    {
        public const int FaceSize = 200;                // tüm yüzler 200x200 piksele getirilir
        public const double UnknownThreshold = 80;      // bu mesafenin üstü "Bilinmiyor" sayılır

        private LBPHFaceRecognizer? recognizer;
        private Dictionary<int, string> labelNames = new Dictionary<int, string>();

        public bool IsTrained => recognizer != null;
        public int LabelCount => labelNames.Count;
        public int SampleCount { get; private set; }

        // Görüntüden yüz bölgesini kırpar, griye çevirir, boyutlandırır (eğitim ve tahmin için aynı işlem)
        public static Mat PrepareFace(Mat image, Rect face)
        {
            Rect safeRect = face.Intersect(new Rect(0, 0, image.Width, image.Height));   // görüntü dışına taşmasın
            using Mat region = new Mat(image, safeRect);

            Mat gray = new Mat();
            if (region.Channels() == 1)
                region.CopyTo(gray);
            else
                Cv2.CvtColor(region, gray, ColorConversionCodes.BGR2GRAY);

            Cv2.Resize(gray, gray, new OpenCvSharp.Size(FaceSize, FaceSize));
            Cv2.EqualizeHist(gray, gray);
            return gray;
        }

        // Veri kümesindeki örneklerle modeli eğitir
        public void Train(FaceDataset dataset)
        {
            var (images, labels, names) = dataset.LoadAll();

            try
            {
                if (names.Count < 2)
                    throw new InvalidOperationException(
                        "Eğitim için en az iki farklı etikete ait yüz örneği gerekli.");

                recognizer?.Dispose();
                recognizer = LBPHFaceRecognizer.Create();
                recognizer.Train(images, labels);

                labelNames = names;
                SampleCount = images.Count;
            }
            finally
            {
                foreach (Mat image in images)
                    image.Dispose();   // belleği temizle
            }
        }

        // Hazırlanmış yüz için etiket, uzaklık ve güven yüzdesi döndürür
        public (string Label, double Distance, int Confidence) Predict(Mat preparedFace)
        {
            if (recognizer == null)
                throw new InvalidOperationException("Model henüz eğitilmedi.");

            recognizer.Predict(preparedFace, out int labelId, out double distance);

            // LBPH'de "distance" küçüldükçe benzerlik artar; bunu 0-100 arası güven skoruna çeviriyoruz
            int confidence = (int)Math.Clamp(100 - distance, 0, 100);

            string label = distance > UnknownThreshold || !labelNames.ContainsKey(labelId)
                ? "Bilinmiyor"
                : labelNames[labelId];

            return (label, distance, confidence);
        }

        public void Dispose()
        {
            recognizer?.Dispose();
        }
    }
}