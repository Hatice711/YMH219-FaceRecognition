using OpenCvSharp.Extensions;
// OpenCV ve Windows Forms'ta aynı adlı sınıflar olduğu için sadece gerekenleri kısa adla alıyoruz
using Mat = OpenCvSharp.Mat;
using Rect = OpenCvSharp.Rect;
using Cv2 = OpenCvSharp.Cv2;

namespace FaceRecognition
{
    public partial class Form1 : Form
    {
        private readonly CameraService camera = new CameraService();
        private readonly System.Windows.Forms.Timer frameTimer = new System.Windows.Forms.Timer();
        private readonly FaceDataset dataset = new FaceDataset(Path.Combine(AppContext.BaseDirectory, "dataset"));
        private readonly FaceRecognizerService recognizer = new FaceRecognizerService();
        private FaceDetector? detector;   // model dosyası yoksa null kalır

        // Ekrandaki son görüntü ve içindeki yüzler (örnek eklemek için saklanır)
        private Mat? lastImage;
        private Rect[] lastFaces = Array.Empty<Rect>();

        // Arayüz bileşenleri
        private readonly PictureBox picture = new PictureBox();
        private readonly Button btnStartCamera = new Button();
        private readonly Button btnStopCamera = new Button();
        private readonly Button btnOpenImage = new Button();
        private readonly Label lblStatus = new Label();
        private readonly Label lblFaces = new Label();
        private readonly TextBox txtLabel = new TextBox();
        private readonly Button btnAddSample = new Button();
        private readonly Button btnTrain = new Button();
        private readonly Label lblSamples = new Label();
        private readonly Label lblModel = new Label();
        private readonly Label lblResult = new Label();

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            InitDetector();
            TryAutoTrain();

            frameTimer.Interval = 40;   // ~25 kare/saniye
            frameTimer.Tick += FrameTimer_Tick;
            FormClosing += Form1_FormClosing;

            UpdateUi();
            UpdateSampleInfo();
        }

        // ---------------- Arayüz ----------------

        private void BuildUi()
        {
            Text = "Yüz Algılama ve Tanıma - YMH219";
            ClientSize = new Size(1050, 680);
            MinimumSize = new Size(950, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10);

            // Görüntünün gösterildiği alan
            picture.Dock = DockStyle.Fill;
            picture.SizeMode = PictureBoxSizeMode.Zoom;
            picture.BackColor = Color.FromArgb(30, 30, 30);

            // Sağdaki kontrol paneli
            FlowLayoutPanel side = new FlowLayoutPanel();
            side.Dock = DockStyle.Right;
            side.Width = 310;
            side.FlowDirection = FlowDirection.TopDown;
            side.WrapContents = false;
            side.AutoScroll = true;
            side.Padding = new Padding(10);

            SetupButton(btnStartCamera, "📷 Kamerayı Başlat", BtnStartCamera_Click);
            SetupButton(btnStopCamera, "⏹ Kamerayı Durdur", BtnStopCamera_Click);
            SetupButton(btnOpenImage, "🖼 Görüntü Seç...", BtnOpenImage_Click);
            SetupButton(btnAddSample, "➕ Yüz Örneği Ekle", BtnAddSample_Click);
            SetupButton(btnTrain, "🧠 Modeli Eğit", BtnTrain_Click);

            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblStatus.Margin = new Padding(3, 8, 3, 3);

            lblFaces.AutoSize = true;

            txtLabel.Width = 260;
            txtLabel.MaxLength = 30;
            txtLabel.PlaceholderText = "ör. Hatice";

            lblSamples.AutoSize = true;
            lblSamples.MaximumSize = new Size(270, 0);
            lblSamples.ForeColor = Color.DimGray;

            lblModel.AutoSize = true;
            lblModel.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            lblResult.AutoSize = true;
            lblResult.MaximumSize = new Size(270, 0);
            lblResult.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblResult.Margin = new Padding(3, 6, 3, 3);

            side.Controls.AddRange(new Control[]
            {
                CreateHeader("Görüntü Kaynağı"),
                btnStartCamera, btnStopCamera, btnOpenImage, lblStatus, lblFaces,

                CreateHeader("Örnek Toplama"),
                new Label { Text = "Etiket (isim):", AutoSize = true },
                txtLabel, btnAddSample, lblSamples,

                CreateHeader("Tanıma"),
                btnTrain, lblModel, lblResult
            });

            Controls.Add(picture);
            Controls.Add(side);
            picture.BringToFront();   // Fill olan kontrol en son yerleşsin
        }

        private static Label CreateHeader(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.SteelBlue,
                Margin = new Padding(3, 14, 3, 6)
            };
        }

        private static void SetupButton(Button button, string text, EventHandler onClick)
        {
            button.Text = text;
            button.Width = 260;
            button.Height = 38;
            button.Click += onClick;
        }

        private void UpdateUi()
        {
            bool running = camera.IsRunning;

            btnStartCamera.Enabled = !running;
            btnStopCamera.Enabled = running;
            btnAddSample.Enabled = detector != null;

            lblStatus.Text = running ? "● Kamera açık" : "● Kamera kapalı";
            lblStatus.ForeColor = running ? Color.ForestGreen : Color.Crimson;

            lblModel.Text = recognizer.IsTrained
                ? $"Model eğitildi ✔ ({recognizer.LabelCount} etiket, {recognizer.SampleCount} örnek)"
                : "Model henüz eğitilmedi";
            lblModel.ForeColor = recognizer.IsTrained ? Color.ForestGreen : Color.DarkOrange;
        }

        private void UpdateSampleInfo()
        {
            Dictionary<string, int> counts = dataset.GetSampleCounts();

            lblSamples.Text = counts.Count == 0
                ? "Henüz örnek yok. Her etiket için 10-15 örnek önerilir."
                : string.Join("\n", counts.Select(c => $"• {c.Key}: {c.Value} örnek"));
        }

        // ---------------- Başlangıç ----------------

        private void InitDetector()
        {
            string modelPath = Path.Combine(AppContext.BaseDirectory, "Models", "haarcascade_frontalface_default.xml");

            try
            {
                detector = new FaceDetector(modelPath);
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidOperationException || ex is OpenCvSharp.OpenCVException)
            {
                detector = null;
                MessageBox.Show(
                    "Yüz algılama modeli yüklenemedi. Görüntü gösterilecek ancak yüz algılama yapılamayacak.\n\n" + ex.Message,
                    "Model dosyası hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Daha önce toplanmış örnek varsa program açılırken modeli sessizce eğit
        private void TryAutoTrain()
        {
            if (dataset.GetSampleCounts().Count(c => c.Value > 0) < 2)
                return;

            try
            {
                recognizer.Train(dataset);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is OpenCvSharp.OpenCVException)
            {
                // otomatik eğitim olmadıysa kullanıcı "Modeli Eğit" ile tekrar deneyebilir
            }
        }

        // ---------------- Kamera ----------------

        private void BtnStartCamera_Click(object? sender, EventArgs e)
        {
            try
            {
                camera.Start();
                frameTimer.Start();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            UpdateUi();
        }

        private void BtnStopCamera_Click(object? sender, EventArgs e)
        {
            StopCamera();
        }

        private void StopCamera()
        {
            frameTimer.Stop();
            camera.Stop();
            UpdateUi();
        }

        // Her tik'te kameradan bir kare al, yüzleri bul ve göster
        private void FrameTimer_Tick(object? sender, EventArgs e)
        {
            using Mat? frame = camera.ReadFrame();

            if (frame == null)
            {
                StopCamera();
                MessageBox.Show("Kameradan görüntü alınamıyor. Kamera bağlantısı kesilmiş olabilir.",
                    "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ShowWithFaces(frame);
        }

        // ---------------- Resim dosyası ----------------

        private void BtnOpenImage_Click(object? sender, EventArgs e)
        {
            if (camera.IsRunning)
                StopCamera();

            using OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Görüntü Seç";
            dialog.Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                // ImDecode: dosya yolunda Türkçe karakter (ör. "Masaüstü") olsa da çalışır
                byte[] bytes = File.ReadAllBytes(dialog.FileName);
                using Mat image = Cv2.ImDecode(bytes, OpenCvSharp.ImreadModes.Color);

                if (image.Empty())
                {
                    MessageBox.Show("Seçilen dosya bir görüntü olarak okunamadı.", "Hata",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                ShowWithFaces(image);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya açılamadı:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------------- Örnek toplama ve eğitim ----------------

        private void BtnAddSample_Click(object? sender, EventArgs e)
        {
            string label = txtLabel.Text.Trim();

            if (label.Length == 0)
            {
                MessageBox.Show("Önce bir etiket (isim) yazın.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtLabel.Focus();
                return;
            }

            if (lastImage == null)
            {
                MessageBox.Show("Önce kamerayı başlatın veya bir görüntü seçin.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (lastFaces.Length != 1)
            {
                string message = lastFaces.Length == 0
                    ? "Görüntüde yüz bulunamadı. Kameraya düz bakın."
                    : "Örnek eklerken görüntüde yalnızca bir yüz olmalı.";
                MessageBox.Show(message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using Mat face = FaceRecognizerService.PrepareFace(lastImage, lastFaces[0]);
                dataset.AddSample(label, face);
                UpdateSampleInfo();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Örnek kaydedilemedi:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTrain_Click(object? sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                recognizer.Train(dataset);
                MessageBox.Show(
                    $"Model eğitildi.\n{recognizer.LabelCount} etiket, {recognizer.SampleCount} örnek kullanıldı.",
                    "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is OpenCvSharp.OpenCVException)
            {
                MessageBox.Show("Model eğitilemedi:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            UpdateUi();
        }

        // ---------------- Yüzleri işaretleyip gösterme ----------------

        private void ShowWithFaces(Mat image)
        {
            Rect[] faces = detector?.DetectFaces(image) ?? Array.Empty<Rect>();

            // Örnek ekleme için son görüntüyü ve yüzleri sakla
            lastImage?.Dispose();
            lastImage = image.Clone();
            lastFaces = faces;

            // OpenCV görüntüsünü Windows Forms'un anlayacağı Bitmap'e çevir
            Bitmap bitmap = image.ToBitmap();
            string resultText = "";

            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = new Font("Segoe UI", 16, FontStyle.Bold))
            {
                foreach (Rect face in faces)
                {
                    Color color = Color.LimeGreen;
                    string? caption = null;

                    // Model eğitildiyse yüzü tanımaya çalış
                    if (recognizer.IsTrained)
                    {
                        using Mat prepared = FaceRecognizerService.PrepareFace(image, face);
                        var (label, distance, confidence) = recognizer.Predict(prepared);

                        caption = $"{label} (%{confidence})";
                        color = label == "Bilinmiyor" ? Color.Orange : Color.LimeGreen;

                        if (resultText.Length == 0)
                            resultText = $"Tahmin: {label}\nGüven skoru: %{confidence}  (uzaklık: {distance:0.0})";
                    }

                    using Pen pen = new Pen(color, 3);
                    g.DrawRectangle(pen, face.X, face.Y, face.Width, face.Height);

                    if (caption != null)
                    {
                        // Yazının arkasına okunaklı olsun diye koyu bir kutu çiz
                        SizeF textSize = g.MeasureString(caption, font);
                        float textY = Math.Max(0, face.Y - textSize.Height - 4);
                        using SolidBrush background = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
                        using SolidBrush textBrush = new SolidBrush(color);
                        g.FillRectangle(background, face.X, textY, textSize.Width, textSize.Height);
                        g.DrawString(caption, font, textBrush, face.X, textY);
                    }
                }
            }

            // Eski görüntüyü bellekten temizleyip yenisini göster
            Image? old = picture.Image;
            picture.Image = bitmap;
            old?.Dispose();

            lblFaces.Text = detector == null
                ? "Yüz algılama devre dışı (model yok)"
                : $"Algılanan yüz sayısı: {faces.Length}";

            lblResult.Text = recognizer.IsTrained
                ? (resultText.Length > 0 ? resultText : "Tahmin: yüz yok")
                : "";
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            frameTimer.Stop();
            camera.Dispose();     // kamerayı serbest bırak
            detector?.Dispose();
            recognizer.Dispose();
            lastImage?.Dispose();
            picture.Image?.Dispose();
        }
    }
}