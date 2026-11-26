using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace QLThuVien.GUI.DungChung
{
    internal static class CirculationUi
    {
        private static readonly ConditionalWeakTable<ComboBox, SearchState> SearchEnabled = new ConditionalWeakTable<ComboBox, SearchState>();

        public static void EnableContainsSearch(ComboBox combo, Func<object,string> textSelector)
        {
            if (combo == null) return;
            SearchState existing;
            if (SearchEnabled.TryGetValue(combo, out existing)) return;

            // Searchable ComboBox has its own editable template. Do not turn the normal
            // AcademicComboBoxStyle into an editable control because that template intentionally
            // has no PART_EditableTextBox.
            var searchableStyle = combo.TryFindResource("AcademicSearchableComboBoxStyle") as Style;
            if (searchableStyle != null) combo.Style = searchableStyle;
            combo.FontWeight = FontWeights.Normal;
            combo.IsEditable = true;
            combo.IsTextSearchEnabled = false;
            combo.StaysOpenOnEdit = true;
            TextSearch.SetTextPath(combo, combo.DisplayMemberPath);

            var state = new SearchState(combo, textSelector);
            SearchEnabled.Add(combo, state);
            combo.Loaded += (s, e) => state.Attach();
            if (combo.IsLoaded) state.Attach();
        }

        // Opt-in sizing for book/reader lookup dropdowns in the loan dialogs and slide-over.
        // Popup content otherwise expands with the longest ComboBox item (template MinWidth).
        public static void MatchSearchPopupToField(ComboBox combo, double maxHeight = 310)
        {
            if (combo == null) return;
            combo.MaxDropDownHeight = maxHeight;
            Action fit = () =>
            {
                combo.ApplyTemplate();
                var popup = combo.Template.FindName("PART_Popup", combo) as Popup;
                if (popup == null) return;
                popup.PlacementTarget = combo;
                popup.Placement = PlacementMode.Bottom;
                var border = popup.Child as Border;
                if (border == null) return;
                BindingOperations.SetBinding(border, FrameworkElement.WidthProperty,
                    new Binding("ActualWidth") { Source = combo, Mode = BindingMode.OneWay });
                border.Margin = new Thickness(0, 4, 0, 8);
                border.MaxHeight = combo.MaxDropDownHeight;
                var scroll = border.Child as ScrollViewer;
                if (scroll != null) scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            };
            combo.Loaded += (s, e) => fit();
            combo.DropDownOpened += (s, e) => fit();
            if (combo.IsLoaded) fit();
        }

        public static string EscapeFilter(string value)
        {
            return (value ?? "").Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        }

        private sealed class SearchState
        {
            private readonly ComboBox combo;
            private readonly Func<object, string> searchText;
            private TextBox box;
            private bool updating;
            private readonly DispatcherTimer timer;

            public SearchState(ComboBox control, Func<object, string> selector)
            {
                combo = control; searchText = selector;
                timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
                timer.Tick += (s, e) => { timer.Stop(); Filter(); };
                combo.Unloaded += (s, e) => timer.Stop();
                combo.SelectionChanged += (s, e) =>
                {
                    if (updating) return;
                    timer.Stop();
                    // Run after WPF has finished changing its editable text. Never retain an
                    // earlier selected item in this callback when the user has typed again.
                    combo.Dispatcher.BeginInvoke(new Action(SyncSelection), DispatcherPriority.ContextIdle);
                };
                combo.DropDownClosed += (s, e) =>
                {
                    timer.Stop();
                    if (combo.SelectedItem != null) SyncSelection();
                };
            }

            public void Attach()
            {
                combo.ApplyTemplate();
                var input = combo.Template.FindName("PART_EditableTextBox", combo) as TextBox;
                if (input == null || ReferenceEquals(box, input)) return;
                if (box != null)
                {
                    box.TextChanged -= OnTextChanged;
                    box.PreviewKeyDown -= OnPreviewKeyDown;
                }
                box = input;
                box.FontWeight = FontWeights.Normal;
                box.TextChanged += OnTextChanged;
                box.PreviewKeyDown += OnPreviewKeyDown;
                SyncSelection();
            }

            private void OnPreviewKeyDown(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && combo.IsDropDownOpen)
                {
                    combo.IsDropDownOpen = false;
                    e.Handled = true;
                }
            }

            private string Display(object item)
            {
                if (item == null) return "";
                var property = TypeDescriptor.GetProperties(item)[combo.DisplayMemberPath];
                return property == null ? Convert.ToString(item) : Convert.ToString(property.GetValue(item));
            }

            private void SyncSelection()
            {
                if (updating || box == null || combo.SelectedItem == null) return;
                updating = true;
                try
                {
                    var view = CollectionViewSource.GetDefaultView(combo.ItemsSource);
                    if (view != null && view.CanFilter) view.Filter = null;
                    string display = Display(combo.SelectedItem);
                    combo.Text = display;
                    box.Text = display;
                    box.CaretIndex = box.Text.Length;
                }
                finally { updating = false; }
            }

            private void OnTextChanged(object sender, TextChangedEventArgs e)
            {
                if (updating) return;
                if (combo.SelectedItem == null && string.IsNullOrEmpty(box.Text))
                {
                    timer.Stop();
                    var allItems = CollectionViewSource.GetDefaultView(combo.ItemsSource);
                    if (allItems != null && allItems.CanFilter) allItems.Filter = null;
                    return;
                }
                if (!box.IsKeyboardFocusWithin)
                {
                    return;
                }
                string typed = box.Text;
                if (combo.SelectedItem != null && typed == Display(combo.SelectedItem)) return;
                updating = true;
                try
                {
                    int caret = box.CaretIndex;
                    combo.SelectedItem = null;
                    combo.Text = typed; box.Text = typed; box.CaretIndex = caret;
                }
                finally { updating = false; }
                timer.Stop(); timer.Start();
            }

            private void Filter()
            {
                if (box == null || combo.SelectedItem != null || !combo.IsLoaded) return;
                var view = CollectionViewSource.GetDefaultView(combo.ItemsSource);
                if (view == null || !view.CanFilter) return;
                string query = box.Text.Trim();
                updating = true;
                try
                {
                    view.Filter = x => string.IsNullOrEmpty(query) ||
                        (searchText == null ? Display(x) : searchText(x) ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    combo.IsDropDownOpen = !view.IsEmpty;
                }
                finally { updating = false; }
            }
        }

        public static Window NewDialog(string title, double width, double height)
        {
            var window = new Window
            {
                Title = title, Width = width, Height = height, MinWidth = 420, MinHeight = 300,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White, FontFamily = new FontFamily("Segoe UI")
            };
            // Rich editable grids (phieu muon) legitimately need a wider form.
            double preferred = title.Contains("Chỉnh sửa phiếu mượn") ? width : Math.Max(620, Math.Min(width, 720));
            PopupSizing.Apply(window, PopupSizeGroup.Standard, preferred);
            return window;
        }

        public static TextBlock Label(string text)
        {
            return new TextBlock { Text=text, FontSize=12.5, FontWeight=FontWeights.SemiBold, Foreground=new SolidColorBrush(Color.FromRgb(52,64,84)), Margin=new Thickness(0,10,0,6) };
        }

        public static Button Button(string text, bool primary)
        {
            return new Button { Content=text, MinWidth=100, Height=40, Margin=new Thickness(8,0,0,0), Padding=new Thickness(16,0,16,0), FontWeight=FontWeights.SemiBold,
                Background=primary?new SolidColorBrush(Color.FromRgb(37,99,235)):Brushes.White,
                Foreground=primary?Brushes.White:new SolidColorBrush(Color.FromRgb(52,64,84)),
                BorderBrush=new SolidColorBrush(Color.FromRgb(208,213,221)), BorderThickness=new Thickness(1) };
        }
    }
}
