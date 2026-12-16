using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Automation.Infrastructure
{
    public sealed class ClipboardCaptureResult
    {
        public bool HasText { get; set; }
        public string Text { get; set; }
        public bool HasImage { get; set; }
        public byte[] ImagePngBytes { get; set; }
    }

    /// <summary>
    /// M04/M10 (TD-05): Thu thập dữ liệu đầu vào từ Clipboard (chữ/ảnh) hoặc chụp vùng màn hình (Win32 GDI -> PNG),
    /// không cần thêm thư viện ngoài.
    /// </summary>
    public static class ScreenCaptureService
    {
        private const int SRCCOPY = 0x00CC0020;
        private const int CAPTUREBLT = 0x40000000;

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight,
            IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        public static ClipboardCaptureResult ReadClipboard()
        {
            var res = new ClipboardCaptureResult();
            try
            {
                if (Clipboard.ContainsImage())
                {
                    BitmapSource img = Clipboard.GetImage();
                    if (img != null)
                    {
                        res.ImagePngBytes = EncodePng(img);
                        res.HasImage = res.ImagePngBytes != null && res.ImagePngBytes.Length > 0;
                    }
                }
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    if (!String.IsNullOrWhiteSpace(text))
                    {
                        res.Text = text;
                        res.HasText = true;
                    }
                }
            }
            catch
            {
                // Clipboard có thể tạm khóa bởi tiến trình khác.
            }
            return res;
        }

        public static byte[] CapturePhysicalRectPng(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return null;

            IntPtr screenDc = IntPtr.Zero;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldObj = IntPtr.Zero;
            try
            {
                screenDc = GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero) return null;
                memDc = CreateCompatibleDC(screenDc);
                hBitmap = CreateCompatibleBitmap(screenDc, width, height);
                if (hBitmap == IntPtr.Zero) return null;

                oldObj = SelectObject(memDc, hBitmap);
                BitBlt(memDc, 0, 0, width, height, screenDc, x, y, SRCCOPY | CAPTUREBLT);

                BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return EncodePng(source);
            }
            finally
            {
                if (memDc != IntPtr.Zero && oldObj != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        /// <summary>
        /// Mở lớp phủ toàn màn hình cho phép người dùng kéo chọn vùng cần chụp (ESC để hủy).
        /// </summary>
        public static byte[] CaptureRegionInteractive(Window ownerToHide)
        {
            WindowState prevState = WindowState.Normal;
            bool wasVisible = false;
            if (ownerToHide != null)
            {
                wasVisible = ownerToHide.IsVisible;
                prevState = ownerToHide.WindowState;
                ownerToHide.Hide();
                System.Threading.Thread.Sleep(180);
            }

            try
            {
                Rect selectedDip = Rect.Empty;
                var overlay = new Window
                {
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = new SolidColorBrush(Color.FromArgb(75, 15, 23, 42)),
                    Topmost = true,
                    ShowInTaskbar = false,
                    Cursor = Cursors.Cross,
                    Left = SystemParameters.VirtualScreenLeft,
                    Top = SystemParameters.VirtualScreenTop,
                    Width = SystemParameters.VirtualScreenWidth,
                    Height = SystemParameters.VirtualScreenHeight
                };

                var canvas = new Canvas();
                var guide = new TextBlock
                {
                    Text = "Kéo chuột để chọn vùng bài tập cần chụp · Nhấn ESC để hủy",
                    Foreground = Brushes.White,
                    Background = new SolidColorBrush(Color.FromArgb(200, 15, 23, 42)),
                    Padding = new Thickness(10, 6, 10, 6),
                    FontSize = 13
                };
                Canvas.SetLeft(guide, 24);
                Canvas.SetTop(guide, 24);
                canvas.Children.Add(guide);

                var rectShape = new Rectangle
                {
                    Stroke = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                    StrokeThickness = 2,
                    Fill = new SolidColorBrush(Color.FromArgb(40, 16, 185, 129)),
                    Visibility = Visibility.Collapsed
                };
                canvas.Children.Add(rectShape);
                overlay.Content = canvas;

                Point? startPt = null;
                overlay.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.Key == Key.Escape)
                    {
                        selectedDip = Rect.Empty;
                        overlay.DialogResult = false;
                        overlay.Close();
                    }
                };
                overlay.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    startPt = e.GetPosition(canvas);
                    rectShape.Visibility = Visibility.Visible;
                    Canvas.SetLeft(rectShape, startPt.Value.X);
                    Canvas.SetTop(rectShape, startPt.Value.Y);
                    rectShape.Width = 0;
                    rectShape.Height = 0;
                    overlay.CaptureMouse();
                };
                overlay.MouseMove += delegate(object s, MouseEventArgs e)
                {
                    if (!startPt.HasValue) return;
                    Point cur = e.GetPosition(canvas);
                    double x = Math.Min(startPt.Value.X, cur.X);
                    double y = Math.Min(startPt.Value.Y, cur.Y);
                    double w = Math.Abs(cur.X - startPt.Value.X);
                    double h = Math.Abs(cur.Y - startPt.Value.Y);
                    Canvas.SetLeft(rectShape, x);
                    Canvas.SetTop(rectShape, y);
                    rectShape.Width = w;
                    rectShape.Height = h;
                };
                overlay.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    if (!startPt.HasValue) return;
                    overlay.ReleaseMouseCapture();
                    Point cur = e.GetPosition(canvas);
                    double x = Math.Min(startPt.Value.X, cur.X);
                    double y = Math.Min(startPt.Value.Y, cur.Y);
                    double w = Math.Abs(cur.X - startPt.Value.X);
                    double h = Math.Abs(cur.Y - startPt.Value.Y);
                    if (w >= 8 && h >= 8)
                    {
                        Point p1 = overlay.PointToScreen(new Point(x, y));
                        Point p2 = overlay.PointToScreen(new Point(x + w, y + h));
                        selectedDip = new Rect(p1, p2);
                        overlay.DialogResult = true;
                    }
                    else
                    {
                        overlay.DialogResult = false;
                    }
                    overlay.Close();
                };

                bool? ok = overlay.ShowDialog();
                if (ok == true && !selectedDip.IsEmpty)
                {
                    System.Threading.Thread.Sleep(120);
                    return CapturePhysicalRectPng(
                        (int)Math.Round(selectedDip.X),
                        (int)Math.Round(selectedDip.Y),
                        (int)Math.Round(selectedDip.Width),
                        (int)Math.Round(selectedDip.Height));
                }
                return null;
            }
            finally
            {
                if (ownerToHide != null && wasVisible)
                {
                    ownerToHide.Show();
                    ownerToHide.WindowState = prevState;
                    ownerToHide.Activate();
                }
            }
        }

        public static byte[] EncodePng(BitmapSource source)
        {
            if (source == null) return null;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            using (var ms = new MemoryStream())
            {
                encoder.Save(ms);
                return ms.ToArray();
            }
        }
    }
}
