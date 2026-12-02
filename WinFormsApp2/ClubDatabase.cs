using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;

namespace WinFormsApp2;

internal sealed record ClubUser(int Id, string Login, string DisplayName, string Phone, DateTime CreatedUtc);

internal sealed record Game(string Title, string Genre, string Platform, bool IsAvailable, bool IsFeatured);

internal sealed record Station(int Id, string Code, string Zone, string Kind, string Hardware,
    string Peripherals, int HourlyRate, bool IsActive, bool IsBooked)
{
    public bool IsFree => IsActive && !IsBooked;
    public string Status => !IsActive ? "Обслуживание" : IsBooked ? "Занято" : "Свободно";
}

internal sealed record Booking(int Id, string Code, string Zone, DateTime StartUtc, DateTime EndUtc,
    decimal TotalPrice, bool IsCancelled)
{
    public bool CanCancel => !IsCancelled && StartUtc > DateTime.UtcNow;
    public string Status => IsCancelled ? "Отменено" : EndUtc <= DateTime.UtcNow ? "Завершено"
        : StartUtc <= DateTime.UtcNow ? "Идёт сеанс" : "Подтверждено";
}

internal readonly record struct BookingPeriod(DateTime StartUtc, DateTime EndUtc)
{
    public static BookingPeriod FromLocal(DateTime date, int startMinutes, int lengthMinutes)
    {
        DateTime local = DateTime.SpecifyKind(date.Date.AddMinutes(startMinutes), DateTimeKind.Unspecified);
        if (TimeZoneInfo.Local.IsInvalidTime(local) || TimeZoneInfo.Local.IsAmbiguousTime(local))
            throw new ClubException("Выберите другое время начала. В этот день меняется часовой пояс.");

        DateTime start = TimeZoneInfo.ConvertTimeToUtc(local);
        var period = new BookingPeriod(start, start.AddMinutes(lengthMinutes));
        period.Validate();
        return period;
    }

    public void Validate()
    {
        if (StartUtc <= DateTime.UtcNow)
            throw new ClubException("Выберите время начала позже текущего.");
        if (StartUtc.ToLocalTime().Date > DateTime.Today.AddDays(30))
            throw new ClubException("Место можно забронировать на 30 дней вперёд.");
        if (EndUtc - StartUtc < TimeSpan.FromMinutes(30) || EndUtc - StartUtc > TimeSpan.FromHours(8))
            throw new ClubException("Длительность сеанса — от 30 минут до 8 часов.");
    }

    public decimal Price(int hourlyRate) =>
        Math.Round(hourlyRate * (decimal)(EndUtc - StartUtc).TotalMinutes / 60, 2, MidpointRounding.AwayFromZero);
}

internal sealed class ClubException(string message) : Exception(message);

internal sealed class ClubDatabase
{
    private const string DatabaseName = "PixelDistrictClub";
    private const string LocalServer = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=15";
    private const int PasswordIterations = 600_000;
    private readonly string? customConnection = Environment.GetEnvironmentVariable("PIXEL_CLUB_SQL");
    private bool initialized;

    private bool UsesLocalDatabase => string.IsNullOrWhiteSpace(customConnection);
    private string ConnectionString => UsesLocalDatabase
        ? $"{LocalServer};Initial Catalog={DatabaseName}"
        : customConnection!;

    public async Task InitializeAsync()
    {
        if (initialized)
            return;

        if (UsesLocalDatabase)
        {
            using var master = new SqlConnection($"{LocalServer};Initial Catalog=master");
            await master.OpenAsync();
            using var create = new SqlCommand($"""
                IF DB_ID(N'{DatabaseName}') IS NULL
                BEGIN TRY
                    CREATE DATABASE [{DatabaseName}];
                END TRY
                BEGIN CATCH
                    IF ERROR_NUMBER() <> 1801 THROW;
                END CATCH;
                """, master);
            await create.ExecuteNonQueryAsync();
        }

        using var connection = await OpenAsync();
        using var transaction = connection.BeginTransaction();
        using var stream = typeof(ClubDatabase).Assembly.GetManifestResourceStream("WinFormsApp2.Database.sql")
            ?? throw new InvalidOperationException("Скрипт базы данных не найден.");
        using var reader = new StreamReader(stream);
        string schema = await reader.ReadToEndAsync();
        using var setup = new SqlCommand("""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock @Resource = N'PixelDistrict.Schema',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @lockResult < 0 THROW 50001, N'Не удалось подготовить базу клуба.', 1;
            """ + Environment.NewLine + schema, connection, transaction);
        await setup.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        initialized = true;
    }

    public async Task<ClubUser> RegisterAsync(string login, string name, string phone, string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = await Task.Run(() => HashPassword(password, salt, PasswordIterations));

        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            INSERT dbo.ClubUsers (Login, DisplayName, Phone, PasswordSalt, PasswordHash, PasswordIterations)
            OUTPUT inserted.Id, inserted.Login, inserted.DisplayName, inserted.Phone, inserted.CreatedUtc
            VALUES (@login, @name, @phone, @salt, @hash, @iterations);
            """, connection);
        command.Parameters.Add("@login", SqlDbType.NVarChar, 32).Value = login;
        command.Parameters.Add("@name", SqlDbType.NVarChar, 60).Value = name;
        command.Parameters.Add("@phone", SqlDbType.NVarChar, 22).Value = phone;
        command.Parameters.Add("@salt", SqlDbType.Binary, 16).Value = salt;
        command.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = hash;
        command.Parameters.Add("@iterations", SqlDbType.Int).Value = PasswordIterations;

        try
        {
            using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();
            return ReadUser(reader);
        }
        catch (SqlException error) when (error.Number is 2601 or 2627)
        {
            throw new ClubException("Этот логин уже занят. Войдите или выберите другой.");
        }
    }

    public async Task<ClubUser> SignInAsync(string login, string password)
    {
        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            SELECT Id, Login, DisplayName, Phone, CreatedUtc, PasswordSalt, PasswordHash, PasswordIterations
            FROM dbo.ClubUsers WHERE Login = @login;
            """, connection);
        command.Parameters.Add("@login", SqlDbType.NVarChar, 32).Value = login;

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            byte[] salt = reader.GetFieldValue<byte[]>(5);
            byte[] expected = reader.GetFieldValue<byte[]>(6);
            int iterations = reader.GetInt32(7);
            byte[] actual = await Task.Run(() => HashPassword(password, salt, iterations));
            if (CryptographicOperations.FixedTimeEquals(actual, expected))
                return ReadUser(reader);
        }

        throw new ClubException("Проверьте логин и пароль.");
    }

    public async Task<List<Game>> GetGamesAsync()
    {
        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            SELECT Title, Genre, Platform, IsAvailable, IsFeatured
            FROM dbo.Games ORDER BY IsFeatured DESC, Title;
            """, connection);
        using var reader = await command.ExecuteReaderAsync();
        var games = new List<Game>();
        while (await reader.ReadAsync())
            games.Add(new Game(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetBoolean(3), reader.GetBoolean(4)));
        return games;
    }

    public async Task<List<Station>> GetStationsAsync(BookingPeriod? period = null)
    {
        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            SELECT s.Id, s.Code, s.Zone, s.Kind, s.Hardware, s.Peripherals, s.HourlyRate, s.IsActive,
                CAST(CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.Bookings b WHERE b.StationId = s.Id AND b.CancelledUtc IS NULL
                        AND ((@start IS NULL AND b.StartUtc <= SYSUTCDATETIME() AND b.EndUtc > SYSUTCDATETIME())
                          OR (@start IS NOT NULL AND b.StartUtc < @end AND b.EndUtc > @start))
                ) THEN 1 ELSE 0 END AS bit)
            FROM dbo.Stations s
            ORDER BY CASE s.Zone WHEN N'Arena' THEN 1 WHEN N'Pro' THEN 2 WHEN N'VIP' THEN 3 ELSE 4 END, s.Code;
            """, connection);
        command.Parameters.Add("@start", SqlDbType.DateTime2).Value = (object?)period?.StartUtc ?? DBNull.Value;
        command.Parameters.Add("@end", SqlDbType.DateTime2).Value = (object?)period?.EndUtc ?? DBNull.Value;

        using var reader = await command.ExecuteReaderAsync();
        var stations = new List<Station>();
        while (await reader.ReadAsync())
            stations.Add(new Station(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetInt32(6),
                reader.GetBoolean(7), reader.GetBoolean(8)));
        return stations;
    }

    public async Task<int> BookAsync(int userId, int stationId, BookingPeriod period, decimal displayedPrice)
    {
        period.Validate();
        using var connection = await OpenAsync();
        using var transaction = connection.BeginTransaction();

        // Booking writers take the same station lock before checking for any overlap.
        using var station = new SqlCommand("""
            SELECT HourlyRate FROM dbo.Stations WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @station AND IsActive = 1;
            """, connection, transaction);
        station.Parameters.Add("@station", SqlDbType.Int).Value = stationId;
        if (await station.ExecuteScalarAsync() is not int hourlyRate)
            throw new ClubException("Место на обслуживании или удалено. Выберите другое.");

        decimal price = period.Price(hourlyRate);
        if (price != displayedPrice)
            throw new ClubException("Тариф изменился. Проверьте обновлённую стоимость.");

        using var command = new SqlCommand("""
            IF @start <= SYSUTCDATETIME()
                SELECT -1;
            ELSE IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE StationId = @station AND CancelledUtc IS NULL
                AND StartUtc < @end AND EndUtc > @start)
                SELECT 0;
            ELSE
                INSERT dbo.Bookings (UserId, StationId, StartUtc, EndUtc, TotalPrice)
                OUTPUT inserted.Id VALUES (@user, @station, @start, @end, @price);
            """, connection, transaction);
        command.Parameters.Add("@user", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@station", SqlDbType.Int).Value = stationId;
        command.Parameters.Add("@start", SqlDbType.DateTime2).Value = period.StartUtc;
        command.Parameters.Add("@end", SqlDbType.DateTime2).Value = period.EndUtc;
        command.Parameters.Add(new SqlParameter("@price", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = price });

        int result = (int)(await command.ExecuteScalarAsync())!;
        if (result < 0)
            throw new ClubException("Время начала уже прошло. Выберите другой интервал.");
        if (result == 0)
            throw new ClubException("Место уже забронировано на часть этого времени. Выберите другой интервал или место.");

        await transaction.CommitAsync();
        return result;
    }

    public async Task<List<Booking>> GetBookingsAsync(int userId)
    {
        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            SELECT b.Id, s.Code, s.Zone, b.StartUtc, b.EndUtc, b.TotalPrice,
                CAST(CASE WHEN b.CancelledUtc IS NULL THEN 0 ELSE 1 END AS bit)
            FROM dbo.Bookings b INNER JOIN dbo.Stations s ON s.Id = b.StationId
            WHERE UserId = @user
            ORDER BY CASE WHEN b.CancelledUtc IS NULL AND b.EndUtc > SYSUTCDATETIME() THEN 0 ELSE 1 END,
                CASE WHEN b.CancelledUtc IS NULL AND b.EndUtc > SYSUTCDATETIME() THEN b.StartUtc END,
                b.StartUtc DESC, b.Id DESC;
            """, connection);
        command.Parameters.Add("@user", SqlDbType.Int).Value = userId;

        using var reader = await command.ExecuteReaderAsync();
        var bookings = new List<Booking>();
        while (await reader.ReadAsync())
            bookings.Add(new Booking(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                Utc(reader.GetDateTime(3)), Utc(reader.GetDateTime(4)), reader.GetDecimal(5), reader.GetBoolean(6)));
        return bookings;
    }

    public async Task CancelAsync(int userId, int bookingId)
    {
        using var connection = await OpenAsync();
        using var command = new SqlCommand("""
            UPDATE dbo.Bookings SET CancelledUtc = SYSUTCDATETIME()
            WHERE Id = @id AND UserId = @user AND CancelledUtc IS NULL AND StartUtc > SYSUTCDATETIME();
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = bookingId;
        command.Parameters.Add("@user", SqlDbType.Int).Value = userId;
        if (await command.ExecuteNonQueryAsync() == 0)
            throw new ClubException("Отменить можно только свою бронь до начала сеанса.");
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        try
        {
            await connection.OpenAsync();
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static byte[] HashPassword(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static ClubUser ReadUser(SqlDataReader reader) => new(reader.GetInt32(0),
        reader.GetString(1), reader.GetString(2), reader.GetString(3), Utc(reader.GetDateTime(4)));
}
