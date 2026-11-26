using System;
using System.Collections.Generic;
using QLThuVien.BUS.DungChung;
using QLThuVien.DAL.BaoCaoThongKe;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.ET.DungChung;

namespace QLThuVien.BUS.BaoCaoThongKe
{
    public class BaoCaoBUS
    {
        private readonly BaoCaoDAL _dal=new BaoCaoDAL();

        public DuLieuBaoCao Load(BoLocBaoCao filter)
        {
            Normalize(filter);
            return _dal.Load(filter);
        }

        public DuLieuXuatBaoCao Export(BoLocBaoCao filter)
        {
            Normalize(filter);
            return _dal.Export(filter);
        }

        public List<LookupItem> LayTheLoai(){return _dal.LayTheLoai();}
        public List<string> LayKhuVuc(){return _dal.LayKhuVuc();}
        public List<int> LayTang(){return _dal.LayTang();}

        private static void Normalize(BoLocBaoCao filter)
        {
            if(filter==null)throw new ArgumentNullException("filter");
            if(filter.TuNgay.HasValue&&filter.DenNgay.HasValue&&filter.TuNgay.Value.Date>filter.DenNgay.Value.Date)
                throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            filter.SearchText=(filter.SearchText??string.Empty).Trim();
            filter.KhuVuc=(filter.KhuVuc??string.Empty).Trim();
            filter.PageNumber=QuyTacPhanTrang.NormalizePageNumber(filter.PageNumber);
            filter.PageSize=QuyTacPhanTrang.NormalizePageSize(filter.PageSize);
            if(filter.ReportCode==MaBaoCao.Inventory)
            {
                if(filter.TrangThai<0||filter.TrangThai>5)filter.TrangThai=0;
                if(filter.Tang.HasValue&&(filter.Tang.Value<1||filter.Tang.Value>20))filter.Tang=null;
            }
            else if(filter.ReportCode==MaBaoCao.Circulation)
            {
                if(filter.TrangThai<0||filter.TrangThai>3)filter.TrangThai=0;
                if(filter.Phu<0||filter.Phu>4)filter.Phu=0;
            }
            else if(filter.ReportCode==MaBaoCao.Penalty)
            {
                if(filter.TrangThai<0||filter.TrangThai>2)filter.TrangThai=0;
                if(filter.Phu<0||filter.Phu>4)filter.Phu=0;
            }
            else if(filter.ReportCode==MaBaoCao.Reader)
            {
                if(filter.TrangThai!=-1&&filter.TrangThai!=0&&filter.TrangThai!=1)filter.TrangThai=-1;
                if(filter.Phu!=-1&&filter.Phu!=0&&filter.Phu!=1)filter.Phu=-1;
                if(filter.CoSachDangMuon!=-1&&filter.CoSachDangMuon!=0&&filter.CoSachDangMuon!=1)filter.CoSachDangMuon=-1;
                if(filter.CoPhatChuaThanhToan!=-1&&filter.CoPhatChuaThanhToan!=0&&filter.CoPhatChuaThanhToan!=1)filter.CoPhatChuaThanhToan=-1;
                filter.TuNgay=null;filter.DenNgay=null;
            }
            else if(filter.ReportCode==MaBaoCao.Acquisition)
            {
                filter.TrangThai=0;filter.Phu=0;filter.TheLoaiId=null;filter.KhuVuc=string.Empty;filter.Tang=null;
            }
            else throw new ArgumentException("Loại báo cáo không hợp lệ.");
        }
    }
}
