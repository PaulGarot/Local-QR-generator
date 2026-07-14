using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace QR_Generator.Controls
{
    /// <summary>
    /// Logique d'interaction pour ColorPickerButton.xaml
    /// </summary>
    public partial class ColorPickerButton : UserControl
    {

        #region Dependency Properties and Routed Events
        /// <summary>
        /// Identifies the PreviewClick routed event property.
        /// </summary>
        public static readonly RoutedEvent PreviewClickEvent = EventManager.RegisterRoutedEvent(
            "PreviewClick",
            RoutingStrategy.Tunnel,
            typeof(RoutedEventHandler),
            typeof(ColorPickerButton)
        );

        /// <summary>
        /// Identifies the Click routed event property.
        /// </summary>
        public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
            "Click",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ColorPickerButton)
        );

        /// <summary>
        /// Identifies the IsPressed dependency property.
        /// </summary>
        public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
            "IsPressed",
            typeof(bool),
            typeof(ColorPickerButton),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)
        );

        /// <summary>
        /// Identifies the BtnBorderBrush dependency property.
        /// </summary>
        public static readonly DependencyProperty BtnBorderBrushProperty = DependencyProperty.Register(
            "BtnBorderBrush",
            typeof(Brush),
            typeof(ColorPickerButton),
            new PropertyMetadata(Brushes.Black, OnBtnBorderBrushChanged)
        );

        /// <summary>
        /// Identifies the BtnBorderThickness dependency property.
        /// </summary>
        public static readonly DependencyProperty BtnBorderThicknessProperty = DependencyProperty.Register(
            "BtnBorderThickness",
            typeof(Thickness),
            typeof(ColorPickerButton),
            new PropertyMetadata(new Thickness(1.0), OnBtnBorderThicknessChanged)
        );
        #endregion

        #region Events
        /// <summary>
        /// Identifies the PreviewClick routed event.
        /// </summary>
        public event RoutedEventHandler PreviewClick
        {
            add => AddHandler(PreviewClickEvent, value);
            remove => RemoveHandler(PreviewClickEvent, value);
        }

        /// <summary>
        /// Identifies the Click routed event.
        /// </summary>
        public event RoutedEventHandler Click
        {
            add => AddHandler(ClickEvent, value);
            remove => RemoveHandler(ClickEvent, value);
        }

        /// <summary>
        /// Identifies the ColorChanged event.
        /// </summary>
        public event Action<Color> ColorChanged;
        #endregion

        #region Properties
        /// <summary>
        /// Gets or sets a value indicating whether the button is pressed.
        /// </summary>
        public bool IsPressed
        {
            get => (bool)GetValue(IsPressedProperty);
            set => SetValue(IsPressedProperty, value);
        }

        /// <summary>
        /// Gets or sets the border brush of the button.
        /// </summary>
        public Brush BtnBorderBrush
        {
            get => (Brush)GetValue(BtnBorderBrushProperty);
            set => SetValue(BtnBorderBrushProperty, value);
        }

        /// <summary>
        /// Gets or sets the border thickness of the button.
        /// </summary>
        public Thickness BtnBorderThickness
        {
            get => (Thickness)GetValue(BtnBorderThicknessProperty);
            set => SetValue(BtnBorderThicknessProperty, value);
        }

        /// <summary>
        /// Gets or sets the selected color of the color picker button.
        /// </summary>
        public Color SelectedColor
        {
            get => ((SolidColorBrush)Btn.Background).Color;
            set
            {
                Btn.Background = new SolidColorBrush(value);
                Picker.SetColor(value);
                ColorChanged?.Invoke(value);
            }
        }
        #endregion

        private Color tempColor;

        public ColorPickerButton()
        {
            InitializeComponent();

            Btn.BorderBrush = BtnBorderBrush;
            Btn.BorderThickness = BtnBorderThickness;

            Picker.ColorChanged += c =>
            {
                tempColor = c;
            };

            Btn.MouseDown += Btn_MouseDown;
            Btn.MouseUp += Btn_MouseUp;
            Btn.MouseLeave += Btn_MouseLeave;

            SelectedColor = Colors.Black;
        }

        #region Event Handlers
        private void Btn_MouseDown(object sender, MouseButtonEventArgs e)
        {
            IsPressed = true;
            RaiseEvent(new RoutedEventArgs(PreviewClickEvent, this));

            Picker.SetColor(SelectedColor);
            tempColor = SelectedColor;

            Flyout.PlacementTarget = Btn;
            Flyout.IsOpen = true;
            Flyout.StaysOpen = true;
        }

        private void Btn_MouseUp(object sender, MouseButtonEventArgs e)
        {
            IsPressed = false;
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        }

        private void Btn_MouseLeave(object sender, MouseEventArgs e)
        {
            IsPressed = false;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            SelectedColor = tempColor;
            Flyout.IsOpen = false;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Flyout.IsOpen = false;
        }
        #endregion

        #region Callbacks
        private static void OnBtnBorderThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ColorPickerButton cpb) return;
            if (cpb.Btn == null) return;

            if (e.NewValue is Thickness thickness)
            {
                cpb.Btn.BorderThickness = thickness;
            }
            else if (e.NewValue is double dbl)
            {
                cpb.Btn.BorderThickness = new Thickness(dbl);
            }
        }

        private static void OnBtnBorderBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ColorPickerButton cpb) return;
            if (cpb.Btn == null) return;

            if (e.NewValue is Brush brush)
            {
                cpb.Btn.BorderBrush = brush;
            }
        }
        #endregion
    }
}
