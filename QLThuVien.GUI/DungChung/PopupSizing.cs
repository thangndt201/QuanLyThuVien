using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace QLThuVien.GUI.DungChung
{
    // Shared size system. Layout, validation and data operations remain owned by each dialog.
    internal enum PopupSizeGroup { Small, Standard, Detail }

    internal static class PopupSizing
    {
        public static void Apply(Window window, PopupSizeGroup group, double requestedWidth = 0)
        {
            if (window == null) return;
            Rect area = SystemParameters.WorkArea;
            double target = requestedWidth > 0 ? requestedWidth :
                group == PopupSizeGroup.Small ? 480 : group == PopupSizeGroup.Standard ? 640 : 760;
            double maxWidth = Math.Max(320, area.Width - 32);
            double maxHeight = Math.Max(300, Math.Min(area.Height - 32,
                area.Height * (group == PopupSizeGroup.Small ? .72 : group == PopupSizeGroup.Standard ? .80 : .99)));
            window.MinWidth = Math.Min(window.MinWidth, Math.Min(target, maxWidth));
            window.MinHeight = Math.Min(window.MinHeight, maxHeight);
            window.Width = Math.Min(target, maxWidth);
            window.MaxWidth = maxWidth;
            window.MaxHeight = maxHeight;
            if (group == PopupSizeGroup.Detail)
            {
                // Detail is intentionally tall; Grid star row gives its body a real scroll viewport.
                window.SizeToContent = SizeToContent.Manual;
                window.Height = maxHeight;
            }
            else if (!double.IsNaN(window.Height)) window.Height = Math.Min(window.Height, maxHeight);

            // Modal backdrop is visual only. It does not change the owner's content or navigation.
            window.SourceInitialized += (s, e) =>
            {
                var owner = window.Owner;
                if (owner == null && Application.Current != null && Application.Current.MainWindow != window)
                    owner = Application.Current.MainWindow;
                if (owner == null || !owner.IsVisible) return;
                var ownerContentRoot = owner.Content as UIElement;
                if (ownerContentRoot == null) return;
                var layer = AdornerLayer.GetAdornerLayer(ownerContentRoot);
                if (layer == null) return;
                var backdrop = new PopupBackdropAdorner(ownerContentRoot);
                layer.Add(backdrop);
                window.Closed += (sender, args) => layer.Remove(backdrop);
            };
        }
    }

    // Renders a subtle 40% dark overlay behind owned modal windows only.
    internal sealed class PopupBackdropAdorner : Adorner
    {
        private static readonly Brush DimBrush = new SolidColorBrush(Color.FromArgb(102, 13, 31, 52));
        public PopupBackdropAdorner(UIElement adorned) : base(adorned) { IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawRectangle(DimBrush, null, new Rect(AdornedElement.RenderSize));
        }
    }
}
