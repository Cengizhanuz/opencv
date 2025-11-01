using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Face;
using Emgu.CV.Util;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FaceRecognitionApp
{
    public partial class Form1 : Form
    {
        private VideoCapture _capture;
        private CascadeClassifier _faceCascade;
        private LBPHFaceRecognizer recognizer;
        private List<string> labelNames = new List<string>();
        private int photoCount = 0;
        private bool _recognizeMode = false;
        private bool _processing = false;

        public Form1()
        {
            InitializeComponent();
            recognizer = new LBPHFaceRecognizer(1, 8, 8, 8, 100);
            lblDurum.Text = "Uygulama başlatılıyor...";
            this.Load += Form1_Load;
        }

        private bool EnsureCascadeLoaded()
        {
            if (_faceCascade != null) return true;
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var cascadePath = Path.Combine(baseDir, "haarcascade_frontalface_default.xml");
                var cascadeAlt2Path = Path.Combine(baseDir, "haarcascade_frontalface_alt2.xml");
                var cascadeVariant1 = Path.Combine(baseDir, "haarcascade_frontalface_default (1).xml");
                if (!File.Exists(cascadePath))
                {
                    // default yoksa varyantı veya alt2'yi deneyelim
                    if (File.Exists(cascadeVariant1)) cascadePath = cascadeVariant1;
                    else if (File.Exists(cascadeAlt2Path)) cascadePath = cascadeAlt2Path;
                    else { lblDurum.Text = "Cascade dosyası yok: " + cascadePath; return false; }
                }
                try
                {
                    var fi = new FileInfo(cascadePath);
                    if (fi.Length < 100 * 1024) // 100KB altı ise muhtemelen bozuk
                    {
                        lblDurum.Text = "Cascade dosyası muhtemelen bozuk (çok küçük): " + fi.Length + " bayt";
                        return false;
                    }
                }
                catch { }
                try { _faceCascade?.Dispose(); } catch { }
                try
                {
                    _faceCascade = new CascadeClassifier(cascadePath);
                    // doğrulama
                    using (var test = new Image<Gray, byte>(16, 16))
                    {
                        _faceCascade.DetectMultiScale(test, 1.1, 3, Size.Empty);
                    }
                    return true;
                }
                catch
                {
                    // İlk deneme başarısız olduysa alternatif dosyaları dene
                    string[] alternatives = new string[] { cascadeVariant1, cascadeAlt2Path };
                    foreach (var alt in alternatives)
                    {
                        try
                        {
                            if (string.IsNullOrEmpty(alt) || !File.Exists(alt)) continue;
                            var fi2 = new FileInfo(alt);
                            if (fi2.Length < 100 * 1024) continue;
                            _faceCascade = new CascadeClassifier(alt);
                            using (var test = new Image<Gray, byte>(16, 16))
                            {
                                _faceCascade.DetectMultiScale(test, 1.1, 3, Size.Empty);
                            }
                            return true;
                        }
                        catch { _faceCascade = null; }
                    }
                    // Temp klasöre kopyalayarak son bir deneme
                    try
                    {
                        var tempPath = Path.Combine(Path.GetTempPath(), Path.GetFileName(cascadePath));
                        try { File.Copy(cascadePath, tempPath, true); } catch { }
                        _faceCascade = new CascadeClassifier(tempPath);
                        using (var test = new Image<Gray, byte>(16, 16))
                        {
                            _faceCascade.DetectMultiScale(test, 1.1, 3, Size.Empty);
                        }
                        return true;
                    }
                    catch { _faceCascade = null; return false; }
                }
            }
            catch { _faceCascade = null; return false; }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var cascadePath = Path.Combine(baseDir, "haarcascade_frontalface_default.xml");
                if (!File.Exists(cascadePath))
                {
                    lblDurum.Text = "Cascade dosyası yok: " + cascadePath;
                }
                else
                {
                    try { _faceCascade?.Dispose(); } catch { }
                    try
                    {
                        // 1) Doğrudan yükleme
                        _faceCascade = new CascadeClassifier(cascadePath);
                        // Yüklemeyi dummy detect ile doğrula
                        try
                        {
                            using (var test = new Image<Gray, byte>(16, 16))
                            {
                                _faceCascade.DetectMultiScale(test, 1.1, 3, Size.Empty);
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception("Cascade doğrulama hatası: " + ex.Message);
                        }
                        lblDurum.Text = "Cascade yüklendi.";
                    }
                    catch (Exception ex1)
                    {
                        // 2) Temp klasörden yükleme denemesi
                        try
                        {
                            var tempPath = Path.Combine(Path.GetTempPath(), "haarcascade_frontalface_default.xml");
                            try { File.Copy(cascadePath, tempPath, true); } catch { }
                            _faceCascade = new CascadeClassifier(tempPath);
                            // Dummy detect ile doğrula
                            try
                            {
                                using (var test = new Image<Gray, byte>(16, 16))
                                {
                                    _faceCascade.DetectMultiScale(test, 1.1, 3, Size.Empty);
                                }
                            }
                            catch (Exception ex)
                            {
                                throw new Exception("Cascade (temp) doğrulama hatası: " + ex.Message);
                            }
                            lblDurum.Text = "Cascade yüklendi (temp).";
                        }
                        catch (Exception ex2)
                        {
                            _faceCascade = null;
                            lblDurum.Text = "Cascade yüklenemedi: " + ex1.Message + " | temp: " + ex2.Message;
                        }
                    }
                }
                PopulateCameras();
                InitCamera();
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Başlatma hatası: " + ex.Message;
            }
        }

        private void PopulateCameras()
        {
            try
            {
                cmbKamera.Items.Clear();
                for (int i = 0; i <= 10; i++)
                {
                    try
                    {
                        bool ok = false;
                        using (var test = new VideoCapture(i))
                        {
                            ok = test != null && test.IsOpened;
                        }
                        if (!ok)
                        {
                            try
                            {
                                using (var testD = new VideoCapture(i, Emgu.CV.VideoCapture.API.DShow))
                                {
                                    ok = testD != null && testD.IsOpened;
                                }
                            }
                            catch (Exception)
                            {
                            }
                        }
                        // MSMF backend kullanılmıyor: mevcut Emgu sürümünde API değeri yok
                        if (ok)
                        {
                            cmbKamera.Items.Add($"Kamera {i}");
                        }
                    }
                    catch (Exception ex)
                    {
                        lblDurum.Text = "Kamera tarama hatası: " + ex.Message;
                    }
                }
                if (cmbKamera.Items.Count > 0) cmbKamera.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Kamera listesi oluşturulamadı: " + ex.Message;
            }
        }

        private void btnYenile_Click(object sender, EventArgs e)
        {
            PopulateCameras();
            if (cmbKamera.Items.Count > 0)
            {
                // Otomatik ilk kamerayı dene
                var text = cmbKamera.SelectedItem.ToString();
                if (text.StartsWith("Kamera "))
                {
                    int index = int.Parse(text.Substring("Kamera ".Length));
                    OpenCamera(index);
                }
            }
            else
            {
                lblDurum.Text = "Kamera bulunamadı. İzinleri/cihazı kontrol edin ve tekrar deneyin.";
            }
        }

        private void btnKamera_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmbKamera.SelectedItem == null)
                {
                    lblDurum.Text = "Kamera bulunamadı. Yenile ve tekrar dene.";
                    return;
                }
                var text = cmbKamera.SelectedItem.ToString();
                if (text.StartsWith("Kamera "))
                {
                    int index = int.Parse(text.Substring("Kamera ".Length));
                    OpenCamera(index);
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Kamera açma hatası: " + ex.Message;
            }
        }

        private void OpenCamera(int index)
        {
            if (_capture != null)
            {
                try { Application.Idle -= ProcessFrame; } catch { }
                try { Application.Idle -= RecognizeFrame; } catch { }
                try { _capture.ImageGrabbed -= Capture_ImageGrabbed; } catch { }
                try { _capture.Stop(); } catch { }
                try { _capture.Dispose(); } catch { }
                _capture = null;
            }
            VideoCapture cap = null;
            try { cap = new VideoCapture(index); } catch (Exception ex) { lblDurum.Text = "Varsayılan backend hata: " + ex.Message; }
            if ((cap == null || !cap.IsOpened))
            {
                try
                {
                    cap?.Dispose();
                    cap = new VideoCapture(index, Emgu.CV.VideoCapture.API.DShow);
                }
                catch (Exception ex)
                {
                    lblDurum.Text = "DShow backend hata: " + ex.Message;
                }
            }
            // MSMF backend kaldırıldı (mevcut paket sürümünde bulunmuyor)
            if (cap != null && cap.IsOpened)
            {
                _capture = cap;
                try
                {
                    // Bazı cihazlarda MJPG akışı daha stabil görüntü verir
                    try { _capture.Set(Emgu.CV.CvEnum.CapProp.FourCC, Emgu.CV.VideoWriter.Fourcc('M','J','P','G')); } catch {}
                    _capture.Set(Emgu.CV.CvEnum.CapProp.FrameWidth, 640);
                    _capture.Set(Emgu.CV.CvEnum.CapProp.FrameHeight, 480);
                    _capture.Set(Emgu.CV.CvEnum.CapProp.Fps, 30);
                }
                catch (Exception ex)
                {
                    lblDurum.Text = "Kamera özellikleri ayarlanamadı: " + ex.Message;
                }

                try
                {
                    var warm = new Mat();
                    for (int w = 0; w < 20; w++)
                    {
                        _capture.Read(warm);
                        System.Threading.Thread.Sleep(30);
                    }
                    warm.Dispose();
                }
                catch { }

                try { _capture.ImageGrabbed -= Capture_ImageGrabbed; } catch { }
                _capture.ImageGrabbed += Capture_ImageGrabbed;
                try { _capture.Start(); } catch { }
                lblDurum.Text = $"Kamera başlatıldı (index {index}).";
            }
            else
            {
                cap?.Dispose();
                lblDurum.Text = "Seçilen kamera açılamadı.";
            }
        }

        private bool TryReadFrame(Mat mat)
        {
            // 1) Read
            try
            {
                if (_capture.Read(mat) && !mat.IsEmpty) return true;
            }
            catch { }
            // 2) Grab/Retrieve
            try
            {
                if (_capture.Grab())
                {
                    if (_capture.Retrieve(mat) && !mat.IsEmpty) return true;
                }
            }
            catch { }
            // 3) QueryFrame
            try
            {
                using (var q = _capture.QueryFrame())
                {
                    if (q != null && !q.IsEmpty)
                    {
                        q.CopyTo(mat);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void InitCamera()
        {
            if (_capture != null)
            {
                try { Application.Idle -= ProcessFrame; } catch { }
                try { Application.Idle -= RecognizeFrame; } catch { }
                try { _capture.ImageGrabbed -= Capture_ImageGrabbed; } catch { }
                try { _capture.Stop(); } catch { }
                try { _capture.Dispose(); } catch { }
                _capture = null;
            }

            for (int i = 0; i <= 10; i++)
            {
                try
                {
                    VideoCapture cap = null;
                    try { cap = new VideoCapture(i); } catch (Exception ex) { lblDurum.Text = "Varsayılan backend hata: " + ex.Message; }
                    if ((cap == null || !cap.IsOpened))
                    {
                        try
                        {
                            cap?.Dispose();
                            cap = new VideoCapture(i, Emgu.CV.VideoCapture.API.DShow);
                        }
                        catch (Exception ex)
                        {
                            lblDurum.Text = "DShow backend hata: " + ex.Message;
                        }
                    }
                    // MSMF backend kaldırıldı (mevcut paket sürümünde bulunmuyor)
                    if (cap != null && cap.IsOpened)
                    {
                        _capture = cap;
                        // Try to set common resolution/FPS to stabilize stream
                        try
                        {
                            _capture.Set(Emgu.CV.CvEnum.CapProp.FrameWidth, 640);
                            _capture.Set(Emgu.CV.CvEnum.CapProp.FrameHeight, 480);
                            _capture.Set(Emgu.CV.CvEnum.CapProp.Fps, 30);
                        }
                        catch (Exception ex)
                        {
                            lblDurum.Text = "Kamera özellikleri ayarlanamadı: " + ex.Message;
                        }

                        // Warm-up: read a few frames to allow camera to initialize
                        try
                        {
                            var warm = new Mat();
                            for (int w = 0; w < 20; w++)
                            {
                                _capture.Read(warm);
                                System.Threading.Thread.Sleep(30);
                            }
                            warm.Dispose();
                        }
                        catch (Exception ex)
                        {
                            lblDurum.Text = "Kamera ısındırma hatası: " + ex.Message;
                        }

                        try { _capture.ImageGrabbed -= Capture_ImageGrabbed; } catch { }
                        _capture.ImageGrabbed += Capture_ImageGrabbed;
                        try { _capture.Start(); } catch { }
                        lblDurum.Text = $"Kamera başlatıldı (index {i}).";
                        return;
                    }
                    cap?.Dispose();
                }
                catch (Exception ex)
                {
                    lblDurum.Text = "Kamera denemesi sırasında hata: " + ex.Message;
                }
            }
            lblDurum.Text = "Kamera bulunamadı. Lütfen bağlantı/izinleri kontrol edin.";
        }

        private void Capture_ImageGrabbed(object sender, EventArgs e)
        {
            if (_processing) return;
            _processing = true;
            try
            {
                if (_capture == null) return;
                using (var mat = new Mat())
                {
                    try
                    {
                        if (!_capture.Retrieve(mat) || mat.IsEmpty)
                        {
                            if (!TryReadFrame(mat)) return;
                        }
                    }
                    catch
                    {
                        if (!TryReadFrame(mat)) return;
                    }

                    var frame = mat.ToImage<Bgr, byte>();
                    var gray = frame.Convert<Gray, byte>();

                    if (_recognizeMode)
                    {
                        System.Drawing.Rectangle[] faces = Array.Empty<System.Drawing.Rectangle>();
                        if (_faceCascade == null)
                        {
                            // Cascade yoksa algılama yapmadan görüntüyü göster
                        }
                        else
                        {
                            try
                            {
                                faces = _faceCascade.DetectMultiScale(gray, 1.1, 10, Size.Empty);
                            }
                            catch (Exception ex)
                            {
                                _faceCascade = null; // bir daha hata yağdırmasın
                                lblDurum.Text = "Yüz algılama hatası (cascade geçersiz olabilir): " + ex.Message;
                                faces = Array.Empty<System.Drawing.Rectangle>();
                            }
                        }
                        foreach (var face in faces)
                        {
                            string name = "";
                            try
                            {
                                var faceImg = gray.Copy(face).Resize(100, 100, Emgu.CV.CvEnum.Inter.Linear);
                                var result = recognizer.Predict(faceImg.Mat);
                                name = result.Label != -1 && result.Distance < 80 ? labelNames[result.Label] : "Bilinmeyen";
                            }
                            catch { name = ""; }
                            CvInvoke.PutText(frame, name, new Point(face.X, face.Y - 5),
                                             Emgu.CV.CvEnum.FontFace.HersheyComplex, 1,
                                             new Bgr(Color.Green).MCvScalar);
                            frame.Draw(face, new Bgr(Color.LightGreen), 2);
                        }
                    }
                    else
                    {
                        System.Drawing.Rectangle[] faces = Array.Empty<System.Drawing.Rectangle>();
                        if (_faceCascade == null)
                        {
                            // Cascade yoksa algılama yapmadan görüntüyü göster
                        }
                        else
                        {
                            try
                            {
                                faces = _faceCascade.DetectMultiScale(gray, 1.1, 10, Size.Empty);
                            }
                            catch (Exception ex)
                            {
                                _faceCascade = null;
                                lblDurum.Text = "Yüz algılama hatası (cascade geçersiz olabilir): " + ex.Message;
                                faces = Array.Empty<System.Drawing.Rectangle>();
                            }
                        }
                        foreach (var face in faces)
                            frame.Draw(face, new Bgr(Color.Red), 2);
                    }

                    pictureBox1.Image = frame.ToBitmap();
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Kare işlenirken hata: " + ex.Message;
            }
            finally
            {
                _processing = false;
            }
        }

        private void ProcessFrame(object sender, EventArgs e)
        {
            try
            {
                if (_capture == null) return;
                using (var mat = new Mat())
                {
                    if (!TryReadFrame(mat)) return;
                    var frame = mat.ToImage<Bgr, byte>();
                    var gray = frame.Convert<Gray, byte>();
                    System.Drawing.Rectangle[] faces = Array.Empty<System.Drawing.Rectangle>();
                    if (_faceCascade != null)
                    {
                        try
                        {
                            faces = _faceCascade.DetectMultiScale(gray, 1.1, 10, Size.Empty);
                        }
                        catch (Exception ex)
                        {
                            // OpenCV(4.x): error: (-215:Assertion failed) !empty() in function 'detectMultiScale'
                            lblDurum.Text = "Yüz algılama hatası: " + ex.Message;
                            faces = Array.Empty<System.Drawing.Rectangle>();
                        }
                    }

                    foreach (var face in faces)
                        frame.Draw(face, new Bgr(Color.Red), 2);

                    pictureBox1.Image = frame.ToBitmap();
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Kare işlenirken hata: " + ex.Message;
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtAd.Text))
            {
                lblDurum.Text = "Lütfen isim gir!";
                return;
            }

            if (_capture == null)
            {
                lblDurum.Text = "Kamera yok. Ayarlardan kamerayı başlatmayı deneyin.";
                return;
            }
            try
            {
                if (_faceCascade == null && !EnsureCascadeLoaded()) { lblDurum.Text = "Cascade yüklenemedi"; return; }
                using (var mat = new Mat())
                {
                    if (!_capture.Read(mat) || mat.IsEmpty) { lblDurum.Text = "Kare alınamadı."; return; }
                    var frame = mat.ToImage<Bgr, byte>();
                    var gray = frame.Convert<Gray, byte>();
                    var faces = _faceCascade.DetectMultiScale(gray, 1.1, 10, Size.Empty);

                    if (faces == null || faces.Length == 0)
                    {
                        lblDurum.Text = "Yüz bulunamadı. Kameraya daha yakın/düz bakın.";
                        return;
                    }

                    foreach (var face in faces)
                    {
                        var faceImg = gray.Copy(face).Resize(100, 100, Emgu.CV.CvEnum.Inter.Linear);
                        string path = $"dataset/{txtAd.Text}/";
                        Directory.CreateDirectory(path);
                        string filePath = $"{path}/{txtAd.Text}_{photoCount++}.jpg";
                        faceImg.Save(filePath);

                        using (var con = new SQLiteConnection("Data Source=faces.db"))
                        {
                            con.Open();
                            var cmd = new SQLiteCommand("CREATE TABLE IF NOT EXISTS Faces (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT, ImagePath TEXT, CreatedAt TEXT)", con);
                            cmd.ExecuteNonQuery();
                            var insert = new SQLiteCommand("INSERT INTO Faces (Name, ImagePath, CreatedAt) VALUES (@n, @p, @t)", con);
                            insert.Parameters.AddWithValue("@n", txtAd.Text);
                            insert.Parameters.AddWithValue("@p", filePath);
                            insert.Parameters.AddWithValue("@t", DateTime.Now.ToString());
                            insert.ExecuteNonQuery();
                        }
                    }
                    lblDurum.Text = "Fotoğraf kaydedildi.";
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Kaydet sırasında hata: " + ex.Message;
            }
        }

        private void btnEgit_Click(object sender, EventArgs e)
        {
            if (!Directory.Exists("dataset"))
            {
                lblDurum.Text = "dataset klasörü bulunamadı. Önce Kaydet ile yüz fotoğrafları ekleyin.";
                return;
            }
            var images = new List<Image<Gray, byte>>();
            var labels = new List<int>();
            int labelCount = 0;

            foreach (var dir in Directory.GetDirectories("dataset"))
            {
                string personName = Path.GetFileName(dir);
                labelNames.Add(personName);

                foreach (var file in Directory.GetFiles(dir, "*.jpg"))
                {
                    images.Add(new Image<Gray, byte>(file));
                    labels.Add(labelCount);
                }
                labelCount++;
            }

            if (images.Count == 0)
            {
                lblDurum.Text = "Eğitim için görüntü bulunamadı. Önce Kaydet ile veri toplayın.";
                return;
            }

            using (var vecImages = new VectorOfMat())
            using (var vecLabels = new VectorOfInt(labels.ToArray()))
            {
                foreach (var img in images)
                {
                    vecImages.Push(new[] { img.Mat });
                }
                recognizer.Train(vecImages, vecLabels);
            }
            recognizer.Write("trainedModel.yml");
            lblDurum.Text = "Model eğitimi tamamlandı.";
        }

        private void btnTani_Click(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists("trainedModel.yml"))
                {
                    lblDurum.Text = "trainedModel.yml bulunamadı. Önce Eğit ile modeli oluşturun.";
                    return;
                }
                // labelNames boşsa dataset klasörlerinden yeniden oluştur
                if (labelNames.Count == 0 && Directory.Exists("dataset"))
                {
                    labelNames.Clear();
                    foreach (var dir in Directory.GetDirectories("dataset"))
                    {
                        string personName = Path.GetFileName(dir);
                        labelNames.Add(personName);
                    }
                }
                // Algılama için cascade gerektiğinden, yoksa yüklemeyi dene
                if (_faceCascade == null && !EnsureCascadeLoaded())
                {
                    lblDurum.Text = "Cascade yüklenemedi";
                    return;
                }
                recognizer.Read("trainedModel.yml");
                _recognizeMode = true;
                lblDurum.Text = "Tanıma başlatıldı.";
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Model yükleme hatası: " + ex.Message;
            }
        }

        private void RecognizeFrame(object sender, EventArgs e)
        {
            try
            {
                if (_capture == null) return;
                using (var mat = new Mat())
                {
                    if (!TryReadFrame(mat)) return;
                    var frame = mat.ToImage<Bgr, byte>();
                    var gray = frame.Convert<Gray, byte>();
                    System.Drawing.Rectangle[] faces = Array.Empty<System.Drawing.Rectangle>();
                    if (_faceCascade != null)
                    {
                        try
                        {
                            faces = _faceCascade.DetectMultiScale(gray, 1.1, 10, Size.Empty);
                        }
                        catch (Exception ex)
                        {
                            lblDurum.Text = "Yüz algılama hatası: " + ex.Message;
                            faces = Array.Empty<System.Drawing.Rectangle>();
                        }
                    }

                    foreach (var face in faces)
                    {
                        string name = "";
                        try
                        {
                            var faceImg = gray.Copy(face).Resize(100, 100, Emgu.CV.CvEnum.Inter.Linear);
                            var result = recognizer.Predict(faceImg.Mat);
                            name = result.Label != -1 && result.Distance < 80 ? labelNames[result.Label] : "Bilinmeyen";
                        }
                        catch { name = ""; }

                        CvInvoke.PutText(frame, name, new Point(face.X, face.Y - 5),
                                         Emgu.CV.CvEnum.FontFace.HersheyComplex, 1,
                                         new Bgr(Color.Green).MCvScalar);
                        frame.Draw(face, new Bgr(Color.LightGreen), 2);
                    }

                    pictureBox1.Image = frame.ToBitmap();
                }
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Tanıma sırasında hata: " + ex.Message;
            }
        }
    }
}
