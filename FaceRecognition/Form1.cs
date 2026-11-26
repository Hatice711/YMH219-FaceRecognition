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
        private FaceDetector? detector;   // model dosyası yoksa null kalır

        // Arayüz bileşenleri
        private readonly PictureBox picture = new PictureBox();
        private readonly Button btnStartCamera = new Button();
        private readonly Button btnStopCamera = new Button();
        private readonly Button btnOpenImage = new Button();
        private readonly Label lblStatus = new Label();
        private readonly Label lblFaces = new Label();

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            InitDetector();

            frameTimer.Interval = 40;   // ~25 kare/saniye
            frameTimer.Tick += FrameTimer_Tick;
            FormClosing += Form1_FormClosing;

            UpdateUi();
        }

        // ---------------- Arayüz ----------------

        private void BuildUi()
        {
            Text = "Yüz Algılama ve Tanıma - YMH219";
            ClientSize = new Size(1000, 640);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10);

            // Görüntünün gösterildiği alan
            picture.Dock = DockStyle.Fill;
            picture.SizeMode = PictureBoxSizeMode.Zoom;
            picture.BackColor = Color.FromArgb(30, 30, 30);

            // Sağdaki kontrol paneli
            FlowLayoutPanel side = new FlowLayoutPanel();
            side.Dock = DockStyle.Right;
            side.Width = 300;
            side.FlowDirection = FlowDirection.TopDown;
            side.WrapContents = false;
            side.AutoScroll = true;
            side.Padding = new Padding(10);

            SetupButton(btnStartCamera, "📷 Kamerayı Başlat", BtnStartCamera_Click);
            SetupButton(btnStopCamera, "⏹ Kamerayı Durdur", BtnStopCamera_Click);
            SetupButton(btnOpenImage, "🖼 Görüntü Seç...", BtnOpenImage_Click);

            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblStatus.Margin = new Padding(3, 10, 3, 3);

            lblFaces.AutoSize = true;
            lblFaces.Margin = new Padding(3, 6, 3, 3);

            side.Controls.AddRange(new Control[]
            {
                CreateHeader("Görüntü Kaynağı"),
                btnStartCamera, btnStopCamera, btnOpenImage,
                lblStatus, lblFaces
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
                Margin = new Padding(3, 8, 3, 6)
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

            lblStatus.Text = running ? "● Kamera açık" : "● Kamera kapalı";
            lblStatus.ForeColor = running ? Color.ForestGreen : Color.Crimson;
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

        // ---------------- Yüzleri işaretleyip gösterme ----------------

        private void ShowWithFaces(Mat image)
        {
            Rect[] faces = detector?.DetectFaces(image) ?? Array.Empty<Rect>();

            // OpenCV görüntüsünü Windows Forms'un anlayacağı Bitmap'e çevir
            Bitmap bitmap = image.ToBitmap();

            // Her yüzün etrafına yeşil dikdörtgen çiz
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Pen pen = new Pen(Color.LimeGreen, 3))
            {
                foreach (Rect face in faces)
                    g.DrawRectangle(pen, face.X, face.Y, face.Width, face.Height);
            }

            // Eski görüntüyü bellekten temizleyip yenisini göster
            Image? old = picture.Image;
            picture.Image = bitmap;
            old?.Dispose();

            lblFaces.Text = detector == null
                ? "Yüz algılama devre dışı (model yok)"
                : $"Algılanan yüz sayısı: {faces.Length}";
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            frameTimer.Stop();
            camera.Dispose();     // kamerayı serbest bırak
            detector?.Dispose();
            picture.Image?.Dispose();
        }
    }
}