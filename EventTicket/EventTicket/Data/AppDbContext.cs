using Microsoft.EntityFrameworkCore;
using EventTicket.Models;

namespace EventTicket.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Tables
        public DbSet<VaiTro> VaiTro { get; set; }
        public DbSet<TaiKhoan> TaiKhoan { get; set; }
        public DbSet<DiaDiem> DiaDiem { get; set; }
        public DbSet<SuKien> SuKien { get; set; }
        public DbSet<KhuVucGhe> KhuVucGhe { get; set; }
        public DbSet<Ghe> Ghe { get; set; }
        public DbSet<HangVe> HangVe { get; set; }
        public DbSet<LuotQuantamSuKien> LuotQuantamSuKien { get; set; }
        public DbSet<DonHang> DonHang { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHang { get; set; }
        public DbSet<ThanhToan> ThanhToan { get; set; }
        public DbSet<Ve> Ve { get; set; }
        public DbSet<SoatVe> SoatVe { get; set; }

        // Views
        public DbSet<BaoCaoDoanhThuTongHop> V_BaoCaoDoanhThuTongHop { get; set; }
        public DbSet<TocDoBanVeTheoGio> V_TocDoBanVeTheoGio { get; set; }
        public DbSet<TyLeThamDuShowUpRate> V_TyLeThamDu_ShowUpRate { get; set; }
        public DbSet<TyLeChuyenDoi> V_TyLeChuyenDoi { get; set; }
        public DbSet<VeCuaKhachHang> V_VeCuaKhachHang { get; set; }
        public DbSet<SoDoGheDatVe> V_SoDoGheDatVe { get; set; }
        public DbSet<DanhSachTaiKhoan> V_DanhSachTaiKhoan { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== TABLE MAPPINGS =====
            modelBuilder.Entity<VaiTro>().ToTable("VAITRO").HasKey(x => x.MaVaiTro);
            modelBuilder.Entity<TaiKhoan>().ToTable("TAIKHOAN").HasKey(x => x.MaTaiKhoan);
            modelBuilder.Entity<DiaDiem>().ToTable("DIADIEM").HasKey(x => x.MaDiaDiem);
            modelBuilder.Entity<SuKien>().ToTable("SUKIEN").HasKey(x => x.MaSuKien);
            modelBuilder.Entity<KhuVucGhe>().ToTable("KHUVUCGHE").HasKey(x => x.MaKhuVuc);
            modelBuilder.Entity<Ghe>().ToTable("GHE").HasKey(x => x.MaGhe);
            modelBuilder.Entity<HangVe>().ToTable("HANGVE").HasKey(x => x.MaHangVe);
            modelBuilder.Entity<LuotQuantamSuKien>().ToTable("LUOTQUANTAM_SUKIEN").HasKey(x => x.MaLuotQuanTam);
            modelBuilder.Entity<DonHang>().ToTable("DONHANG").HasKey(x => x.MaDonHang);
            modelBuilder.Entity<ChiTietDonHang>(entity =>
            {
                entity.ToTable("CHITIETDONHANG").HasKey(x => x.MaCTDH);
                entity.Property(e => e.ThanhTien)
                    .HasComputedColumnSql("[SoLuong] * [DonGia]", stored: true)
                    .ValueGeneratedOnAddOrUpdate();
            });
            modelBuilder.Entity<ThanhToan>().ToTable("THANHTOAN").HasKey(x => x.MaThanhToan);
            modelBuilder.Entity<Ve>(entity =>
            {
                entity.ToTable("VE");
                entity.HasKey(e => e.MaVe);

                entity.Property(e => e.MaVe).HasColumnName("MaVe");
                entity.Property(e => e.MaDonHang).HasColumnName("MaDonHang");
                entity.Property(e => e.MaCTDH).HasColumnName("MaCTDH");
                entity.Property(e => e.MaHangVe).HasColumnName("MaHangVe");
                entity.Property(e => e.MaGhe).HasColumnName("MaGhe");
                entity.Property(e => e.MaQR).HasColumnName("MaQR");
                entity.Property(e => e.TrangThaiVe).HasColumnName("TrangThaiVe");
                entity.Property(e => e.NgayPhatHanh).HasColumnName("NgayPhatHanh");

                entity.HasOne(e => e.DonHang)
                    .WithMany()
                    .HasForeignKey(e => e.MaDonHang)
                    .HasConstraintName("FK_VE_DONHANG");

                entity.HasOne(e => e.ChiTietDonHang)
                    .WithMany()
                    .HasForeignKey(e => e.MaCTDH)
                    .HasConstraintName("FK_VE_CTDH");

                entity.HasOne(e => e.HangVe)
                    .WithMany()
                    .HasForeignKey(e => e.MaHangVe)
                    .HasConstraintName("FK_VE_HANGVE");

                entity.HasOne(e => e.Ghe)
                    .WithMany()
                    .HasForeignKey(e => e.MaGhe)
                    .IsRequired(false)
                    .HasConstraintName("FK_VE_GHE");
            });
            modelBuilder.Entity<SoatVe>().ToTable("SOATVE").HasKey(x => x.MaSoatVe);

            // ===== VIEW MAPPINGS =====
            modelBuilder.Entity<BaoCaoDoanhThuTongHop>().HasNoKey().ToView("V_BaoCaoDoanhThuTongHop");
            modelBuilder.Entity<TocDoBanVeTheoGio>().HasNoKey().ToView("V_TocDoBanVeTheoGio");
            modelBuilder.Entity<TyLeThamDuShowUpRate>().HasNoKey().ToView("V_TyLeThamDu_ShowUpRate");
            modelBuilder.Entity<TyLeChuyenDoi>().HasNoKey().ToView("V_TyLeChuyenDoi");
            modelBuilder.Entity<VeCuaKhachHang>().HasNoKey().ToView("V_VeCuaKhachHang");
            modelBuilder.Entity<SoDoGheDatVe>().HasNoKey().ToView("V_SoDoGheDatVe");
            modelBuilder.Entity<DanhSachTaiKhoan>().HasNoKey().ToView("V_DanhSachTaiKhoan");

            // ===== RELATIONSHIPS =====

            // TaiKhoan -> VaiTro
            modelBuilder.Entity<TaiKhoan>()
                .HasOne(t => t.VaiTroNavigation)
                .WithMany()
                .HasForeignKey(t => t.MaVaiTro)
                .OnDelete(DeleteBehavior.NoAction);

            // SuKien -> DiaDiem
            modelBuilder.Entity<SuKien>()
                .HasOne(s => s.MaDiaDiemNavigation)
                .WithMany()
                .HasForeignKey(s => s.MaDiaDiem)
                .OnDelete(DeleteBehavior.NoAction);

            // SuKien -> TaiKhoan (DonViToChuc)
            modelBuilder.Entity<SuKien>()
                .HasOne(s => s.DonViToChucNavigation)
                .WithMany()
                .HasForeignKey(s => s.MaDonViToChuc)
                .OnDelete(DeleteBehavior.NoAction);

            // KhuVucGhe -> SuKien
            modelBuilder.Entity<KhuVucGhe>()
                .HasOne(k => k.SuKienNavigation)
                .WithMany()
                .HasForeignKey(k => k.MaSuKien)
                .OnDelete(DeleteBehavior.NoAction);

            // Ghe -> KhuVucGhe
            modelBuilder.Entity<Ghe>()
                .HasOne(g => g.KhuVucGheNavigation)
                .WithMany()
                .HasForeignKey(g => g.MaKhuVuc)
                .OnDelete(DeleteBehavior.NoAction);

            // HangVe -> SuKien
            modelBuilder.Entity<HangVe>()
                .HasOne(h => h.MaSuKienNavigation)
                .WithMany()
                .HasForeignKey(h => h.MaSuKien)
                .OnDelete(DeleteBehavior.NoAction);

            // DonHang -> SuKien
            modelBuilder.Entity<DonHang>()
                .HasOne(d => d.SuKienNavigation)
                .WithMany()
                .HasForeignKey(d => d.MaSuKien)
                .OnDelete(DeleteBehavior.NoAction);

            // ChiTietDonHang -> HangVe
            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(c => c.HangVeNavigation)
                .WithMany()
                .HasForeignKey(c => c.MaHangVe)
                .OnDelete(DeleteBehavior.NoAction);


            // SoatVe -> Ve
            modelBuilder.Entity<SoatVe>()
                .HasOne(s => s.MaVeNavigation)
                .WithMany()
                .HasForeignKey(s => s.MaVe)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== DECIMAL PRECISION =====
            modelBuilder.Entity<HangVe>().Property(h => h.GiaVe).HasPrecision(18, 2);
            modelBuilder.Entity<ChiTietDonHang>().Property(c => c.DonGia).HasPrecision(18, 2);
            modelBuilder.Entity<ChiTietDonHang>().Property(c => c.ThanhTien).HasPrecision(18, 2);
            modelBuilder.Entity<DonHang>().Property(d => d.TongTien).HasPrecision(18, 2);
            modelBuilder.Entity<ThanhToan>().Property(t => t.SoTien).HasPrecision(18, 2);
            modelBuilder.Entity<BaoCaoDoanhThuTongHop>().Property(b => b.DoanhThu).HasPrecision(18, 2);
            modelBuilder.Entity<TyLeThamDuShowUpRate>().Property(t => t.TyLeThamDuPhanTram).HasPrecision(5, 2);
            modelBuilder.Entity<TyLeChuyenDoi>().Property(t => t.TyLeChuyenDoiPhanTram).HasPrecision(5, 2);
            modelBuilder.Entity<TocDoBanVeTheoGio>().Property(t => t.DoanhThuUocTinh).HasPrecision(18, 2);
            modelBuilder.Entity<VeCuaKhachHang>().Property(v => v.GiaVe).HasPrecision(18, 2);
            modelBuilder.Entity<SoDoGheDatVe>().Property(s => s.GiaVe).HasPrecision(18, 2);
        }
    }
}
