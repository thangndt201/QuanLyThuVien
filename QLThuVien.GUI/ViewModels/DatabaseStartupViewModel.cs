using System.Threading.Tasks;
using QLThuVien.BUS.CoSoDuLieu;

namespace QLThuVien.GUI.ViewModels.CoSoDuLieu
{
    internal class DatabaseStartupViewModel
    {
        public Task<string> PrepareAsync()
        {
            return Task.Run(() =>
            {
                string message;
                return new DatabaseBUS().KiemTraKetNoi(out message) ? null : message;
            });
        }
    }
}
