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

namespace QLThuVien.GUI.Views.QuanLySach
{
    internal sealed class ImportBookSelectionRow : INotifyPropertyChanged
    {
        private bool _selected;
        private string _quantity = "1";
        private string _price = "";
        private string _quantityError = "";
        private string _priceError = "";

        public int DauSachId { get; set; }
        public string TieuDe { get; set; }
        public string ISBN { get; set; }
        public string TacGia { get; set; }
        public event PropertyChangedEventHandler PropertyChanged;
        private void Changed(string name)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
        public bool IsSelected
        {
            get { return _selected; }
            set { if (_selected == value) return; _selected = value;
                if (!_selected) { QuantityError = ""; PriceError = ""; }
                Changed("IsSelected"); Changed("CanEdit"); Changed("ThanhTienText"); }
        }
        public bool CanEdit { get { return IsSelected; } }
        public string SoLuongText
        {
            get { return _quantity; }
            set { if (_quantity == value) return; _quantity = value;
                if (ChonDauSachWindow.TryQuantity(_quantity, out _)) QuantityError = "";
                Changed("SoLuongText"); Changed("ThanhTienText"); }
        }
        public string DonGiaText
        {
            get { return _price; }
            set { if (_price == value) return; _price = value;
                decimal validPrice;
                if (ChonDauSachWindow.TryMoney(_price, out validPrice) && validPrice >= 0) PriceError = "";
                Changed("DonGiaText"); Changed("ThanhTienText"); }
        }
        public string QuantityError
        {
            get { return _quantityError; }
            set { if (_quantityError == value) return; _quantityError = value;
                Changed("QuantityError"); Changed("HasQuantityError"); }
        }
        public string PriceError
        {
            get { return _priceError; }
            set { if (_priceError == value) return; _priceError = value;
                Changed("PriceError"); Changed("HasPriceError"); }
        }
        public bool HasQuantityError { get { return !string.IsNullOrEmpty(QuantityError); } }
        public bool HasPriceError { get { return !string.IsNullOrEmpty(PriceError); } }
        public string ThanhTienText
        {
            get
            {
                if (!IsSelected) return "—";
                int quantity; decimal price;
                if (!ChonDauSachWindow.TryQuantity(SoLuongText, out quantity) ||
                    !ChonDauSachWindow.TryMoney(DonGiaText, out price) || price < 0)
                    return "Chưa đủ dữ liệu";
                try { return SachUi.Money(quantity * price); }
                catch (OverflowException) { return "Giá trị vượt giới hạn"; }
            }
        }
    }
}
