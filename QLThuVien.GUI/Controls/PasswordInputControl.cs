using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace QLThuVien.GUI.Controls
{
    /// <summary>
    /// Ô nhập mật khẩu dùng chung. Border được vẽ bởi một container duy nhất để
    /// PasswordBox/TextBox và nút eye luôn nằm trong cùng một khung kín 4 cạnh.
    /// </summary>
    public sealed class PasswordInputControl : Grid
    {
        private readonly Border _inputBorder;
        private readonly PasswordBox _passwordBox;
        private readonly TextBox _visibleTextBox;
        private readonly Button _toggleButton;
        private readonly Border _eyeSlash;
        private readonly Brush _normalBorderBrush = new SolidColorBrush(Color.FromRgb(208, 213, 221));
        private readonly Brush _disabledBackground = new SolidColorBrush(Color.FromRgb(242, 244, 247));
        private bool _showing;

        public PasswordInputControl()
        {
            Height = 44;

            _passwordBox = new PasswordBox
            {
                Height = double.NaN,
                Padding = new Thickness(38, 8, 40, 8),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _passwordBox.SetResourceReference(FrameworkElement.StyleProperty, "ModernPasswordBox");
            // Local values dưới đây bảo đảm style dùng chung không tạo border thứ hai.
            _passwordBox.Height = double.NaN;
            _passwordBox.BorderThickness = new Thickness(0);
            _passwordBox.Background = Brushes.Transparent;

            _visibleTextBox = new TextBox
            {
                Height = double.NaN,
                Padding = new Thickness(38, 8, 40, 8),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                VerticalContentAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _visibleTextBox.SetResourceReference(FrameworkElement.StyleProperty, "ModernTextBox");
            _visibleTextBox.Height = double.NaN;
            _visibleTextBox.BorderThickness = new Thickness(0);
            _visibleTextBox.Background = Brushes.Transparent;

            var inputGrid = new Grid();
            inputGrid.Children.Add(_passwordBox);
            inputGrid.Children.Add(_visibleTextBox);

            var lockIcon = new TextBlock
            {
                Text = "\uE72E",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromRgb(152, 162, 179)),
                Margin = new Thickness(14, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                IsHitTestVisible = false
            };
            inputGrid.Children.Add(lockIcon);

            var eyeGrid = new Grid { Width = 20, Height = 20 };
            eyeGrid.Children.Add(new TextBlock
            {
                Text = "\uE7B3",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 15,
                Foreground = new SolidColorBrush(Color.FromRgb(102, 112, 133)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            _eyeSlash = new Border
            {
                Width = 17,
                Height = 1.5,
                Background = new SolidColorBrush(Color.FromRgb(102, 112, 133)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(-38),
                Visibility = Visibility.Collapsed
            };
            eyeGrid.Children.Add(_eyeSlash);

            _toggleButton = new Button
            {
                Width = 34,
                Height = 34,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Content = eyeGrid,
                ToolTip = "Hiện mật khẩu",
                Padding = new Thickness(0)
            };
            _toggleButton.Click += ToggleButton_Click;
            inputGrid.Children.Add(_toggleButton);

            _inputBorder = new Border
            {
                BorderBrush = _normalBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Background = Brushes.White,
                SnapsToDevicePixels = true,
                Child = inputGrid
            };
            Children.Add(_inputBorder);

            _passwordBox.PasswordChanged += delegate { OnPasswordChanged(); };
            _visibleTextBox.TextChanged += delegate { if (_showing) OnPasswordChanged(); };
            IsKeyboardFocusWithinChanged += delegate { UpdateVisualState(); };
            IsEnabledChanged += delegate { UpdateVisualState(); };
            UpdateVisualState();
        }

        public event RoutedEventHandler PasswordChanged;

        public string Password
        {
            get { return _showing ? _visibleTextBox.Text : _passwordBox.Password; }
            set
            {
                var safeValue = value ?? string.Empty;
                _passwordBox.Password = safeValue;
                if (_showing) _visibleTextBox.Text = safeValue;
                else _visibleTextBox.Clear();
            }
        }

        public void Clear()
        {
            Password = string.Empty;
        }

        public void FocusInput()
        {
            if (_showing)
            {
                _visibleTextBox.Focus();
                _visibleTextBox.CaretIndex = _visibleTextBox.Text.Length;
            }
            else
            {
                _passwordBox.Focus();
            }
        }

        private void UpdateVisualState()
        {
            if (_inputBorder == null) return;
            _inputBorder.Background = IsEnabled ? Brushes.White : _disabledBackground;
            if (IsKeyboardFocusWithin)
            {
                var accent = Application.Current == null ? null : Application.Current.TryFindResource("BrushAccent") as Brush;
                _inputBorder.BorderBrush = accent ?? new SolidColorBrush(Color.FromRgb(37, 99, 235));
            }
            else
            {
                _inputBorder.BorderBrush = _normalBorderBrush;
            }
        }

        private void OnPasswordChanged()
        {
            var handler = PasswordChanged;
            if (handler != null) handler(this, new RoutedEventArgs());
        }

        private void ToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _showing = !_showing;
            if (_showing)
            {
                _visibleTextBox.Text = _passwordBox.Password;
                _passwordBox.Visibility = Visibility.Collapsed;
                _visibleTextBox.Visibility = Visibility.Visible;
                _eyeSlash.Visibility = Visibility.Visible;
                _toggleButton.ToolTip = "Ẩn mật khẩu";
            }
            else
            {
                _passwordBox.Password = _visibleTextBox.Text;
                _visibleTextBox.Clear();
                _visibleTextBox.Visibility = Visibility.Collapsed;
                _passwordBox.Visibility = Visibility.Visible;
                _eyeSlash.Visibility = Visibility.Collapsed;
                _toggleButton.ToolTip = "Hiện mật khẩu";
            }
            FocusInput();
        }
    }
}
