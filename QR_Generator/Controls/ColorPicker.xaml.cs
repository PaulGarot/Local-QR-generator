using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QR_Generator.Controls
{
    /// <summary>
    /// Logique d'interaction pour ColorPicker.xaml
    /// </summary>
    public partial class ColorPicker : UserControl
    {
        public event Action<Color>? ColorChanged;

        private bool suppress;

        public ColorPicker()
        {
            InitializeComponent();
            DrawHueWheel();
            HookEvents();
            SetColor(Colors.White);
        }

        private void HookEvents()
        {
            BoxR.TextChanged += (s, e) => UpdateFromText();
            BoxG.TextChanged += (s, e) => UpdateFromText();
            BoxB.TextChanged += (s, e) => UpdateFromText();
            BoxA.TextChanged += (s, e) => UpdateFromText();
            BoxHex.TextChanged += (s, e) => UpdateFromHex();

            HueWheel.MouseDown += HueWheel_MouseDown;
            HueWheel.MouseMove += HueWheel_MouseDown;
        }

        private void DrawHueWheel()
        {
            int size = 140;
            WriteableBitmap bmp = new(size, size, 96, 96, PixelFormats.Bgra32, null);
            int stride = size * 4;
            byte[] pixels = new byte[size * stride];

            double cx = size / 2.0;
            double cy = size / 2.0;
            double radius = size / 2.0;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    double dx = x - cx;
                    double dy = y - cy;
                    double dist = Math.Sqrt(dx * dx + dy * dy);

                    if (dist > radius || dist < radius - 20)
                        continue;

                    double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
                    if (angle < 0) angle += 360;

                    Color c = HsvToRgb(angle, 1, 1);

                    int index = y * stride + x * 4;
                    pixels[index + 0] = c.B;
                    pixels[index + 1] = c.G;
                    pixels[index + 2] = c.R;
                    pixels[index + 3] = 255;
                }
            }

            bmp.WritePixels(new Int32Rect(0, 0, size, size), pixels, stride, 0);
            HueWheel.Fill = new ImageBrush(bmp);
        }

        private void HueWheel_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
                return;

            Point p = e.GetPosition(HueWheel);
            double cx = HueWheel.Width / 2;
            double cy = HueWheel.Height / 2;

            double dx = p.X - cx;
            double dy = p.Y - cy;

            double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (angle < 0) angle += 360;

            Color c = HsvToRgb(angle, 1, 1);
            SetColor(c);
        }

        private void UpdateFromText()
        {
            if (suppress) return;

            if (byte.TryParse(BoxR.Text, out byte r) &&
                byte.TryParse(BoxG.Text, out byte g) &&
                byte.TryParse(BoxB.Text, out byte b) &&
                byte.TryParse(BoxA.Text, out byte a))
            {
                SetColor(Color.FromArgb(a, r, g, b));
            }
        }

        private void UpdateFromHex()
        {
            if (suppress) return;

            string hex = BoxHex.Text.Trim().TrimStart('#');

            if (hex.Length > 8)
                return;

            if (hex.Length == 6 &&
                byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
                byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
                byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out byte b))
            {
                SetColor(Color.FromRgb(r, g, b));
            }

            else if (hex.Length == 8 &&
                byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out byte a) &&
                byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out byte r2) &&
                byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out byte g2) &&
                byte.TryParse(hex.AsSpan(6, 2), System.Globalization.NumberStyles.HexNumber, null, out byte b2))
            {
                SetColor(Color.FromArgb(a, r2, g2, b2));
            }
        }

        /// <summary>
        /// Set the color of the picker and update all fields accordingly.
        /// </summary>
        /// <param name="c">New color</param>
        public void SetColor(Color c)
        {
            suppress = true;

            BoxR.Text = c.R.ToString();
            BoxG.Text = c.G.ToString();
            BoxB.Text = c.B.ToString();
            BoxA.Text = c.A.ToString();
            BoxHex.Text = $"{c.R:X2}{c.G:X2}{c.B:X2}";

            suppress = false;

            ColorChanged?.Invoke(c);
        }

        /// <summary>
        /// Currently selected color in the picker.
        /// </summary>
        public Color SelectedColor =>
            Color.FromArgb(
                byte.Parse(BoxA.Text),
                byte.Parse(BoxR.Text),
                byte.Parse(BoxG.Text),
                byte.Parse(BoxB.Text));

        private static Color HsvToRgb(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            double m = v - c;

            double r = 0, g = 0, b = 0;

            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }

            return Color.FromRgb(
                (byte)((r + m) * 255),
                (byte)((g + m) * 255),
                (byte)((b + m) * 255));
        }
    }
}
