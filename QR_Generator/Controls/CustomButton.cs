using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QR_Generator.Controls
{
    /// <summary>
    /// Custom button inheriting from Border to provide button-like behavior with customizable appearance and command support.
    /// </summary>
    public class CustomButton : Border
    {
        #region Dependency Properties and Routed Events
        /// <summary>
        /// Identifies the PreviewClick routed event.
        /// </summary>
        /// <remarks>Use this event to handle click actions before they reach the control in the event
        /// route.</remarks>
        public static readonly RoutedEvent PreviewClickEvent = EventManager.RegisterRoutedEvent(
            "PreviewClick",
            RoutingStrategy.Tunnel,
            typeof(RoutedEventHandler),
            typeof(CustomButton)
        );

        /// <summary>
        /// Identifies the Click routed event.
        /// </summary>
        /// <remarks>Handled by elements in the event route to respond to Click actions.</remarks>
        public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
            "Click",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(CustomButton)
        );

        /// <summary>
        /// Identifies the ClickMode dependency property.
        /// </summary>
        public static readonly DependencyProperty ClickModeProperty = DependencyProperty.Register(
            "ClickMode",
            typeof(ClickMode),
            typeof(CustomButton),
            new PropertyMetadata(ClickMode.Release)
        );

        /// <summary>
        /// Identifies the CommandParameter dependency property.
        /// </summary>
        public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
            "CommandParameter",
            typeof(object),
            typeof(CustomButton),
            new PropertyMetadata(null)
        );

        /// <summary>
        /// Identifies the Command dependency property.
        /// </summary>
        public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
            "Command",
            typeof(System.Windows.Input.ICommand),
            typeof(CustomButton),
            new PropertyMetadata(null)
        );

        /// <summary>
        /// Identifies the CommandTarget dependency property.
        /// </summary>
        public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
            "CommandTarget",
            typeof(IInputElement),
            typeof(CustomButton),
            new PropertyMetadata(null)
        );

        /// <summary>
        /// Identifies the IsPressed dependency property.
        /// </summary>
        public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
            "IsPressed",
            typeof(bool),
            typeof(CustomButton),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)
        );
        #endregion

        #region Properties
        [Bindable(true)]
        [Category("Action")]
        public IInputElement CommandTarget
        {
            get => (IInputElement)GetValue(CommandTargetProperty);
            set => SetValue(CommandTargetProperty, value);
        }

        [Bindable(true)]
        [Category("Action")]
        [Localizability(LocalizationCategory.NeverLocalize)]
        public object CommandParameter
        {
            get => GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

        [Bindable(true)]
        [Category("Action")]
        [Localizability(LocalizationCategory.NeverLocalize)]
        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        [Bindable(true)]
        [Category("Behavior")]
        public ClickMode ClickMode
        {
            get => (ClickMode)GetValue(ClickModeProperty);
            set => SetValue(ClickModeProperty, value);
        }

        [Browsable(false)]
        [Category("Appearance")]
        [ReadOnly(true)]
        public bool IsPressed
        {
            get => (bool)GetValue(IsPressedProperty);
            set => SetValue(IsPressedProperty, value);
        }
        #endregion

        #region Events
        [Category("Behavior")]
        public event RoutedEventHandler PreviewClick
        {
            add => AddHandler(PreviewClickEvent, value);
            remove => RemoveHandler(PreviewClickEvent, value);
        }

        [Category("Behavior")]
        public event RoutedEventHandler Click
        {
            add => AddHandler(ClickEvent, value);
            remove => RemoveHandler(ClickEvent, value);
        }
        #endregion

        public CustomButton() : base()
        {
            Focusable = true;
        }

        #region Callbacks
        protected override void OnAccessKey(AccessKeyEventArgs e)
        {
            base.OnAccessKey(e);
            OnClick();
        }

        protected virtual void OnClick()
        {
            RoutedEventArgs args = new(ClickEvent, this);
            RaiseEvent(args);

            if (Command != null && Command.CanExecute(CommandParameter))
            {
                Command.Execute(CommandParameter);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Space || e.Key == Key.Return)
            {
                IsPressed = true;
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.Key == Key.Space || e.Key == Key.Return)
            {
                IsPressed = false;
                OnClick();
                e.Handled = true;
            }

            base.OnKeyUp(e);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            IsPressed = false;
            base.OnLostKeyboardFocus(e);
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            IsPressed = false;
            base.OnLostMouseCapture(e);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            IsPressed = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            IsPressed = true;
            RaiseEvent(new RoutedEventArgs(PreviewClickEvent, this));
            CaptureMouse();

            base.OnMouseLeftButtonDown(e);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (IsPressed)
            {
                IsPressed = false;
                OnClick();
            }

            ReleaseMouseCapture();
            base.OnMouseLeftButtonUp(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
        }
        #endregion
    }
}
