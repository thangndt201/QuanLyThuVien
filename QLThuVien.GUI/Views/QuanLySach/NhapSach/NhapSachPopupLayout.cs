using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    // A single owned popup hosts the existing import views and owns only their navigation.
    // All saving, line-locking and stock transactions remain in PhieuNhapFormView -> ViewModel/BUS/DAL.
    // Scoped layout settings for Nhap sach only. PopupSizing still supplies the
    // shared theme, backdrop and Large=.99 maximum; do not affect other dialogs.
    internal enum NhapSachPopupKind { Receipt, CreatedCopies, BookPicker }
    internal static class NhapSachPopupLayout
    {
        internal static void Apply(Window popup, NhapSachPopupKind kind)
        {
            if (popup == null) return;
            double width = kind == NhapSachPopupKind.Receipt ? 1100 : 1180;
            // The shared size helper must run once, before selecting the module's
            // stable sizes. In particular, its Large .99 cap stays untouched.
            PopupSizing.Apply(popup, PopupSizeGroup.Detail, width);
            ApplyWindowSizeOnly(popup, kind);
        }
        internal static void ApplyWindowSizeOnly(Window popup, NhapSachPopupKind kind)
        {
            double width = kind == NhapSachPopupKind.Receipt ? 1100 : 1180;
            double height = kind == NhapSachPopupKind.Receipt ? 720 : 740;
            Rect area = SystemParameters.WorkArea;
            double allowedWidth = Math.Max(320, area.Width - 32);
            double allowedHeight = Math.Max(300, Math.Min(area.Height - 32, popup.MaxHeight));
            popup.SizeToContent = SizeToContent.Manual;
            popup.MinWidth = 0;
            popup.MinHeight = 0;
            popup.Width = Math.Min(width, allowedWidth);
            popup.Height = Math.Min(height, allowedHeight);
            popup.MaxWidth = allowedWidth;
            popup.MaxHeight = allowedHeight;
            // WindowStartupLocation centers the initial open. Changing from a
            // receipt to CreatedCopies also recenters the ALREADY open window.
            if (popup.IsLoaded)
            {
                var owner = popup.Owner;
                double left = owner == null ? area.Left + (area.Width - popup.Width) / 2
                    : owner.Left + (owner.ActualWidth - popup.Width) / 2;
                double top = owner == null ? area.Top + (area.Height - popup.Height) / 2
                    : owner.Top + (owner.ActualHeight - popup.Height) / 2;
                popup.Left = Math.Max(area.Left + 16,
                    Math.Min(left, area.Right - popup.Width - 16));
                popup.Top = Math.Max(area.Top + 16,
                    Math.Min(top, area.Bottom - popup.Height - 16));
            }
        }
        internal static void PlacementColumn(DataGrid grid, string title, string textField, string completionField, double width)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            border.SetValue(Border.PaddingProperty, new Thickness(8,4,8,4));
            border.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            var borderStyle = new Style(typeof(Border));
            borderStyle.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(255,250,235))));
            var complete = new DataTrigger { Binding = new Binding(completionField), Value = true };
            complete.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(236,253,243))));
            borderStyle.Triggers.Add(complete);
            border.SetValue(FrameworkElement.StyleProperty, borderStyle);
            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new Binding(textField));
            label.SetValue(TextBlock.FontSizeProperty, 12.0);
            label.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            var labelStyle = new Style(typeof(TextBlock));
            labelStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(181,71,8))));
            var green = new DataTrigger { Binding = new Binding(completionField), Value = true };
            green.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(3,117,68))));
            labelStyle.Triggers.Add(green);
            label.SetValue(FrameworkElement.StyleProperty, labelStyle);
            border.AppendChild(label);
            grid.Columns.Add(new DataGridTemplateColumn { Header = title, Width = width,
                CellTemplate = new DataTemplate { VisualTree = border } });
        }
        internal static Border PlacementBadge(string text, bool complete)
        {
            var content = new TextBlock { Text = text, FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = complete ? new SolidColorBrush(Color.FromRgb(3,117,68))
                    : new SolidColorBrush(Color.FromRgb(181,71,8)) };
            return new Border { Child = content, Padding = new Thickness(9,5,9,5),
                Background = complete ? new SolidColorBrush(Color.FromRgb(236,253,243))
                    : new SolidColorBrush(Color.FromRgb(255,250,235)),
                BorderBrush = complete ? new SolidColorBrush(Color.FromRgb(171,235,198))
                    : new SolidColorBrush(Color.FromRgb(253,207,128)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
                HorizontalAlignment = HorizontalAlignment.Left };
        }
    }
}
