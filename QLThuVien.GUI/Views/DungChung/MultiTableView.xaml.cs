using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace QLThuVien.GUI.Views.DungChung
{
    public partial class MultiTableView : UserControl
    {
        public class TableItem
        {
            public string Title { get; set; }
            public string Table { get; set; }
            public override string ToString() => Title;
        }

        private readonly List<TableItem> _items;

        public MultiTableView(string title, params TableItem[] items)
        {
            InitializeComponent();
            TxtTitle.Text = title;
            _items = items.ToList();
            CboTables.ItemsSource = _items;
            if (_items.Count > 0) CboTables.SelectedIndex = 0;
        }

        private void CboTables_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = CboTables.SelectedItem as TableItem;
            if (item != null) Host.Content = new GenericCrudView(item.Title, item.Table);
        }
    }
}
