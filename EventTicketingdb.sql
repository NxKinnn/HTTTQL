
IF DB_ID(N'EventTicketingDB') IS NOT NULL
BEGIN
    ALTER DATABASE EventTicketingDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE EventTicketingDB;
END
GO

CREATE DATABASE EventTicketingDB;
GO

USE EventTicketingDB;
GO

/* =========================================================
   1. BẢNG VAI TRÒ
   ========================================================= */

CREATE TABLE VAITRO (
    MaVaiTro INT IDENTITY(1,1) PRIMARY KEY,
    TenVaiTro NVARCHAR(50) NOT NULL UNIQUE,
    MoTa NVARCHAR(255)
);
GO

/* =========================================================
   2. BẢNG TÀI KHOẢN
   Dùng cho đăng ký / đăng nhập / phân quyền.
   Không cần tạo bảng DANGNHAP hoặc DANGKY riêng.
   ========================================================= */

CREATE TABLE TAIKHOAN (
    MaTaiKhoan INT IDENTITY(1,1) PRIMARY KEY,
    MaVaiTro INT NOT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    TenToChuc NVARCHAR(150) NULL,
    Email VARCHAR(100) NOT NULL UNIQUE,
    SoDienThoai VARCHAR(15) NULL,
    TenDangNhap VARCHAR(50) NOT NULL UNIQUE,
    MatKhau NVARCHAR(255) NOT NULL,
    MaTaiKhoanQuanLy INT NULL,
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'Hoạt động',
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_TAIKHOAN_VAITRO 
        FOREIGN KEY (MaVaiTro) REFERENCES VAITRO(MaVaiTro),

    CONSTRAINT FK_TAIKHOAN_QUANLY 
        FOREIGN KEY (MaTaiKhoanQuanLy) REFERENCES TAIKHOAN(MaTaiKhoan),

    CONSTRAINT CK_TAIKHOAN_TRANGTHAI 
        CHECK (TrangThai IN (N'Hoạt động', N'Khóa'))
);
GO

/* =========================================================
   3. BẢNG ĐỊA ĐIỂM
   ========================================================= */

CREATE TABLE DIADIEM (
    MaDiaDiem INT IDENTITY(1,1) PRIMARY KEY,
    TenDiaDiem NVARCHAR(150) NOT NULL,
    DiaChi NVARCHAR(255) NOT NULL,
    SucChua INT NOT NULL,

    CONSTRAINT CK_DIADIEM_SUCCHUA 
        CHECK (SucChua > 0)
);
GO

/* =========================================================
   4. BẢNG SỰ KIỆN
   ========================================================= */

CREATE TABLE SUKIEN (
    MaSuKien INT IDENTITY(1,1) PRIMARY KEY,
    MaDonViToChuc INT NOT NULL,
    MaDiaDiem INT NOT NULL,
    TenSuKien NVARCHAR(200) NOT NULL,
    MoTa NVARCHAR(MAX) NULL,
    ThoiGianBatDau DATETIME NOT NULL,
    ThoiGianKetThuc DATETIME NOT NULL,
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'Nháp',
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_SUKIEN_DONVITOCHUC 
        FOREIGN KEY (MaDonViToChuc) REFERENCES TAIKHOAN(MaTaiKhoan),

    CONSTRAINT FK_SUKIEN_DIADIEM 
        FOREIGN KEY (MaDiaDiem) REFERENCES DIADIEM(MaDiaDiem),

    CONSTRAINT CK_SUKIEN_THOIGIAN 
        CHECK (ThoiGianKetThuc > ThoiGianBatDau),

    CONSTRAINT CK_SUKIEN_TRANGTHAI 
        CHECK (TrangThai IN (N'Nháp', N'Mở bán', N'Dừng bán', N'Đã kết thúc', N'Hủy'))
);
GO

/* =========================================================
   5. BẢNG KHU VỰC GHẾ
   Ví dụ: Khu VIP, Khu Standard, Khu A, Khu B
   ========================================================= */

CREATE TABLE KHUVUCGHE (
    MaKhuVuc INT IDENTITY(1,1) PRIMARY KEY,
    MaSuKien INT NOT NULL,
    TenKhuVuc NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(255) NULL,
    SoLuongGhe INT NOT NULL DEFAULT 0,

    CONSTRAINT FK_KHUVUCGHE_SUKIEN 
        FOREIGN KEY (MaSuKien) REFERENCES SUKIEN(MaSuKien),

    CONSTRAINT CK_KHUVUCGHE_SOLUONG 
        CHECK (SoLuongGhe >= 0),

    CONSTRAINT UQ_KHUVUCGHE_SUKIEN_TEN 
        UNIQUE (MaSuKien, TenKhuVuc)
);
GO

/* =========================================================
   6. BẢNG GHẾ
   ========================================================= */

CREATE TABLE GHE (
    MaGhe INT IDENTITY(1,1) PRIMARY KEY,
    MaKhuVuc INT NOT NULL,
    SoGhe NVARCHAR(20) NOT NULL,
    HangGhe NVARCHAR(20) NULL,
    TrangThaiGhe NVARCHAR(30) NOT NULL DEFAULT N'Trống',

    CONSTRAINT FK_GHE_KHUVUCGHE 
        FOREIGN KEY (MaKhuVuc) REFERENCES KHUVUCGHE(MaKhuVuc),

    CONSTRAINT CK_GHE_TRANGTHAI 
        CHECK (TrangThaiGhe IN (N'Trống', N'Đã đặt', N'Khóa')),

    CONSTRAINT UQ_GHE_KHUVUC_SOGHE 
        UNIQUE (MaKhuVuc, SoGhe)
);
GO

/* =========================================================
   7. BẢNG HẠNG VÉ
   Ví dụ: VIP, Early Bird, Standard
   MaKhuVuc dùng để tự suy ra giá/hạng vé khi khách chọn ghế.
   ========================================================= */

CREATE TABLE HANGVE (
    MaHangVe INT IDENTITY(1,1) PRIMARY KEY,
    MaSuKien INT NOT NULL,
    MaKhuVuc INT NULL,
    TenHangVe NVARCHAR(100) NOT NULL,
    GiaVe DECIMAL(18,2) NOT NULL,
    SoLuongGioiHan INT NOT NULL,
    SoLuongDaBan INT NOT NULL DEFAULT 0,
    ThoiGianMoBan DATETIME NULL,
    ThoiGianKetThucBan DATETIME NULL,
    MoTa NVARCHAR(255) NULL,

    CONSTRAINT FK_HANGVE_SUKIEN 
        FOREIGN KEY (MaSuKien) REFERENCES SUKIEN(MaSuKien),

    CONSTRAINT FK_HANGVE_KHUVUCGHE 
        FOREIGN KEY (MaKhuVuc) REFERENCES KHUVUCGHE(MaKhuVuc),

    CONSTRAINT CK_HANGVE_GIAVE 
        CHECK (GiaVe >= 0),

    CONSTRAINT CK_HANGVE_SOLUONG 
        CHECK (SoLuongGioiHan > 0 AND SoLuongDaBan >= 0 AND SoLuongDaBan <= SoLuongGioiHan),

    CONSTRAINT CK_HANGVE_THOIGIANBAN 
        CHECK (
            ThoiGianMoBan IS NULL 
            OR ThoiGianKetThucBan IS NULL 
            OR ThoiGianKetThucBan > ThoiGianMoBan
        ),

    CONSTRAINT UQ_HANGVE_SUKIEN_TEN 
        UNIQUE (MaSuKien, TenHangVe)
);
GO

/* =========================================================
   8. BẢNG LƯỢT QUAN TÂM SỰ KIỆN
   Dùng cho MIS: tính tỷ lệ chuyển đổi
   ========================================================= */

CREATE TABLE LUOTQUANTAM_SUKIEN (
    MaLuotQuanTam INT IDENTITY(1,1) PRIMARY KEY,
    MaSuKien INT NOT NULL,
    MaTaiKhoan INT NULL,
    EmailKhach VARCHAR(100) NULL,
    NguonTruyCap NVARCHAR(100) NULL,
    ThoiGianQuanTam DATETIME NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_LUOTQUANTAM_SUKIEN 
        FOREIGN KEY (MaSuKien) REFERENCES SUKIEN(MaSuKien),

    CONSTRAINT FK_LUOTQUANTAM_TAIKHOAN 
        FOREIGN KEY (MaTaiKhoan) REFERENCES TAIKHOAN(MaTaiKhoan)
);
GO

/* =========================================================
   9. BẢNG ĐƠN HÀNG
   ========================================================= */

CREATE TABLE DONHANG (
    MaDonHang INT IDENTITY(1,1) PRIMARY KEY,
    MaKhachHang INT NOT NULL,
    MaSuKien INT NOT NULL,
    NgayDat DATETIME NOT NULL DEFAULT GETDATE(),
    TongTien DECIMAL(18,2) NOT NULL DEFAULT 0,
    TrangThaiDon NVARCHAR(30) NOT NULL DEFAULT N'Chờ thanh toán',

    CONSTRAINT FK_DONHANG_KHACHHANG 
        FOREIGN KEY (MaKhachHang) REFERENCES TAIKHOAN(MaTaiKhoan),

    CONSTRAINT FK_DONHANG_SUKIEN 
        FOREIGN KEY (MaSuKien) REFERENCES SUKIEN(MaSuKien),

    CONSTRAINT CK_DONHANG_TONGTIEN 
        CHECK (TongTien >= 0),

    CONSTRAINT CK_DONHANG_TRANGTHAI 
        CHECK (TrangThaiDon IN (N'Chờ thanh toán', N'Đã thanh toán', N'Đã hủy'))
);
GO

/* =========================================================
   10. BẢNG CHI TIẾT ĐƠN HÀNG
   ThanhTien là computed column, EF Core không được insert trực tiếp vào cột này.
   ========================================================= */

CREATE TABLE CHITIETDONHANG (
    MaCTDH INT IDENTITY(1,1) PRIMARY KEY,
    MaDonHang INT NOT NULL,
    MaHangVe INT NOT NULL,
    MaGhe INT NULL,
    SoLuong INT NOT NULL DEFAULT 1,
    DonGia DECIMAL(18,2) NOT NULL,
    ThanhTien AS (SoLuong * DonGia) PERSISTED,

    CONSTRAINT FK_CTDH_DONHANG 
        FOREIGN KEY (MaDonHang) REFERENCES DONHANG(MaDonHang),

    CONSTRAINT FK_CTDH_HANGVE 
        FOREIGN KEY (MaHangVe) REFERENCES HANGVE(MaHangVe),

    CONSTRAINT FK_CTDH_GHE 
        FOREIGN KEY (MaGhe) REFERENCES GHE(MaGhe),

    CONSTRAINT CK_CTDH_SOLUONG 
        CHECK (SoLuong > 0),

    CONSTRAINT CK_CTDH_DONGIA 
        CHECK (DonGia >= 0)
);
GO

/* =========================================================
   11. BẢNG THANH TOÁN
   ========================================================= */

CREATE TABLE THANHTOAN (
    MaThanhToan INT IDENTITY(1,1) PRIMARY KEY,
    MaDonHang INT NOT NULL UNIQUE,
    PhuongThuc NVARCHAR(50) NOT NULL,
    SoTien DECIMAL(18,2) NOT NULL,
    TrangThaiThanhToan NVARCHAR(30) NOT NULL DEFAULT N'Chờ thanh toán',
    MaGiaoDich NVARCHAR(100) NULL,
    ThoiGianThanhToan DATETIME NULL,

    CONSTRAINT FK_THANHTOAN_DONHANG 
        FOREIGN KEY (MaDonHang) REFERENCES DONHANG(MaDonHang),

    CONSTRAINT CK_THANHTOAN_SOTIEN 
        CHECK (SoTien >= 0),

    CONSTRAINT CK_THANHTOAN_TRANGTHAI 
        CHECK (TrangThaiThanhToan IN (N'Chờ thanh toán', N'Thành công', N'Thất bại', N'Hoàn tiền'))
);
GO

CREATE UNIQUE INDEX UX_THANHTOAN_MAGIAODICH_NOTNULL
ON THANHTOAN(MaGiaoDich)
WHERE MaGiaoDich IS NOT NULL;
GO

/* =========================================================
   12. BẢNG VÉ
   MaQR lưu chuỗi QR, không lưu ảnh QR trong database.
   Ảnh QR để C#/web sinh ra từ MaQR.
   ========================================================= */

CREATE TABLE VE (
    MaVe INT IDENTITY(1,1) PRIMARY KEY,
    MaDonHang INT NOT NULL,
    MaCTDH INT NOT NULL,
    MaHangVe INT NOT NULL,
    MaGhe INT NULL,
    MaQR NVARCHAR(120) NOT NULL UNIQUE,
    TrangThaiVe NVARCHAR(30) NOT NULL DEFAULT N'Chưa sử dụng',
    NgayPhatHanh DATETIME NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_VE_DONHANG 
        FOREIGN KEY (MaDonHang) REFERENCES DONHANG(MaDonHang),

    CONSTRAINT FK_VE_CTDH 
        FOREIGN KEY (MaCTDH) REFERENCES CHITIETDONHANG(MaCTDH),

    CONSTRAINT FK_VE_HANGVE 
        FOREIGN KEY (MaHangVe) REFERENCES HANGVE(MaHangVe),

    CONSTRAINT FK_VE_GHE 
        FOREIGN KEY (MaGhe) REFERENCES GHE(MaGhe),

    CONSTRAINT CK_VE_TRANGTHAI 
        CHECK (TrangThaiVe IN (N'Chưa sử dụng', N'Đã sử dụng', N'Đã hủy'))
);
GO

-- Một ghế chỉ được phát hành một vé. Với vé không chọn ghế thì MaGhe NULL nên vẫn cho nhiều vé.
CREATE UNIQUE INDEX UX_VE_MAGHE_NOTNULL
ON VE(MaGhe)
WHERE MaGhe IS NOT NULL;
GO

/* =========================================================
   13. BẢNG SOÁT VÉ
   Lưu lịch sử quét QR tại cửa
   ========================================================= */

CREATE TABLE SOATVE (
    MaSoatVe INT IDENTITY(1,1) PRIMARY KEY,
    MaVe INT NULL,
    MaNhanVien INT NOT NULL,
    MaQRQuet NVARCHAR(120) NOT NULL,
    ThoiGianQuet DATETIME NOT NULL DEFAULT GETDATE(),
    KetQua NVARCHAR(50) NOT NULL,
    GhiChu NVARCHAR(255) NULL,

    CONSTRAINT FK_SOATVE_VE 
        FOREIGN KEY (MaVe) REFERENCES VE(MaVe),

    CONSTRAINT FK_SOATVE_NHANVIEN 
        FOREIGN KEY (MaNhanVien) REFERENCES TAIKHOAN(MaTaiKhoan),

    CONSTRAINT CK_SOATVE_KETQUA 
        CHECK (KetQua IN (N'Hợp lệ', N'Vé đã sử dụng', N'Không hợp lệ', N'Vé đã hủy'))
);
GO

/* =========================================================
   TRIGGER: TỰ CẬP NHẬT TỔNG TIỀN ĐƠN HÀNG
   ========================================================= */

CREATE OR ALTER TRIGGER TRG_CapNhatTongTien_DonHang
ON CHITIETDONHANG
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH DanhSachDon AS (
        SELECT MaDonHang FROM inserted
        UNION
        SELECT MaDonHang FROM deleted
    )
    UPDATE dh
    SET TongTien = ISNULL((
        SELECT SUM(ct.ThanhTien)
        FROM CHITIETDONHANG ct
        WHERE ct.MaDonHang = dh.MaDonHang
    ), 0)
    FROM DONHANG dh
    INNER JOIN DanhSachDon ds ON dh.MaDonHang = ds.MaDonHang;
END;
GO

/* =========================================================
   PROCEDURE: ĐĂNG KÝ TÀI KHOẢN KHÁCH HÀNG
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_DangKyKhachHang
    @HoTen NVARCHAR(100),
    @Email VARCHAR(100),
    @SoDienThoai VARCHAR(15) = NULL,
    @TenDangNhap VARCHAR(50),
    @MatKhau NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MaVaiTroKhachHang INT;
    DECLARE @MaTaiKhoanMoi INT;

    SELECT @MaVaiTroKhachHang = MaVaiTro
    FROM VAITRO
    WHERE TenVaiTro = N'Khách hàng';

    IF @MaVaiTroKhachHang IS NULL
        THROW 51001, N'Không tìm thấy vai trò Khách hàng.', 1;

    IF EXISTS (SELECT 1 FROM TAIKHOAN WHERE Email = @Email)
        THROW 51002, N'Email đã được sử dụng.', 1;

    IF EXISTS (SELECT 1 FROM TAIKHOAN WHERE TenDangNhap = @TenDangNhap)
        THROW 51003, N'Tên đăng nhập đã tồn tại.', 1;

    INSERT INTO TAIKHOAN (
        MaVaiTro, HoTen, TenToChuc, Email, SoDienThoai,
        TenDangNhap, MatKhau, TrangThai
    )
    VALUES (
        @MaVaiTroKhachHang, @HoTen, NULL, @Email, @SoDienThoai,
        @TenDangNhap, @MatKhau, N'Hoạt động'
    );

    SET @MaTaiKhoanMoi = SCOPE_IDENTITY();

    SELECT 
        tk.MaTaiKhoan,
        tk.HoTen,
        tk.Email,
        tk.TenDangNhap,
        vt.MaVaiTro,
        vt.TenVaiTro
    FROM TAIKHOAN tk
    INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
    WHERE tk.MaTaiKhoan = @MaTaiKhoanMoi;
END;
GO

/* =========================================================
   PROCEDURE: ĐĂNG KÝ ĐƠN VỊ TỔ CHỨC
   Dùng nếu muốn cho ban tổ chức tự đăng ký.
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_DangKyDonViToChuc
    @HoTen NVARCHAR(100),
    @TenToChuc NVARCHAR(150),
    @Email VARCHAR(100),
    @SoDienThoai VARCHAR(15) = NULL,
    @TenDangNhap VARCHAR(50),
    @MatKhau NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MaVaiTroToChuc INT;
    DECLARE @MaTaiKhoanMoi INT;

    SELECT @MaVaiTroToChuc = MaVaiTro
    FROM VAITRO
    WHERE TenVaiTro = N'Đơn vị tổ chức';

    IF @MaVaiTroToChuc IS NULL
        THROW 51004, N'Không tìm thấy vai trò Đơn vị tổ chức.', 1;

    IF EXISTS (SELECT 1 FROM TAIKHOAN WHERE Email = @Email)
        THROW 51005, N'Email đã được sử dụng.', 1;

    IF EXISTS (SELECT 1 FROM TAIKHOAN WHERE TenDangNhap = @TenDangNhap)
        THROW 51006, N'Tên đăng nhập đã tồn tại.', 1;

    INSERT INTO TAIKHOAN (
        MaVaiTro, HoTen, TenToChuc, Email, SoDienThoai,
        TenDangNhap, MatKhau, TrangThai
    )
    VALUES (
        @MaVaiTroToChuc, @HoTen, @TenToChuc, @Email, @SoDienThoai,
        @TenDangNhap, @MatKhau, N'Hoạt động'
    );

    SET @MaTaiKhoanMoi = SCOPE_IDENTITY();

    SELECT 
        tk.MaTaiKhoan,
        tk.HoTen,
        tk.TenToChuc,
        tk.Email,
        tk.TenDangNhap,
        vt.MaVaiTro,
        vt.TenVaiTro
    FROM TAIKHOAN tk
    INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
    WHERE tk.MaTaiKhoan = @MaTaiKhoanMoi;
END;
GO

/* =========================================================
   PROCEDURE: ĐĂNG NHẬP
   Mô phỏng đăng nhập bằng TenDangNhap + MatKhau.
   Với BTL, MatKhau để plaintext cho dễ demo.
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_DangNhap
    @TenDangNhap VARCHAR(50),
    @MatKhau NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM TAIKHOAN
        WHERE TenDangNhap = @TenDangNhap
          AND MatKhau = @MatKhau
          AND TrangThai = N'Hoạt động'
    )
        THROW 51007, N'Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.', 1;

    SELECT 
        tk.MaTaiKhoan,
        tk.HoTen,
        tk.TenToChuc,
        tk.Email,
        tk.SoDienThoai,
        tk.TenDangNhap,
        tk.TrangThai,
        vt.MaVaiTro,
        vt.TenVaiTro
    FROM TAIKHOAN tk
    INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
    WHERE tk.TenDangNhap = @TenDangNhap
      AND tk.MatKhau = @MatKhau
      AND tk.TrangThai = N'Hoạt động';
END;
GO

/* =========================================================
   PROCEDURE: XÁC NHẬN THANH TOÁN VÀ TẠO VÉ QR
   Dùng khi code đã tạo DONHANG + CHITIETDONHANG trước.
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_XacNhanThanhToanVaTaoVe
    @MaDonHang INT,
    @PhuongThuc NVARCHAR(50),
    @MaGiaoDich NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TongTien DECIMAL(18,2);
    DECLARE @MaSuKien INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @MaGiaoDich IS NULL
            SET @MaGiaoDich = CONCAT(N'GD-', LEFT(REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''), 12));

        SELECT 
            @TongTien = dh.TongTien,
            @MaSuKien = dh.MaSuKien
        FROM DONHANG dh WITH (UPDLOCK)
        WHERE dh.MaDonHang = @MaDonHang;

        IF @TongTien IS NULL
            THROW 50001, N'Không tìm thấy đơn hàng.', 1;

        IF EXISTS (SELECT 1 FROM VE WHERE MaDonHang = @MaDonHang)
            THROW 50002, N'Đơn hàng này đã được phát hành vé.', 1;

        IF NOT EXISTS (
            SELECT 1
            FROM DONHANG dh
            INNER JOIN TAIKHOAN tk ON dh.MaKhachHang = tk.MaTaiKhoan
            INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
            WHERE dh.MaDonHang = @MaDonHang
              AND vt.TenVaiTro = N'Khách hàng'
              AND tk.TrangThai = N'Hoạt động'
        )
            THROW 50003, N'Tài khoản đặt vé không phải khách hàng hợp lệ.', 1;

        IF NOT EXISTS (
            SELECT 1 FROM SUKIEN
            WHERE MaSuKien = @MaSuKien
              AND TrangThai = N'Mở bán'
        )
            THROW 50004, N'Sự kiện không ở trạng thái mở bán.', 1;

        IF EXISTS (
            SELECT 1
            FROM CHITIETDONHANG
            WHERE MaDonHang = @MaDonHang
              AND MaGhe IS NOT NULL
              AND SoLuong <> 1
        )
            THROW 50005, N'Nếu chọn ghế cụ thể thì mỗi dòng chi tiết chỉ được có số lượng là 1.', 1;

        IF EXISTS (
            SELECT 1
            FROM CHITIETDONHANG ct
            INNER JOIN GHE g WITH (UPDLOCK, HOLDLOCK) ON ct.MaGhe = g.MaGhe
            INNER JOIN KHUVUCGHE kv ON g.MaKhuVuc = kv.MaKhuVuc
            WHERE ct.MaDonHang = @MaDonHang
              AND ct.MaGhe IS NOT NULL
              AND (g.TrangThaiGhe <> N'Trống' OR kv.MaSuKien <> @MaSuKien)
        )
            THROW 50006, N'Ghế không hợp lệ, đã đặt, bị khóa hoặc không thuộc sự kiện.', 1;

        IF EXISTS (
            SELECT 1
            FROM CHITIETDONHANG ct
            INNER JOIN HANGVE hv ON ct.MaHangVe = hv.MaHangVe
            LEFT JOIN GHE g ON ct.MaGhe = g.MaGhe
            LEFT JOIN KHUVUCGHE kv ON g.MaKhuVuc = kv.MaKhuVuc
            WHERE ct.MaDonHang = @MaDonHang
              AND (
                    hv.MaSuKien <> @MaSuKien
                    OR (ct.MaGhe IS NOT NULL AND hv.MaKhuVuc IS NOT NULL AND hv.MaKhuVuc <> kv.MaKhuVuc)
                  )
        )
            THROW 50007, N'Hạng vé không khớp với sự kiện hoặc khu vực ghế.', 1;

        IF EXISTS (
            SELECT 1
            FROM CHITIETDONHANG ct
            INNER JOIN HANGVE hv ON ct.MaHangVe = hv.MaHangVe
            WHERE ct.MaDonHang = @MaDonHang
              AND (
                    (hv.ThoiGianMoBan IS NOT NULL AND hv.ThoiGianMoBan > GETDATE())
                    OR (hv.ThoiGianKetThucBan IS NOT NULL AND hv.ThoiGianKetThucBan < GETDATE())
                  )
        )
            THROW 50008, N'Hạng vé chưa mở bán hoặc đã kết thúc bán.', 1;

        IF EXISTS (
            SELECT 1
            FROM CHITIETDONHANG ct
            INNER JOIN HANGVE hv WITH (UPDLOCK, HOLDLOCK)
                ON ct.MaHangVe = hv.MaHangVe
            WHERE ct.MaDonHang = @MaDonHang
            GROUP BY hv.MaHangVe, hv.SoLuongGioiHan, hv.SoLuongDaBan
            HAVING hv.SoLuongDaBan + SUM(ct.SoLuong) > hv.SoLuongGioiHan
        )
            THROW 50009, N'Số lượng vé đặt vượt quá giới hạn vé còn lại.', 1;

        IF EXISTS (SELECT 1 FROM THANHTOAN WHERE MaDonHang = @MaDonHang)
        BEGIN
            UPDATE THANHTOAN
            SET PhuongThuc = @PhuongThuc,
                SoTien = @TongTien,
                TrangThaiThanhToan = N'Thành công',
                MaGiaoDich = @MaGiaoDich,
                ThoiGianThanhToan = GETDATE()
            WHERE MaDonHang = @MaDonHang;
        END
        ELSE
        BEGIN
            INSERT INTO THANHTOAN (
                MaDonHang, PhuongThuc, SoTien, 
                TrangThaiThanhToan, MaGiaoDich, ThoiGianThanhToan
            )
            VALUES (
                @MaDonHang, @PhuongThuc, @TongTien,
                N'Thành công', @MaGiaoDich, GETDATE()
            );
        END

        UPDATE hv
        SET hv.SoLuongDaBan = hv.SoLuongDaBan + t.TongSoLuong
        FROM HANGVE hv
        INNER JOIN (
            SELECT MaHangVe, SUM(SoLuong) AS TongSoLuong
            FROM CHITIETDONHANG
            WHERE MaDonHang = @MaDonHang
            GROUP BY MaHangVe
        ) t ON hv.MaHangVe = t.MaHangVe;

        ;WITH N AS (
            SELECT TOP (1000)
                ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS SoThuTu
            FROM sys.all_objects
        )
        INSERT INTO VE (
            MaDonHang, MaCTDH, MaHangVe, MaGhe, MaQR, TrangThaiVe
        )
        SELECT 
            @MaDonHang,
            ct.MaCTDH,
            ct.MaHangVe,
            ct.MaGhe,
            CONCAT(N'QR-', @MaDonHang, N'-', ct.MaCTDH, N'-', N.SoThuTu, N'-', REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N'')),
            N'Chưa sử dụng'
        FROM CHITIETDONHANG ct
        INNER JOIN N ON N.SoThuTu <= ct.SoLuong
        WHERE ct.MaDonHang = @MaDonHang;

        UPDATE g
        SET TrangThaiGhe = N'Đã đặt'
        FROM GHE g
        INNER JOIN CHITIETDONHANG ct ON g.MaGhe = ct.MaGhe
        WHERE ct.MaDonHang = @MaDonHang
          AND ct.MaGhe IS NOT NULL;

        UPDATE DONHANG
        SET TrangThaiDon = N'Đã thanh toán'
        WHERE MaDonHang = @MaDonHang;

        COMMIT TRANSACTION;

        SELECT 
            N'Thanh toán thành công và đã phát hành vé QR.' AS ThongBao,
            @MaDonHang AS MaDonHang,
            @MaGiaoDich AS MaGiaoDich;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO

/* =========================================================
   PROCEDURE: ĐẶT VÉ THEO GHẾ
   Dùng trực tiếp cho giao diện khách chọn sự kiện -> click ghế.
   Backend tự tìm hạng vé/giá dựa theo khu vực ghế.
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_DatVeTheoGhe
    @MaKhachHang INT,
    @MaSuKien INT,
    @MaGhe INT,
    @PhuongThuc NVARCHAR(50) = N'Thanh toán mô phỏng'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaKhuVuc INT;
    DECLARE @MaHangVe INT;
    DECLARE @GiaVe DECIMAL(18,2);
    DECLARE @MaDonHang INT;
    DECLARE @MaCTDH INT;
    DECLARE @MaVe INT;
    DECLARE @MaQR NVARCHAR(120);
    DECLARE @MaGiaoDich NVARCHAR(100);
    DECLARE @Now DATETIME = GETDATE();

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (
            SELECT 1
            FROM TAIKHOAN tk
            INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
            WHERE tk.MaTaiKhoan = @MaKhachHang
              AND vt.TenVaiTro = N'Khách hàng'
              AND tk.TrangThai = N'Hoạt động'
        )
            THROW 53001, N'Tài khoản đặt vé không phải khách hàng hợp lệ.', 1;

        IF NOT EXISTS (
            SELECT 1
            FROM SUKIEN
            WHERE MaSuKien = @MaSuKien
              AND TrangThai = N'Mở bán'
        )
            THROW 53002, N'Sự kiện không tồn tại hoặc không ở trạng thái mở bán.', 1;

        SELECT @MaKhuVuc = g.MaKhuVuc
        FROM GHE g WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN KHUVUCGHE kv ON g.MaKhuVuc = kv.MaKhuVuc
        WHERE g.MaGhe = @MaGhe
          AND kv.MaSuKien = @MaSuKien
          AND g.TrangThaiGhe = N'Trống';

        IF @MaKhuVuc IS NULL
            THROW 53003, N'Ghế không tồn tại, đã được đặt, bị khóa hoặc không thuộc sự kiện.', 1;

        SELECT TOP 1
            @MaHangVe = hv.MaHangVe,
            @GiaVe = hv.GiaVe
        FROM HANGVE hv WITH (UPDLOCK, HOLDLOCK)
        WHERE hv.MaSuKien = @MaSuKien
          AND hv.MaKhuVuc = @MaKhuVuc
          AND hv.SoLuongDaBan < hv.SoLuongGioiHan
          AND (hv.ThoiGianMoBan IS NULL OR hv.ThoiGianMoBan <= @Now)
          AND (hv.ThoiGianKetThucBan IS NULL OR hv.ThoiGianKetThucBan >= @Now)
        ORDER BY
            CASE
                WHEN hv.TenHangVe = N'Early Bird' THEN 1
                WHEN hv.TenHangVe = N'VIP' THEN 2
                WHEN hv.TenHangVe = N'Standard' THEN 3
                ELSE 4
            END,
            hv.GiaVe ASC;

        IF @MaHangVe IS NULL
            THROW 53004, N'Khu vực này hiện chưa có hạng vé khả dụng hoặc hạng vé đã hết.', 1;

        INSERT INTO DONHANG (MaKhachHang, MaSuKien, NgayDat, TongTien, TrangThaiDon)
        VALUES (@MaKhachHang, @MaSuKien, @Now, @GiaVe, N'Chờ thanh toán');

        SET @MaDonHang = SCOPE_IDENTITY();

        INSERT INTO CHITIETDONHANG (MaDonHang, MaHangVe, MaGhe, SoLuong, DonGia)
        VALUES (@MaDonHang, @MaHangVe, @MaGhe, 1, @GiaVe);

        SET @MaCTDH = SCOPE_IDENTITY();

        SET @MaGiaoDich = CONCAT(N'GD-', LEFT(REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''), 12));
        SET @MaQR = CONCAT(N'QR-', @MaDonHang, N'-', @MaCTDH, N'-', REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''));

        INSERT INTO THANHTOAN (
            MaDonHang, PhuongThuc, SoTien, TrangThaiThanhToan, MaGiaoDich, ThoiGianThanhToan
        )
        VALUES (
            @MaDonHang, @PhuongThuc, @GiaVe, N'Thành công', @MaGiaoDich, @Now
        );

        INSERT INTO VE (
            MaDonHang, MaCTDH, MaHangVe, MaGhe, MaQR, TrangThaiVe, NgayPhatHanh
        )
        VALUES (
            @MaDonHang, @MaCTDH, @MaHangVe, @MaGhe, @MaQR, N'Chưa sử dụng', @Now
        );

        SET @MaVe = SCOPE_IDENTITY();

        UPDATE HANGVE
        SET SoLuongDaBan = SoLuongDaBan + 1
        WHERE MaHangVe = @MaHangVe;

        UPDATE GHE
        SET TrangThaiGhe = N'Đã đặt'
        WHERE MaGhe = @MaGhe;

        UPDATE DONHANG
        SET TrangThaiDon = N'Đã thanh toán',
            TongTien = @GiaVe
        WHERE MaDonHang = @MaDonHang;

        COMMIT TRANSACTION;

        SELECT
            N'Đặt vé thành công. Vé QR đã được phát hành.' AS ThongBao,
            @MaDonHang AS MaDonHang,
            @MaCTDH AS MaCTDH,
            @MaVe AS MaVe,
            @MaQR AS MaQR,
            @MaHangVe AS MaHangVe,
            @GiaVe AS GiaVe,
            @MaGhe AS MaGhe;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO

/* =========================================================
   PROCEDURE: SOÁT VÉ BẰNG QR CODE
   Chỉ tài khoản vai trò Nhân viên soát vé mới được quét.
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_SoatVeBangQR
    @MaQR NVARCHAR(120),
    @MaNhanVien INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaVe INT;
    DECLARE @TrangThaiVe NVARCHAR(30);
    DECLARE @KetQua NVARCHAR(50);
    DECLARE @GhiChu NVARCHAR(255);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (
            SELECT 1
            FROM TAIKHOAN tk
            INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
            WHERE tk.MaTaiKhoan = @MaNhanVien
              AND vt.TenVaiTro = N'Nhân viên soát vé'
              AND tk.TrangThai = N'Hoạt động'
        )
            THROW 52001, N'Tài khoản không có quyền soát vé.', 1;

        SELECT 
            @MaVe = MaVe,
            @TrangThaiVe = TrangThaiVe
        FROM VE WITH (UPDLOCK)
        WHERE MaQR = @MaQR;

        IF @MaVe IS NULL
        BEGIN
            SET @KetQua = N'Không hợp lệ';
            SET @GhiChu = N'Mã QR không tồn tại trong hệ thống.';
        END
        ELSE IF @TrangThaiVe = N'Chưa sử dụng'
        BEGIN
            UPDATE VE
            SET TrangThaiVe = N'Đã sử dụng'
            WHERE MaVe = @MaVe;

            SET @KetQua = N'Hợp lệ';
            SET @GhiChu = N'Vé hợp lệ, cho phép khách vào cửa.';
        END
        ELSE IF @TrangThaiVe = N'Đã sử dụng'
        BEGIN
            SET @KetQua = N'Vé đã sử dụng';
            SET @GhiChu = N'Vé đã được sử dụng trước đó.';
        END
        ELSE
        BEGIN
            SET @KetQua = N'Vé đã hủy';
            SET @GhiChu = N'Vé đã bị hủy, không cho phép vào cửa.';
        END

        INSERT INTO SOATVE (
            MaVe, MaNhanVien, MaQRQuet, KetQua, GhiChu
        )
        VALUES (
            @MaVe, @MaNhanVien, @MaQR, @KetQua, @GhiChu
        );

        COMMIT TRANSACTION;

        SELECT 
            @KetQua AS KetQua,
            @GhiChu AS GhiChu,
            @MaVe AS MaVe;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO

/* =========================================================
   VIEW MIS 1: BÁO CÁO DOANH THU TỔNG HỢP THEO SỰ KIỆN
   ========================================================= */

CREATE OR ALTER VIEW V_BaoCaoDoanhThuTongHop
AS
WITH DoanhThu AS (
    SELECT 
        dh.MaSuKien,
        COUNT(DISTINCT dh.MaDonHang) AS SoDonThanhCong,
        SUM(tt.SoTien) AS DoanhThu
    FROM DONHANG dh
    INNER JOIN THANHTOAN tt ON dh.MaDonHang = tt.MaDonHang
    WHERE tt.TrangThaiThanhToan = N'Thành công'
    GROUP BY dh.MaSuKien
),
VeBan AS (
    SELECT 
        dh.MaSuKien,
        COUNT(v.MaVe) AS SoVeDaBan
    FROM VE v
    INNER JOIN DONHANG dh ON v.MaDonHang = dh.MaDonHang
    GROUP BY dh.MaSuKien
)
SELECT 
    sk.MaSuKien,
    sk.TenSuKien,
    ISNULL(dt.SoDonThanhCong, 0) AS SoDonThanhCong,
    ISNULL(vb.SoVeDaBan, 0) AS SoVeDaBan,
    ISNULL(dt.DoanhThu, 0) AS DoanhThu
FROM SUKIEN sk
LEFT JOIN DoanhThu dt ON sk.MaSuKien = dt.MaSuKien
LEFT JOIN VeBan vb ON sk.MaSuKien = vb.MaSuKien;
GO

/* =========================================================
   VIEW MIS 2: TỐC ĐỘ BÁN VÉ THEO GIỜ
   Real-time Sales Velocity
   ========================================================= */

CREATE OR ALTER VIEW V_TocDoBanVeTheoGio
AS
SELECT 
    sk.MaSuKien,
    sk.TenSuKien,
    DATEADD(HOUR, DATEDIFF(HOUR, 0, tt.ThoiGianThanhToan), 0) AS MocThoiGian,
    COUNT(v.MaVe) AS SoVeBanRa,
    SUM(hv.GiaVe) AS DoanhThuUocTinh
FROM VE v
INNER JOIN DONHANG dh ON v.MaDonHang = dh.MaDonHang
INNER JOIN SUKIEN sk ON dh.MaSuKien = sk.MaSuKien
INNER JOIN HANGVE hv ON v.MaHangVe = hv.MaHangVe
INNER JOIN THANHTOAN tt ON dh.MaDonHang = tt.MaDonHang
WHERE tt.TrangThaiThanhToan = N'Thành công'
GROUP BY 
    sk.MaSuKien,
    sk.TenSuKien,
    DATEADD(HOUR, DATEDIFF(HOUR, 0, tt.ThoiGianThanhToan), 0);
GO

/* =========================================================
   VIEW MIS 3: TỶ LỆ KHÁCH MUA VÉ THỰC TẾ ĐẾN THAM DỰ
   Show-up Rate
   ========================================================= */

CREATE OR ALTER VIEW V_TyLeThamDu_ShowUpRate
AS
WITH VeBan AS (
    SELECT 
        dh.MaSuKien,
        COUNT(v.MaVe) AS SoVeDaBan
    FROM VE v
    INNER JOIN DONHANG dh ON v.MaDonHang = dh.MaDonHang
    GROUP BY dh.MaSuKien
),
VeThamDu AS (
    SELECT 
        dh.MaSuKien,
        COUNT(v.MaVe) AS SoVeDaSuDung
    FROM VE v
    INNER JOIN DONHANG dh ON v.MaDonHang = dh.MaDonHang
    WHERE v.TrangThaiVe = N'Đã sử dụng'
    GROUP BY dh.MaSuKien
)
SELECT 
    sk.MaSuKien,
    sk.TenSuKien,
    ISNULL(vb.SoVeDaBan, 0) AS SoVeDaBan,
    ISNULL(vtd.SoVeDaSuDung, 0) AS SoVeDaSuDung,
    CAST(
        CASE 
            WHEN ISNULL(vb.SoVeDaBan, 0) = 0 THEN 0
            ELSE ISNULL(vtd.SoVeDaSuDung, 0) * 100.0 / vb.SoVeDaBan
        END 
    AS DECIMAL(5,2)) AS TyLeThamDuPhanTram
FROM SUKIEN sk
LEFT JOIN VeBan vb ON sk.MaSuKien = vb.MaSuKien
LEFT JOIN VeThamDu vtd ON sk.MaSuKien = vtd.MaSuKien;
GO

/* =========================================================
   VIEW MIS 4: TỶ LỆ CHUYỂN ĐỔI
   Conversion Rate = khách đã mua vé / người quan tâm
   ========================================================= */

CREATE OR ALTER VIEW V_TyLeChuyenDoi
AS
WITH NguoiQuanTam AS (
    SELECT 
        MaSuKien,
        COUNT(DISTINCT COALESCE(
            CONVERT(NVARCHAR(50), MaTaiKhoan),
            EmailKhach,
            CONCAT(N'ANON-', MaLuotQuanTam)
        )) AS SoNguoiQuanTam
    FROM LUOTQUANTAM_SUKIEN
    GROUP BY MaSuKien
),
KhachMua AS (
    SELECT 
        dh.MaSuKien,
        COUNT(DISTINCT dh.MaKhachHang) AS SoKhachMua
    FROM DONHANG dh
    INNER JOIN THANHTOAN tt ON dh.MaDonHang = tt.MaDonHang
    WHERE tt.TrangThaiThanhToan = N'Thành công'
    GROUP BY dh.MaSuKien
)
SELECT 
    sk.MaSuKien,
    sk.TenSuKien,
    ISNULL(nqt.SoNguoiQuanTam, 0) AS SoNguoiQuanTam,
    ISNULL(km.SoKhachMua, 0) AS SoKhachMua,
    CAST(
        CASE 
            WHEN ISNULL(nqt.SoNguoiQuanTam, 0) = 0 THEN 0
            ELSE ISNULL(km.SoKhachMua, 0) * 100.0 / nqt.SoNguoiQuanTam
        END 
    AS DECIMAL(5,2)) AS TyLeChuyenDoiPhanTram
FROM SUKIEN sk
LEFT JOIN NguoiQuanTam nqt ON sk.MaSuKien = nqt.MaSuKien
LEFT JOIN KhachMua km ON sk.MaSuKien = km.MaSuKien;
GO

/* =========================================================
   VIEW: DANH SÁCH TÀI KHOẢN KÈM VAI TRÒ
   Dùng cho Admin quản lý người dùng / đơn vị tổ chức.
   ========================================================= */

CREATE OR ALTER VIEW V_DanhSachTaiKhoan
AS
SELECT 
    tk.MaTaiKhoan,
    tk.HoTen,
    tk.TenToChuc,
    tk.Email,
    tk.SoDienThoai,
    tk.TenDangNhap,
    tk.TrangThai,
    tk.NgayTao,
    vt.MaVaiTro,
    vt.TenVaiTro,
    ql.HoTen AS NguoiQuanLy
FROM TAIKHOAN tk
INNER JOIN VAITRO vt ON tk.MaVaiTro = vt.MaVaiTro
LEFT JOIN TAIKHOAN ql ON tk.MaTaiKhoanQuanLy = ql.MaTaiKhoan;
GO

/* =========================================================
   VIEW: VÉ CỦA KHÁCH HÀNG
   Dùng cho trang Vé Của Tôi.
   ========================================================= */

CREATE OR ALTER VIEW V_VeCuaKhachHang
AS
SELECT
    v.MaVe,
    v.MaDonHang,
    dh.MaKhachHang,
    kh.HoTen AS TenKhachHang,
    sk.MaSuKien,
    sk.TenSuKien,
    hv.MaHangVe,
    hv.TenHangVe,
    hv.GiaVe,
    g.MaGhe,
    g.SoGhe,
    kv.MaKhuVuc,
    kv.TenKhuVuc,
    v.MaQR,
    v.TrangThaiVe,
    v.NgayPhatHanh,
    dh.NgayDat,
    tt.TrangThaiThanhToan,
    tt.MaGiaoDich
FROM VE v
INNER JOIN DONHANG dh ON v.MaDonHang = dh.MaDonHang
INNER JOIN TAIKHOAN kh ON dh.MaKhachHang = kh.MaTaiKhoan
INNER JOIN SUKIEN sk ON dh.MaSuKien = sk.MaSuKien
INNER JOIN HANGVE hv ON v.MaHangVe = hv.MaHangVe
LEFT JOIN GHE g ON v.MaGhe = g.MaGhe
LEFT JOIN KHUVUCGHE kv ON g.MaKhuVuc = kv.MaKhuVuc
LEFT JOIN THANHTOAN tt ON dh.MaDonHang = tt.MaDonHang;
GO

/* =========================================================
   VIEW: SƠ ĐỒ GHẾ ĐẶT VÉ
   Dùng cho giao diện chọn ghế trong /Booking hoặc /Seat.
   ========================================================= */

CREATE OR ALTER VIEW V_SoDoGheDatVe
AS
SELECT
    sk.MaSuKien,
    sk.TenSuKien,
    kv.MaKhuVuc,
    kv.TenKhuVuc,
    kv.MoTa AS MoTaKhuVuc,
    g.MaGhe,
    g.SoGhe,
    g.HangGhe,
    g.TrangThaiGhe,
    hv.MaHangVe,
    hv.TenHangVe,
    hv.GiaVe,
    hv.SoLuongGioiHan,
    hv.SoLuongDaBan,
    hv.SoLuongGioiHan - hv.SoLuongDaBan AS SoLuongConLai
FROM SUKIEN sk
INNER JOIN KHUVUCGHE kv ON sk.MaSuKien = kv.MaSuKien
INNER JOIN GHE g ON kv.MaKhuVuc = g.MaKhuVuc
OUTER APPLY (
    SELECT TOP 1 hv2.*
    FROM HANGVE hv2
    WHERE hv2.MaSuKien = sk.MaSuKien
      AND hv2.MaKhuVuc = kv.MaKhuVuc
      AND hv2.SoLuongDaBan < hv2.SoLuongGioiHan
      AND (hv2.ThoiGianMoBan IS NULL OR hv2.ThoiGianMoBan <= GETDATE())
      AND (hv2.ThoiGianKetThucBan IS NULL OR hv2.ThoiGianKetThucBan >= GETDATE())
    ORDER BY
        CASE
            WHEN hv2.TenHangVe = N'Early Bird' THEN 1
            WHEN hv2.TenHangVe = N'VIP' THEN 2
            WHEN hv2.TenHangVe = N'Standard' THEN 3
            ELSE 4
        END,
        hv2.GiaVe ASC
) hv;
GO

/* =========================================================
   DỮ LIỆU MẪU
   ========================================================= */

INSERT INTO VAITRO (TenVaiTro, MoTa)
VALUES
(N'Quản trị viên', N'Quản lý toàn bộ hệ thống'),
(N'Đơn vị tổ chức', N'Tạo và quản lý sự kiện'),
(N'Khách hàng', N'Xem sự kiện, đặt vé và thanh toán'),
(N'Nhân viên soát vé', N'Quét QR và xác nhận vé tại cửa');
GO

INSERT INTO TAIKHOAN (
    MaVaiTro, HoTen, TenToChuc, Email, SoDienThoai, TenDangNhap, MatKhau
)
VALUES
(1, N'Admin hệ thống', NULL, 'admin@event.com', '0900000001', 'admin', '123456'),
(2, N'Nguyễn Văn Tổ Chức', N'Dai Nam Event', 'tochuc@event.com', '0900000002', 'tochuc', '123456'),
(3, N'Nguyễn Xuân Kiên', NULL, 'kien@event.com', '0900000003', 'kien', '123456');
GO

INSERT INTO TAIKHOAN (
    MaVaiTro, HoTen, TenToChuc, Email, SoDienThoai, TenDangNhap, MatKhau, MaTaiKhoanQuanLy
)
VALUES
(4, N'Lê Văn Soát Vé', NULL, 'soatve@event.com', '0900000004', 'soatve', '123456', 2);
GO

INSERT INTO DIADIEM (TenDiaDiem, DiaChi, SucChua)
VALUES
(N'Hội trường Đại học Đại Nam', N'Phú Lãm, Hà Đông, Hà Nội', 500);
GO

INSERT INTO SUKIEN (
    MaDonViToChuc, MaDiaDiem, TenSuKien, MoTa, 
    ThoiGianBatDau, ThoiGianKetThuc, TrangThai
)
VALUES
(
    2, 1, 
    N'Dai Nam Music Festival 2026',
    N'Sự kiện âm nhạc tổ chức tại Đại học Đại Nam',
    '2026-08-20 19:00:00',
    '2026-08-20 22:00:00',
    N'Mở bán'
);
GO

INSERT INTO KHUVUCGHE (MaSuKien, TenKhuVuc, MoTa, SoLuongGhe)
VALUES
(1, N'Khu VIP', N'Khu vực ghế gần sân khấu', 2),
(1, N'Khu Standard', N'Khu vực ghế tiêu chuẩn', 2);
GO

INSERT INTO GHE (MaKhuVuc, SoGhe, HangGhe)
VALUES
(1, N'A01', N'A'),
(1, N'A02', N'A'),
(2, N'B01', N'B'),
(2, N'B02', N'B');
GO

INSERT INTO HANGVE (
    MaSuKien, MaKhuVuc, TenHangVe, GiaVe, SoLuongGioiHan, 
    ThoiGianMoBan, ThoiGianKetThucBan, MoTa
)
VALUES
-- VIP gắn với Khu VIP
(1, 1, N'VIP', 800000, 2, '2026-07-01', '2026-08-19', N'Vé VIP gần sân khấu'),
-- Early Bird và Standard cùng Khu Standard, hiểu là hai giai đoạn giá của cùng khu vực
(1, 2, N'Early Bird', 300000, 2, '2026-07-01', '2026-07-15', N'Vé ưu đãi mua sớm'),
(1, 2, N'Standard', 500000, 2, '2026-07-16', '2026-08-19', N'Vé tiêu chuẩn');
GO

INSERT INTO LUOTQUANTAM_SUKIEN (MaSuKien, MaTaiKhoan, EmailKhach, NguonTruyCap)
VALUES
(1, 3, NULL, N'Website'),
(1, NULL, 'guest1@gmail.com', N'Facebook'),
(1, NULL, 'guest2@gmail.com', N'TikTok'),
(1, NULL, 'guest3@gmail.com', N'Website');
GO

/* Tạo 1 vé mẫu đã sử dụng để dashboard và soát vé có dữ liệu demo.
   Nếu muốn database sạch hoàn toàn, có thể comment từ đây tới hết đoạn SP_SoatVeBangQR. */
EXEC SP_DatVeTheoGhe 
    @MaKhachHang = 3,
    @MaSuKien = 1,
    @MaGhe = 1,
    @PhuongThuc = N'Ví điện tử';
GO

DECLARE @QR NVARCHAR(120);
SELECT TOP 1 @QR = MaQR FROM VE WHERE MaDonHang = 1;

EXEC SP_SoatVeBangQR 
    @MaQR = @QR,
    @MaNhanVien = 4;
GO

/* =========================================================
   CÁC CÂU LỆNH KIỂM TRA NHANH
   ========================================================= */

SELECT * FROM VAITRO;
SELECT * FROM TAIKHOAN;
SELECT * FROM DIADIEM;
SELECT * FROM SUKIEN;
SELECT * FROM KHUVUCGHE;
SELECT * FROM GHE;
SELECT * FROM HANGVE;
SELECT * FROM LUOTQUANTAM_SUKIEN;
SELECT * FROM DONHANG;
SELECT * FROM CHITIETDONHANG;
SELECT * FROM THANHTOAN;
SELECT * FROM VE;
SELECT * FROM SOATVE;

SELECT * FROM V_BaoCaoDoanhThuTongHop;
SELECT * FROM V_TocDoBanVeTheoGio;
SELECT * FROM V_TyLeThamDu_ShowUpRate;
SELECT * FROM V_TyLeChuyenDoi;
SELECT * FROM V_DanhSachTaiKhoan;
SELECT * FROM V_VeCuaKhachHang;
SELECT * FROM V_SoDoGheDatVe;

SELECT MaVe, MaDonHang, MaQR, TrangThaiVe, NgayPhatHanh
FROM VE;
GO
