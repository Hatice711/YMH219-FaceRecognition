using OpenCvSharp;

namespace FaceRecognition
{
    // Kameradan kare (frame) okuyan sınıf
    public class CameraService : IDisposable
    {
        private VideoCapture? capture;

        public bool IsRunning => capture != null && capture.IsOpened();

        public void Start(int cameraIndex = 0)
        {
            if (IsRunning)
                return;

            capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW);   // DSHOW: Windows'ta hızlı açılır

            if (!capture.IsOpened())
            {
                capture.Dispose();
                capture = null;
                throw new InvalidOperationException(
                    "Kamera açılamadı. Kameranın bağlı olduğundan, kapağının açık olduğundan " +
                    "ve başka bir programın kamerayı kullanmadığından emin olun.");
            }
        }

        // Kameradan yeni bir kare okur; okunamazsa null döner
        public Mat? ReadFrame()
        {
            if (capture == null)
                return null;

            Mat frame = new Mat();
            if (!capture.Read(frame) || frame.Empty())
            {
                frame.Dispose();
                return null;
            }

            return frame;
        }

        public void Stop()
        {
            capture?.Release();
            capture?.Dispose();
            capture = null;
        }

        public void Dispose()
        {
            Stop();
        }
    }
}