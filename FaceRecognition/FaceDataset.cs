using OpenCvSharp;

namespace FaceRecognition
{
    // Yüz örneklerini etiket klasörlerinde saklayan veri kümesi
    // Yapı:  dataset/Hatice/20261126_164501_123.png
    public class FaceDataset
    {
        public string RootFolder { get; }

        public FaceDataset(string rootFolder)
        {
            RootFolder = rootFolder;
            Directory.CreateDirectory(RootFolder);   // klasör yoksa oluştur
        }

        // Hazırlanmış (kırpılmış, gri) yüz örneğini etiketin klasörüne kaydeder
        public void AddSample(string label, Mat preparedFace)
        {
            string folder = Path.Combine(RootFolder, ToFolderName(label));
            Directory.CreateDirectory(folder);

            string filePath = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");

            // ImEncode + WriteAllBytes: Türkçe karakterli yollarda da çalışır
            Cv2.ImEncode(".png", preparedFace, out byte[] bytes);
            File.WriteAllBytes(filePath, bytes);
        }

        // Her etiketin kaç örneği olduğunu döndürür
        public Dictionary<string, int> GetSampleCounts()
        {
            return Directory.GetDirectories(RootFolder)
                .OrderBy(d => d)
                .ToDictionary(d => Path.GetFileName(d), d => Directory.GetFiles(d, "*.png").Length);
        }

        // Tüm örnekleri, etiket numaralarını ve numara -> isim eşleşmesini yükler
        public (List<Mat> Images, List<int> Labels, Dictionary<int, string> Names) LoadAll()
        {
            List<Mat> images = new List<Mat>();
            List<int> labels = new List<int>();
            Dictionary<int, string> names = new Dictionary<int, string>();
            int nextId = 0;

            foreach (string folder in Directory.GetDirectories(RootFolder).OrderBy(d => d))
            {
                int loaded = 0;

                foreach (string file in Directory.GetFiles(folder, "*.png"))
                {
                    Mat image = Cv2.ImDecode(File.ReadAllBytes(file), ImreadModes.Grayscale);
                    if (image.Empty())
                    {
                        image.Dispose();   // bozuk dosyayı atla
                        continue;
                    }

                    Cv2.Resize(image, image, new OpenCvSharp.Size(FaceRecognizerService.FaceSize, FaceRecognizerService.FaceSize));
                    images.Add(image);
                    labels.Add(nextId);
                    loaded++;
                }

                if (loaded > 0)
                {
                    names[nextId] = Path.GetFileName(folder);
                    nextId++;
                }
            }

            return (images, labels, names);
        }

        // Etiketi klasör adı olarak kullanılabilir hale getirir (geçersiz karakterleri temizler)
        private static string ToFolderName(string label)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                label = label.Replace(c, '_');

            return label.Trim();
        }
    }
}