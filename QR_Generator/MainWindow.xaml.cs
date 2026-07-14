using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace QR_Generator
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        #region Fields
        private bool[,]? lastMatrix;
        private WriteableBitmap? lastBitmap;
        #endregion

        #region Constructor
        public MainWindow()
        {

            InitializeComponent();

            HookEvents();

            EccLevelComboBox.SelectedIndex = 0;
        }

        private void HookEvents()
        {
            InputText.TextChanged += InputText_TextChanged;
            InputText.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter)
                {
                    GenerateButton_Click(s, e);
                }
            };
            GenerateButton.Click += GenerateButton_Click;
            CopyButton.Click += CopyButton_Click;
            SaveButton.Click += SaveButton_Click;
            ColorPicker.ColorChanged += ColorPicker_ColorChanged;
            EccLevelComboBox.SelectionChanged += EccLevelComboBox_SelectionChanged;
            TransparentCheckBox.Click += TransparentCheckBox_Click;
        }
        #endregion

        #region Event Handlers
        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            Generate();
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (lastBitmap == null)
                return;

            Clipboard.SetImage(lastBitmap);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            PNGExport();
        }

        private void TransparentCheckBox_Click(object sender, RoutedEventArgs e)
        {
            Draw();
        }

        private void EccLevelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidateInput();
        }

        private void InputText_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateInput();
        }

        private void ColorPicker_ColorChanged(Color color)
        {
            Draw();
        }
        #endregion

        #region Private Methods
        private EccLevel GetSelectedEccLevel()
        {
            if (EccLevelComboBox.SelectedItem is ComboBoxItem item &&
                Enum.TryParse(item.Content?.ToString(), out EccLevel eccLevel))
            {
                return eccLevel;
            }

            return EccLevel.L;
        }

        private void ValidateInput()
        {
            string text = InputText.Text;
            EccLevel eccLevel = GetSelectedEccLevel();
            int maxBytes = Generator.GetMaxByteCapacity(eccLevel);
            int currentBytes = Encoding.UTF8.GetByteCount(text);

            if (string.IsNullOrWhiteSpace(text))
            {
                GenerateButton.IsEnabled = false;
                return;
            }

            if (currentBytes > maxBytes)
            {
                ValidationText.Text = $"Too long: QR v{Generator.MaxVersion} with ECC {GetSelectedEccLevel()} can only encode up to {maxBytes} bytes in byte mode.";
                ValidationText.Foreground = new SolidColorBrush(Colors.DarkRed);
                GenerateButton.IsEnabled = false;
            }
            else
            {
                ValidationText.Text = "";
                GenerateButton.IsEnabled = true;
            }
        }

        private void Generate()
        {
            string text = InputText.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                ValidationText.Text = "Please enter something to encode.";
                ValidationText.Foreground = new SolidColorBrush(Colors.DarkRed);
                return;
            }

            try
            {
                Color qrColor = ColorPicker.SelectedColor;
                EccLevel eccLevel = GetSelectedEccLevel();
                bool[,] matrix = Generator.Generate(text, eccLevel);
                bool bgPainted = !TransparentCheckBox.IsPressed;
                WriteableBitmap bmp = Renderer.ToBtm(matrix, qrColor, bgPainted);

                lastMatrix = matrix;
                lastBitmap = bmp;
                SaveButton.IsEnabled = true;
                CopyButton.IsEnabled = true;

                DisplayBitmap(bmp);
            }
            catch (Exception ex)
            {
                ValidationText.Text = "Error: " + ex.Message;
                ValidationText.Foreground = new SolidColorBrush(Colors.DarkRed);
            }
        }

        private void PNGExport()
        {
            if (lastBitmap == null)
                return;

            SaveFileDialog dlg = new()
            {
                Filter = "PNG Files (*.png)|*.png",
                FileName = "qr.png"
            };

            if (dlg.ShowDialog() == true)
            {
                using (var fs = File.OpenWrite(dlg.FileName))
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(lastBitmap));
                    encoder.Save(fs);
                }
            }
        }

        private void Draw()
        {
            if (lastMatrix != null && lastBitmap != null)
            {
                Color color = ColorPicker.SelectedColor;
                bool bgPainted = !TransparentCheckBox.IsPressed;
                WriteableBitmap newBmp = Renderer.ToBtm(lastMatrix, color, bgPainted);
                lastBitmap = newBmp;
                DisplayBitmap(newBmp);
            }
        }

        private void DisplayBitmap(WriteableBitmap bmp)
        {
            QrCanvas.Children.Clear();

            if (TransparentCheckBox.IsChecked == true)
            {
                Rectangle checkerBackground = new()
                {
                    Width = bmp.PixelWidth,
                    Height = bmp.PixelHeight,
                    Fill = (DrawingBrush)App.Current.Resources["TransparencyCheckerBrush"]
                };

                QrCanvas.Children.Add(checkerBackground);
            }

            Image img = new()
            {
                Width = bmp.PixelWidth,
                Height = bmp.PixelHeight,
                Source = bmp,
                Stretch = Stretch.Uniform
            };

            QrCanvas.Width = bmp.PixelWidth;
            QrCanvas.Height = bmp.PixelHeight;

            QrCanvas.Children.Add(img);
        }
        #endregion
    }
}
