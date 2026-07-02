using System.ComponentModel.DataAnnotations;

namespace EventTicket.Models
{
    public class DashboardViewModel
    {
        public int TongSoSuKien { get; set; }
        public int TongSoVeDaBan { get; set; }
        public decimal TongDoanhThu { get; set; }
        public decimal TyLeThamDuTrungBinh { get; set; }

        public List<BaoCaoDoanhThuTongHop> DoanhThuTongHop { get; set; } = new();
        public List<TocDoBanVeTheoGio> TocDoBanVeData { get; set; } = new();
        public List<TyLeThamDuShowUpRate> ShowUpRateData { get; set; } = new();
        public List<TyLeChuyenDoi> ConversionRateData { get; set; } = new();
    }

    public class EventDetailViewModel
    {
        public SuKien Event { get; set; } = null!;
        public DiaDiem? Location { get; set; }
        public List<HangVe> TicketTypes { get; set; } = new();
    }

    public class BookingViewModel
    {
        public int MaSuKien { get; set; }
        public int MaHangVe { get; set; }
        public int SoLuong { get; set; }
        public int? MaGhe { get; set; }
        public decimal TongTien { get; set; }
    }

    public class PaymentConfirmationViewModel
    {
        public int MaDonHang { get; set; }
        public int MaKhachHang { get; set; }
        public List<ChiTietDonHang> ChiTiet { get; set; } = new();
        public decimal TongTien { get; set; }
        public SuKien? SuKien { get; set; }
    }

    public class TicketViewModel
    {
        public int MaVe { get; set; }
        public string MaQR { get; set; } = string.Empty;
        public string? QRCodeImage { get; set; }
        public SuKien? SuKien { get; set; }
        public HangVe? HangVe { get; set; }
        public Ghe? Ghe { get; set; }
        public string TrangThaiVe { get; set; } = string.Empty;
        public DateTime NgayPhatHanh { get; set; }
    }

    public class CheckInResultViewModel
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public Ve? Ticket { get; set; }
        public SuKien? Event { get; set; }
        public HangVe? TicketType { get; set; }
    }

    public class SeatMapViewModel
    {
        public int MaSuKien { get; set; }
        public SuKien? SuKien { get; set; }
        public List<KhuVucGhe> Areas { get; set; } = new();
        public Dictionary<int, List<Ghe>> SeatsByArea { get; set; } = new();
    }

    public class StatisticsViewModel
    {
        public int TotalEvents { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageShowUpRate { get; set; }
    }

    public class TicketTypeIndexViewModel
    {
        public List<HangVe> TicketTypes { get; set; } = new();
        public List<SuKien> Events { get; set; } = new();
        public int SelectedEventId { get; set; }
    }

    public class AdminAccountsViewModel
    {
        public List<TaiKhoan> Accounts { get; set; } = new();
        public List<VaiTro> Roles { get; set; } = new();
    }

    public class OrganizationViewModel
    {
        public TaiKhoan Account { get; set; } = null!;
        public int EventCount { get; set; }
    }

    public class BookingSeatViewModel
    {
        public List<SuKien> Events { get; set; } = new();
        public int? SelectedEventId { get; set; }
        public SuKien? SelectedEvent { get; set; }
        public List<SeatAreaBookingViewModel> Areas { get; set; } = new();
    }

    public class SeatAreaBookingViewModel
    {
        public int MaKhuVuc { get; set; }
        public string TenKhuVuc { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public int TongSoGhe { get; set; }
        public int SoGheTrong { get; set; }
        public int SoGheDaDat { get; set; }
        public int SoGheKhoa { get; set; }
        public string? TenHangVe { get; set; }
        public int? MaHangVe { get; set; }
        public decimal? GiaVe { get; set; }
        public int SoLuongConLai { get; set; }
        public List<SeatItemViewModel> Seats { get; set; } = new();
    }

    public class SeatItemViewModel
    {
        public int MaGhe { get; set; }
        public string SoGhe { get; set; } = string.Empty;
        public string TrangThaiGhe { get; set; } = string.Empty;
        public int? MaHangVe { get; set; }
        public string? TenHangVe { get; set; }
        public decimal? GiaVe { get; set; }
        public bool CoTheDat { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        public string MatKhau { get; set; } = string.Empty;
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn loại tài khoản")]
        public string LoaiTaiKhoan { get; set; } = "Khách hàng";

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [StringLength(150)]
        public string? TenToChuc { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string Email { get; set; } = string.Empty;

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3 đến 50 ký tự")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string MatKhau { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("MatKhau", ErrorMessage = "Mật khẩu và xác nhận mật khẩu không khớp")]
        public string XacNhanMatKhau { get; set; } = string.Empty;
    }
}
