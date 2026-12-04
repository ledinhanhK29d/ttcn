using System.Data;
using Microsoft.Data.SqlClient;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public sealed class SqlBillingService(IConfiguration configuration)
{
    public async Task<List<SqlBillingEntry>> ReadAsync(string email, int? invoiceId, CancellationToken ct)
    {
        const string filter = """
            WHERE (@invoiceId IS NULL OR EXISTS (
                SELECT 1 FROM dbo.HoaDon h WHERE h.DatSanID = d.DatSanID AND h.HoaDonID = @invoiceId
            ))
            """;
        var query = $"""
            SELECT d.DatSanID, d.NgayDat, d.TienGiam, d.TrangThai, kh.HoTen, kh.Email, kh.SoDienThoai,
                   h.HoaDonID, h.NhanVienID, h.NgayLap, h.TienSan, h.TienDichVu, h.TienGiam, h.TrangThai, nv.HoTen
            FROM dbo.DatSan d
            JOIN dbo.NguoiDung kh ON kh.NguoiDungID = d.KhachHangID
            LEFT JOIN dbo.HoaDon h ON h.DatSanID = d.DatSanID
            LEFT JOIN dbo.NguoiDung nv ON nv.NguoiDungID = h.NhanVienID
            {filter}
            ORDER BY d.NgayDat DESC, d.DatSanID DESC;

            SELECT c.DatSanID, c.ChiTietDatSanID, c.SanID, c.BatDau, c.KetThuc, c.DonGiaGio, c.TrangThai, s.TenSan, s.DiaChi
            FROM dbo.ChiTietDatSan c
            JOIN dbo.DatSan d ON d.DatSanID = c.DatSanID
            JOIN dbo.SanBong s ON s.SanID = c.SanID
            {filter} AND c.TrangThai NOT IN ('DaHuy','TuChoi')
            ORDER BY c.BatDau, c.ChiTietDatSanID;

            SELECT c.DatSanID, c.ChiTietDichVuID, c.DichVuID, c.SoLuong, c.DonGia, c.TrangThai, v.TenDichVu
            FROM dbo.ChiTietDichVu c
            JOIN dbo.DatSan d ON d.DatSanID = c.DatSanID
            JOIN dbo.DichVu v ON v.DichVuID = c.DichVuID
            {filter};

            SELECT t.DatSanID, t.ThanhToanID, t.NguoiXacNhanID, t.GiaoDichGocID, t.LoaiGiaoDich,
                   t.SoTien, t.PhuongThuc, t.MaGiaoDich, t.ThoiGian, t.TrangThai
            FROM dbo.ThanhToan t
            JOIN dbo.DatSan d ON d.DatSanID = t.DatSanID
            {filter}
            ORDER BY t.ThoiGian DESC, t.ThanhToanID DESC;
            """;

        await using var connection = CreateConnection();
        await connection.OpenAsync(ct);
        if (await FindActorAsync(connection, null, email, ct) is null)
            throw new BillingRuleException("Tài khoản này chưa có quyền hóa đơn trong QuanLySanBong.");

        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@invoiceId", SqlDbType.Int).Value = (object?)invoiceId ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync(ct);
        var items = new Dictionary<int, SqlBillingEntry>();
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetInt32(0);
            var summary = new BookingSummaryItem
            {
                DatSan = new DatSan { DatSanID = id, NgayDat = reader.GetDateTime(1), TienGiam = reader.GetDecimal(2), TrangThai = reader.GetString(3) },
                TenKhachHang = reader.GetString(4), EmailKhachHang = reader.GetString(5), SoDienThoai = Text(reader, 6),
                HoaDon = reader.IsDBNull(7) ? null : new HoaDon
                {
                    HoaDonID = reader.GetInt32(7), DatSanID = id, NhanVienID = reader.GetInt32(8), NgayLap = reader.GetDateTime(9),
                    TienSan = reader.GetDecimal(10), TienDichVu = reader.GetDecimal(11), TienGiam = reader.GetDecimal(12), TrangThai = reader.GetString(13)
                }
            };
            items.Add(id, new SqlBillingEntry(summary, Text(reader, 14)));
        }

        await reader.NextResultAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetInt32(0);
            if (!items.TryGetValue(id, out var item)) continue;
            var detail = new ChiTietDatSan
            {
                DatSanID = id, ChiTietDatSanID = reader.GetInt32(1), SanID = reader.GetInt32(2), BatDau = reader.GetDateTime(3),
                KetThuc = reader.GetDateTime(4), DonGiaGio = reader.GetDecimal(5), TrangThai = reader.GetString(6)
            };
            item.Summary.ChiTiets.Add((detail, new SanBong { SanID = detail.SanID, TenSan = reader.GetString(7), DiaChi = reader.GetString(8) }, null));
        }

        await reader.NextResultAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetInt32(0);
            if (!items.TryGetValue(id, out var item)) continue;
            var detail = new ChiTietDichVu
            {
                DatSanID = id, ChiTietDichVuID = reader.GetInt32(1), DichVuID = reader.GetInt32(2),
                SoLuong = reader.GetInt32(3), DonGia = reader.GetDecimal(4), TrangThai = reader.GetString(5)
            };
            item.Summary.DichVus.Add((detail, new DichVu { DichVuID = detail.DichVuID, TenDichVu = reader.GetString(6) }));
        }

        await reader.NextResultAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetInt32(0);
            if (!items.TryGetValue(id, out var item)) continue;
            item.Summary.ThanhToans.Add(new ThanhToan
            {
                DatSanID = id, ThanhToanID = reader.GetInt32(1), NguoiXacNhanID = NullableInt(reader, 2),
                GiaoDichGocID = NullableInt(reader, 3), LoaiGiaoDich = reader.GetString(4), SoTien = reader.GetDecimal(5),
                PhuongThuc = reader.GetString(6), MaGiaoDich = Text(reader, 7), ThoiGian = reader.GetDateTime(8), TrangThai = reader.GetString(9)
            });
        }
        return items.Values.ToList();
    }

    public Task<int> SettleAsync(string email, int bookingId, string method, CancellationToken ct) =>
        SaveAsync(email, bookingId, method, null, 0m, $"HD-{Guid.NewGuid():N}", ct);

    public Task<int> RefundAsync(string email, int bookingId, string method, int paymentId, decimal amount, Guid requestId, CancellationToken ct)
    {
        if (paymentId <= 0 || requestId == Guid.Empty || amount <= 0 || amount != decimal.Round(amount, 2) || amount >= 10000000000000000m)
            throw new BillingRuleException("Thông tin hoàn tiền hoặc số tiền không hợp lệ.");
        return SaveAsync(email, bookingId, method, paymentId, amount, $"RF-{requestId:N}", ct);
    }

    private async Task<int> SaveAsync(string email, int bookingId, string method, int? originalPaymentId, decimal amount, string reference, CancellationToken ct)
    {
        if (bookingId <= 0 || !PhuongThucThanhToan.All.Contains(method))
            throw new BillingRuleException("Đơn đặt sân hoặc phương thức thanh toán không hợp lệ.");

        const string query = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @discount decimal(18,2), @bookingStatus varchar(20);
            SELECT @discount = TienGiam, @bookingStatus = TrangThai
            FROM dbo.DatSan WITH (UPDLOCK, HOLDLOCK)
            WHERE DatSanID = @bookingId;
            IF @bookingStatus IS NULL THROW 50101, 'Booking not found.', 1;

            DECLARE @invoiceId int, @total decimal(18,2), @invoiceStatus varchar(20);
            SELECT @invoiceId = HoaDonID, @total = TongTien, @invoiceStatus = TrangThai
            FROM dbo.HoaDon WITH (UPDLOCK, HOLDLOCK)
            WHERE DatSanID = @bookingId;
            IF @invoiceStatus = 'DaHuy' THROW 50102, 'Cancelled invoice.', 1;

            DECLARE @net decimal(18,2);
            SELECT @net = COALESCE(SUM(CASE WHEN LoaiGiaoDich = 'HoanTien' THEN -SoTien ELSE SoTien END), 0)
            FROM dbo.ThanhToan WITH (UPDLOCK, HOLDLOCK)
            WHERE DatSanID = @bookingId AND TrangThai = 'ThanhCong';

            IF @originalPaymentId IS NULL
            BEGIN
                IF @bookingStatus IN ('DaHuy','TuChoi') THROW 50103, 'Cancelled booking.', 1;
                IF EXISTS (SELECT 1 FROM dbo.ThanhToan WHERE DatSanID = @bookingId AND TrangThai = 'ChoXuLy'
                    AND LoaiGiaoDich IN ('DatCoc','ThanhToan'))
                    THROW 50107, 'Review pending payment before collecting the remaining amount.', 1;

                IF @invoiceId IS NULL
                BEGIN
                    DECLARE @pitchPrice decimal(18,2), @servicePrice decimal(18,2);
                    SELECT @pitchPrice = COALESCE(SUM(ThanhTien), 0)
                    FROM dbo.ChiTietDatSan WITH (HOLDLOCK)
                    WHERE DatSanID = @bookingId AND TrangThai NOT IN ('DaHuy','TuChoi');
                    SELECT @servicePrice = COALESCE(SUM(ThanhTien), 0)
                    FROM dbo.ChiTietDichVu WITH (HOLDLOCK)
                    WHERE DatSanID = @bookingId AND TrangThai <> 'DaHuy';
                    IF @discount > @pitchPrice + @servicePrice THROW 50104, 'Invalid discount.', 1;
                    INSERT INTO dbo.HoaDon (DatSanID, NhanVienID, TienSan, TienDichVu, TienGiam)
                    VALUES (@bookingId, @actor, @pitchPrice, @servicePrice, @discount);
                    SET @invoiceId = CONVERT(int, SCOPE_IDENTITY());
                    SET @total = @pitchPrice + @servicePrice - @discount;
                END;

                IF @total > @net
                BEGIN
                    INSERT INTO dbo.ThanhToan (DatSanID, NguoiXacNhanID, LoaiGiaoDich, SoTien, PhuongThuc, MaGiaoDich, TrangThai)
                    VALUES (@bookingId, @actor, 'ThanhToan', @total - @net, @method, @reference, 'ThanhCong');
                    SET @net = @total;
                END;

                UPDATE dbo.DatSan SET TrangThai = 'HoanThanh' WHERE DatSanID = @bookingId AND TrangThai <> 'HoanThanh';
                UPDATE dbo.ChiTietDatSan SET TrangThai = 'HoanThanh'
                WHERE DatSanID = @bookingId AND TrangThai NOT IN ('HoanThanh','DaHuy','TuChoi');
            END
            ELSE
            BEGIN
                IF @invoiceId IS NULL THROW 50105, 'Invoice required.', 1;
                IF EXISTS (SELECT 1 FROM dbo.ThanhToan WHERE MaGiaoDich = @reference
                           AND DatSanID = @bookingId AND GiaoDichGocID = @originalPaymentId
                           AND SoTien = @amount AND PhuongThuc = @method
                           AND LoaiGiaoDich = 'HoanTien' AND TrangThai = 'ThanhCong')
                BEGIN
                    SELECT @invoiceId;
                    RETURN;
                END;
                DECLARE @originalAmount decimal(18,2), @alreadyRefunded decimal(18,2);
                SELECT @originalAmount = SoTien FROM dbo.ThanhToan
                WHERE ThanhToanID = @originalPaymentId AND DatSanID = @bookingId
                  AND LoaiGiaoDich IN ('DatCoc','ThanhToan') AND TrangThai = 'ThanhCong';
                SELECT @alreadyRefunded = COALESCE(SUM(SoTien),0) FROM dbo.ThanhToan
                WHERE GiaoDichGocID = @originalPaymentId AND LoaiGiaoDich = 'HoanTien' AND TrangThai = 'ThanhCong';
                IF @originalAmount IS NULL OR @amount > @originalAmount - @alreadyRefunded OR @amount > @net
                    THROW 50106, 'Refund exceeds the available balance.', 1;

                INSERT INTO dbo.ThanhToan (DatSanID, NguoiXacNhanID, GiaoDichGocID, LoaiGiaoDich, SoTien, PhuongThuc, MaGiaoDich, TrangThai)
                VALUES (@bookingId, @actor, @originalPaymentId, 'HoanTien', @amount, @method, @reference, 'ThanhCong');
                SET @net -= @amount;
            END;

            UPDATE dbo.HoaDon
            SET TrangThai = CASE WHEN @net >= @total THEN 'DaThanhToan' WHEN @net > 0 THEN 'ThanhToanMotPhan' ELSE 'ChuaThanhToan' END
            WHERE HoaDonID = @invoiceId;
            SELECT @invoiceId;
            """;

        await using var connection = CreateConnection();
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await SqlWorkflowStore.LockWritesAsync(connection, transaction, ct);
        var actor = await FindActorAsync(connection, transaction, email, ct)
            ?? throw new BillingRuleException("Tài khoản này chưa có quyền hóa đơn trong QuanLySanBong.");
        await using var command = new SqlCommand(query, connection, transaction);
        command.Parameters.Add("@bookingId", SqlDbType.Int).Value = bookingId;
        command.Parameters.Add("@actor", SqlDbType.Int).Value = actor;
        command.Parameters.Add("@originalPaymentId", SqlDbType.Int).Value = (object?)originalPaymentId ?? DBNull.Value;
        command.Parameters.Add("@method", SqlDbType.VarChar, 20).Value = method;
        command.Parameters.Add("@reference", SqlDbType.NVarChar, 150).Value = reference;
        var decimalParameter = command.Parameters.Add("@amount", SqlDbType.Decimal);
        decimalParameter.Precision = 18;
        decimalParameter.Scale = 2;
        decimalParameter.Value = amount;
        try
        {
            var invoiceId = (int)(await command.ExecuteScalarAsync(ct) ?? throw new InvalidOperationException("Missing invoice ID."));
            await transaction.CommitAsync(ct);
            return invoiceId;
        }
        catch (SqlException exception) when (exception.Number is >= 50101 and <= 50107)
        {
            throw new BillingRuleException(exception.Number switch
            {
                50101 => "Không tìm thấy đơn đặt sân trong SQL Server.",
                50102 => "Hóa đơn đã hủy.",
                50103 => "Đơn đã hủy hoặc đã bị từ chối.",
                50104 => "Tiền giảm vượt quá tiền sân và dịch vụ.",
                50105 => "Đơn chưa có hóa đơn để hoàn tiền.",
                50107 => "Đơn có giao dịch chờ xác nhận. Hãy đối chiếu giao dịch trước khi thu phần còn lại.",
                _ => "Giao dịch gốc không hợp lệ hoặc số tiền hoàn vượt mức còn lại."
            });
        }
    }

    private static async Task<int?> FindActorAsync(SqlConnection connection, SqlTransaction? transaction, string email, CancellationToken ct)
    {
        const string query = """
            SELECT u.NguoiDungID
            FROM dbo.NguoiDung u
            JOIN dbo.VaiTro v ON v.VaiTroID = u.VaiTroID
            WHERE u.Email = @email AND u.TrangThai = 1 AND v.TenVaiTro IN ('Staff','Manager')
              AND EXISTS (
                  SELECT 1 FROM dbo.VaiTro_Quyen vq
                  JOIN dbo.Quyen q ON q.QuyenID = vq.QuyenID
                  WHERE vq.VaiTroID = u.VaiTroID AND q.MaQuyen = 'QL_HOA_DON'
              );
            """;
        await using var command = new SqlCommand(query, connection, transaction);
        command.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = email;
        return (int?)await command.ExecuteScalarAsync(ct);
    }

    private SqlConnection CreateConnection() => new(configuration.GetConnectionString("BillingDatabase")
        ?? throw new InvalidOperationException("Configure ConnectionStrings__BillingDatabase."));

    private static string? Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    private static int? NullableInt(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
}

public sealed record SqlBillingEntry(BookingSummaryItem Summary, string? StaffName);
public sealed class BillingRuleException(string message) : Exception(message);
