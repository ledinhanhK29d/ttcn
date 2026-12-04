using System.Data;
using System.Reflection;
using Microsoft.Data.SqlClient;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public sealed class SqlWorkflowStore(IConfiguration configuration) : IAsyncDisposable
{
    private static readonly Table[] Tables =
    [
        Map<VaiTro>(nameof(VaiTro.VaiTroID), data => data.VaiTros),
        Map<Quyen>(nameof(Quyen.QuyenID), data => data.Quyens),
        new("VaiTro_Quyen", typeof(VaiTroQuyen), null, [nameof(VaiTroQuyen.VaiTroID), nameof(VaiTroQuyen.QuyenID)], data => data.VaiTroQuyens),
        Map<NguoiDung>(nameof(NguoiDung.NguoiDungID), data => data.NguoiDungs),
        Map<LoaiSan>(nameof(LoaiSan.LoaiSanID), data => data.LoaiSans),
        Map<SanBong>(nameof(SanBong.SanID), data => data.SanBongs),
        Map<KhungGio>(nameof(KhungGio.KhungGioID), data => data.KhungGios),
        Map<BangGia>(nameof(BangGia.BangGiaID), data => data.BangGias),
        Map<KhuyenMai>(nameof(KhuyenMai.KhuyenMaiID), data => data.KhuyenMais),
        Map<DatSanDinhKy>(nameof(DatSanDinhKy.DinhKyID), data => data.DatSanDinhKys),
        Map<DatSan>(nameof(DatSan.DatSanID), data => data.DatSans),
        Map<ChiTietDatSan>(nameof(ChiTietDatSan.ChiTietDatSanID), data => data.ChiTietDatSans),
        Map<HoaDon>(nameof(HoaDon.HoaDonID), data => data.HoaDons),
        Map<ThanhToan>(nameof(ThanhToan.ThanhToanID), data => data.ThanhToans),
        Map<DichVu>(nameof(DichVu.DichVuID), data => data.DichVus),
        Map<ChiTietDichVu>(nameof(ChiTietDichVu.ChiTietDichVuID), data => data.ChiTietDichVus),
        Map<NhapXuatKho>(nameof(NhapXuatKho.NhapXuatID), data => data.NhapXuatKhos),
        Map<CaLam>(nameof(CaLam.CaLamID), data => data.CaLams),
        Map<PhanCa>(nameof(PhanCa.PhanCaID), data => data.PhanCas),
        Map<DanhGia>(nameof(DanhGia.DanhGiaID), data => data.DanhGias),
        Map<ThongBao>(nameof(ThongBao.ThongBaoID), data => data.ThongBaos),
        Map<BaoTri>(nameof(BaoTri.BaoTriID), data => data.BaoTris),
        Map<ThuChi>(nameof(ThuChi.ThuChiID), data => data.ThuChis),
        Map<NhatKy>(nameof(NhatKy.NhatKyID), data => data.NhatKys),
        Map<CauHinh>(nameof(CauHinh.CauHinhID), data => data.CauHinhs)
    ];

    private static readonly Dictionary<Type, Table> TablesByType = Tables.ToDictionary(table => table.RowType);
    private readonly Dictionary<object, (Table Table, object?[] Values)> _original = new(ReferenceEqualityComparer.Instance);
    private SqlConnection? _connection;
    private SqlTransaction? _transaction;
    private CancellationToken _requestAborted;

    public static async Task LockWritesAsync(SqlConnection connection, SqlTransaction transaction, CancellationToken ct)
    {
        const string query = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'QuanLySanBong.Workflows',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 8000;
            IF @result < 0 THROW 50120, 'A workflow is already saving data.', 1;
            """;
        await using var command = new SqlCommand(query, connection, transaction);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task LoadAsync(DatabaseSnapshotPayload data, bool writing, CancellationToken ct)
    {
        var connectionString = configuration.GetConnectionString("BillingDatabase")
            ?? throw new InvalidOperationException("Configure ConnectionStrings__BillingDatabase.");
        _requestAborted = ct;
        _connection = new SqlConnection(connectionString);
        await _connection.OpenAsync(ct);
        _transaction = (SqlTransaction)await _connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (writing) await LockWritesAsync(_connection, _transaction, ct);

        var sql = string.Join(Environment.NewLine, Tables.Select(table => $"SELECT {Names(table.Columns)} FROM [dbo].[{table.Name}];"));
        await using (var command = new SqlCommand(sql, _connection, _transaction))
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            foreach (var table in Tables)
            {
                var rows = table.Rows(data);
                while (await reader.ReadAsync(ct))
                {
                    var row = Activator.CreateInstance(table.RowType)!;
                    for (int index = 0; index < table.Columns.Length; index++)
                    {
                        var column = table.Columns[index];
                        column.SetValue(row, reader.IsDBNull(index) ? null : reader.GetValue(index));
                    }
                    rows.Add(row);
                    if (writing) Track(table, row);
                }
                await reader.NextResultAsync(ct);
            }
        }

        if (!writing)
        {
            await _transaction.CommitAsync(ct);
            await _transaction.DisposeAsync();
            _transaction = null;
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    public void Insert<T>(T row) where T : class
    {
        var table = TablesByType[typeof(T)];
        var columns = table.Columns.Where(column => column.Name != table.Identity).ToArray();
        var output = table.Identity is null ? "" : " SELECT CONVERT(bigint, SCOPE_IDENTITY());";
        var sql = $"SET NOCOUNT ON; INSERT INTO [dbo].[{table.Name}] ({Names(columns)}) VALUES ({string.Join(", ", columns.Select((_, index) => $"@p{index}"))});{output}";
        using var command = WriteCommand(sql);
        AddValues(command, columns, columns.Select(column => column.GetValue(row)), 0);
        if (table.Identity is null)
        {
            command.ExecuteNonQuery();
        }
        else
        {
            var identity = (long)(command.ExecuteScalar() ?? throw new InvalidOperationException($"Missing identity for {table.Name}."));
            var property = table.Columns.Single(column => column.Name == table.Identity);
            property.SetValue(row, property.PropertyType == typeof(long) ? (object)identity : checked((int)identity));
        }
        Track(table, row);
    }

    public void Delete<T>(T row) where T : class
    {
        var (table, original) = _original[row];
        var sql = $"DELETE FROM [dbo].[{table.Name}] WHERE {KeyPredicate(table, 0)};";
        using var command = WriteCommand(sql);
        AddValues(command, table.Keys, table.Keys.Select(key => original[Array.IndexOf(table.Columns, key)]), 0);
        command.ExecuteNonQuery();
        _original.Remove(row);
    }

    public async Task FlushAsync(CancellationToken ct)
    {
        foreach (var (row, tracked) in _original)
        {
            var (table, original) = tracked;
            var changed = table.Columns.Where((column, index) =>
                !table.Keys.Contains(column) && !Equals(original[index], column.GetValue(row))).ToArray();
            if (changed.Length == 0) continue;

            var assignments = string.Join(", ", changed.Select((column, index) => $"[{column.Name}] = @p{index}"));
            var sql = $"UPDATE [dbo].[{table.Name}] SET {assignments} WHERE {KeyPredicate(table, changed.Length)};";
            await using var command = WriteCommand(sql);
            AddValues(command, changed, changed.Select(column => column.GetValue(row)), 0);
            AddValues(command, table.Keys, table.Keys.Select(key => original[Array.IndexOf(table.Columns, key)]), changed.Length);
            await command.ExecuteNonQueryAsync(ct);
        }
    }

    public Task CommitAsync(CancellationToken ct) =>
        (_transaction ?? throw new InvalidOperationException("No active SQL transaction.")).CommitAsync(ct);

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null) await _transaction.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }

    private SqlCommand WriteCommand(string sql)
    {
        _requestAborted.ThrowIfCancellationRequested();
        if (_connection is null || _transaction is null)
            throw new InvalidOperationException("A write must run inside the current SQL transaction.");
        return new SqlCommand(sql, _connection, _transaction);
    }

    private void Track(Table table, object row) =>
        _original.Add(row, (table, table.Columns.Select(column => column.GetValue(row)).ToArray()));

    private static string Names(IEnumerable<PropertyInfo> columns) => string.Join(", ", columns.Select(column => $"[{column.Name}]"));
    private static string KeyPredicate(Table table, int start) =>
        string.Join(" AND ", table.Keys.Select((column, index) => $"[{column.Name}] = @p{start + index}"));

    private static void AddValues(SqlCommand command, IEnumerable<PropertyInfo> columns, IEnumerable<object?> values, int start)
    {
        foreach (var (column, value) in columns.Zip(values))
        {
            var type = Nullable.GetUnderlyingType(column.PropertyType) ?? column.PropertyType;
            var sqlType = Type.GetTypeCode(type) switch
            {
                TypeCode.String => SqlDbType.NVarChar,
                TypeCode.Int64 => SqlDbType.BigInt,
                TypeCode.Int32 => SqlDbType.Int,
                TypeCode.Byte => SqlDbType.TinyInt,
                TypeCode.Boolean => SqlDbType.Bit,
                TypeCode.Decimal => SqlDbType.Decimal,
                TypeCode.DateTime => SqlDbType.DateTime2,
                _ when type == typeof(TimeSpan) => SqlDbType.Time,
                _ => throw new InvalidOperationException($"Unsupported SQL property type: {type}.")
            };
            var parameter = command.Parameters.Add($"@p{start++}", sqlType);
            if (sqlType == SqlDbType.NVarChar) parameter.Size = -1;
            if (sqlType == SqlDbType.Decimal)
            {
                parameter.Precision = 18;
                parameter.Scale = 2;
            }
            parameter.Value = value ?? DBNull.Value;
        }
    }

    private static Table Map<T>(string identity, Func<DatabaseSnapshotPayload, System.Collections.IList> rows) =>
        new(typeof(T).Name, typeof(T), identity, [identity], rows);

    private sealed class Table(string name, Type rowType, string? identity, string[] keys,
        Func<DatabaseSnapshotPayload, System.Collections.IList> rows)
    {
        public string Name { get; } = name;
        public Type RowType { get; } = rowType;
        public string? Identity { get; } = identity;
        public Func<DatabaseSnapshotPayload, System.Collections.IList> Rows { get; } = rows;
        public PropertyInfo[] Columns { get; } = rowType.GetProperties().Where(property => property.CanRead && property.CanWrite).ToArray();
        public PropertyInfo[] Keys => keys.Select(key => RowType.GetProperty(key)!).ToArray();
    }
}
