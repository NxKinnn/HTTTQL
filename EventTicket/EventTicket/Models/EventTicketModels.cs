namespace EventTicket.Models
{
    public class VaiTro
    {
        public int MaVaiTro { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string? MoTa { get; set; }
    }

    public class TaiKhoan
    {
        public int MaTaiKhoan { get; set; }
        public int MaVaiTro { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string? TenToChuc { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
        public int? MaTaiKhoanQuanLy { get; set; }
        public string TrangThai { get; set; } = "Hoạt động";
        public DateTime NgayTao { get; set; }

        // Navigation properties
        public virtual VaiTro? VaiTroNavigation { get; set; }
    }

    public class DiaDiem
    {
        public int MaDiaDiem { get; set; }
        public string TenDiaDiem { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public int SucChua { get; set; }
    }

    public class SuKien
    {
        public int MaSuKien { get; set; }
        public int MaDonViToChuc { get; set; }
        public int MaDiaDiem { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime ThoiGianKetThuc { get; set; }
        public string TrangThai { get; set; } = "Mở bán";
        public DateTime NgayTao { get; set; }

        // Navigation properties
        public virtual DiaDiem? MaDiaDiemNavigation { get; set; }
        public virtual TaiKhoan? DonViToChucNavigation { get; set; }
    }

    public class KhuVucGhe
    {
        public int MaKhuVuc { get; set; }
        public int MaSuKien { get; set; }
        public string TenKhuVuc { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public int SoLuongGhe { get; set; }

        // Navigation properties
        public virtual SuKien? SuKienNavigation { get; set; }
    }

    public class Ghe
    {
        public int MaGhe { get; set; }
        public int MaKhuVuc { get; set; }
        public string SoGhe { get; set; } = string.Empty;
        public string? HangGhe { get; set; }
        public string TrangThaiGhe { get; set; } = "Trống";

        // Navigation properties
        public virtual KhuVucGhe? KhuVucGheNavigation { get; set; }
    }

    public class HangVe
    {
        public int MaHangVe { get; set; }
        public int MaSuKien { get; set; }
        public int? MaKhuVuc { get; set; }
        public string TenHangVe { get; set; } = string.Empty;
        public decimal GiaVe { get; set; }
        public int SoLuongGioiHan { get; set; }
        public int SoLuongDaBan { get; set; }
        public DateTime? ThoiGianMoBan { get; set; }
        public DateTime? ThoiGianKetThucBan { get; set; }
        public string? MoTa { get; set; }

        // Navigation properties
        public virtual SuKien? MaSuKienNavigation { get; set; }
    }

    public class LuotQuantamSuKien
    {
        public int MaLuotQuanTam { get; set; }
        public int MaSuKien { get; set; }
        public int? MaTaiKhoan { get; set; }
        public string? EmailKhach { get; set; }
        public string? NguonTruyCap { get; set; }
        public DateTime ThoiGianQuanTam { get; set; }
    }

    public class DonHang
    {
        public int MaDonHang { get; set; }
        public int MaKhachHang { get; set; }
        public int MaSuKien { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThaiDon { get; set; } = "Chưa thanh toán";

        // Navigation properties
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public virtual SuKien? SuKienNavigation { get; set; }
    }

    public class ChiTietDonHang
    {
        public int MaCTDH { get; set; }
        public int MaDonHang { get; set; }
        public int MaHangVe { get; set; }
        public int? MaGhe { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal? ThanhTien { get; set; }

        // Navigation properties
        public virtual HangVe? HangVeNavigation { get; set; }
    }

    public class ThanhToan
    {
        public int MaThanhToan { get; set; }
        public int MaDonHang { get; set; }
        public string PhuongThuc { get; set; } = string.Empty;
        public decimal SoTien { get; set; }
        public string TrangThaiThanhToan { get; set; } = string.Empty;
        public string? MaGiaoDich { get; set; }
        public DateTime? ThoiGianThanhToan { get; set; }
    }

    public class Ve
    {
        public int MaVe { get; set; }
        public int MaDonHang { get; set; }
        public int MaCTDH { get; set; }
        public int MaHangVe { get; set; }
        public int? MaGhe { get; set; }
        public string MaQR { get; set; } = string.Empty;
        public string TrangThaiVe { get; set; } = "Chưa sử dụng";
        public DateTime NgayPhatHanh { get; set; }

        // Navigation properties
        public virtual DonHang? DonHang { get; set; }
        public virtual HangVe? HangVe { get; set; }
        public virtual Ghe? Ghe { get; set; }
        public virtual ChiTietDonHang? ChiTietDonHang { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public virtual DonHang? MaDonHangNavigation { get => DonHang; set => DonHang = value; }
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public virtual HangVe? MaHangVeNavigation { get => HangVe; set => HangVe = value; }
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public virtual Ghe? MaGheNavigation { get => Ghe; set => Ghe = value; }
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public virtual ChiTietDonHang? ChiTietDonHangNavigation { get => ChiTietDonHang; set => ChiTietDonHang = value; }
    }

    public class SoatVe
    {
        public int MaSoatVe { get; set; }
        public int? MaVe { get; set; }
        public int MaNhanVien { get; set; }
        public string MaQRQuet { get; set; } = string.Empty;
        public DateTime ThoiGianQuet { get; set; }
        public string KetQua { get; set; } = string.Empty;
        public string? GhiChu { get; set; }

        // Navigation properties
        public virtual Ve? MaVeNavigation { get; set; }
    }

    // View Models for MIS Dashboard
    public class BaoCaoDoanhThuTongHop
    {
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public int SoDonThanhCong { get; set; }
        public int SoVeDaBan { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class TocDoBanVeTheoGio
    {
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public DateTime? MocThoiGian { get; set; }
        public int? SoVeBanRa { get; set; }
        public decimal? DoanhThuUocTinh { get; set; }
    }

    public class TyLeThamDuShowUpRate
    {
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public int SoVeDaBan { get; set; }
        public int SoVeDaSuDung { get; set; }
        public decimal? TyLeThamDuPhanTram { get; set; }
    }

    public class TyLeChuyenDoi
    {
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public int SoNguoiQuanTam { get; set; }
        public int SoKhachMua { get; set; }
        public decimal? TyLeChuyenDoiPhanTram { get; set; }
    }

    public class VeCuaKhachHang
    {
        public int MaVe { get; set; }
        public int MaDonHang { get; set; }
        public int MaKhachHang { get; set; }
        public string TenKhachHang { get; set; } = string.Empty;
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public int MaHangVe { get; set; }
        public string TenHangVe { get; set; } = string.Empty;
        public decimal GiaVe { get; set; }
        public int? MaGhe { get; set; }
        public string? SoGhe { get; set; }
        public int? MaKhuVuc { get; set; }
        public string? TenKhuVuc { get; set; }
        public string MaQR { get; set; } = string.Empty;
        public string TrangThaiVe { get; set; } = string.Empty;
        public DateTime NgayPhatHanh { get; set; }
        public DateTime NgayDat { get; set; }
        public string TrangThaiThanhToan { get; set; } = string.Empty;
        public string? MaGiaoDich { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public DateTime ThoiGianBatDau { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string TenDiaDiem { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string DiaChi { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string QrImageBase64 { get; set; } = string.Empty;
    }

    public class SoDoGheDatVe
    {
        public int MaSuKien { get; set; }
        public string TenSuKien { get; set; } = string.Empty;
        public int MaKhuVuc { get; set; }
        public string TenKhuVuc { get; set; } = string.Empty;
        public string? MoTaKhuVuc { get; set; }
        public int MaGhe { get; set; }
        public string SoGhe { get; set; } = string.Empty;
        public string? HangGhe { get; set; }
        public string TrangThaiGhe { get; set; } = string.Empty;
        public int? MaHangVe { get; set; }
        public string? TenHangVe { get; set; }
        public decimal? GiaVe { get; set; }
        public int? SoLuongGioiHan { get; set; }
        public int? SoLuongDaBan { get; set; }
        public int? SoLuongConLai { get; set; }
    }

    public class DanhSachTaiKhoan
    {
        public int MaTaiKhoan { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string? TenToChuc { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
        public int MaVaiTro { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string? NguoiQuanLy { get; set; }
    }
}
