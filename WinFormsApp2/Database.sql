IF OBJECT_ID(N'dbo.ClubUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubUsers (
        Id int IDENTITY PRIMARY KEY,
        Login nvarchar(32) COLLATE Latin1_General_100_CI_AS NOT NULL UNIQUE,
        DisplayName nvarchar(60) NOT NULL,
        Phone nvarchar(22) NOT NULL,
        PasswordSalt binary(16) NOT NULL,
        PasswordHash binary(32) NOT NULL,
        PasswordIterations int NOT NULL,
        CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.Stations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Stations (
        Id int IDENTITY PRIMARY KEY,
        Code nvarchar(20) NOT NULL UNIQUE,
        Zone nvarchar(30) NOT NULL,
        Kind nvarchar(12) NOT NULL CHECK (Kind IN (N'ПК', N'Консоль')),
        Hardware nvarchar(140) NOT NULL,
        Peripherals nvarchar(120) NOT NULL,
        HourlyRate int NOT NULL CHECK (HourlyRate > 0),
        IsActive bit NOT NULL DEFAULT 1
    );

    INSERT dbo.Stations (Code, Zone, Kind, Hardware, Peripherals, HourlyRate, IsActive)
    SELECT CONCAT(z.Prefix, RIGHT(CONCAT('0', n.Number), 2)),
           z.Zone, z.Kind, z.Hardware, z.Peripherals, z.HourlyRate,
           CASE WHEN z.Prefix = N'P-' AND n.Number = 8 THEN 0 ELSE 1 END
    FROM (VALUES
        (N'A-', N'Arena', N'ПК', N'Ryzen 5 7600 · RTX 4060 · 16 ГБ', N'24″ FHD 165 Гц · Logitech G102 · HyperX Cloud', 160, 8),
        (N'P-', N'Pro', N'ПК', N'Ryzen 7 7800X3D · RTX 4070 Super · 32 ГБ', N'27″ QHD 240 Гц · Logitech G Pro X · HyperX Cloud III', 240, 8),
        (N'V-', N'VIP', N'ПК', N'Ryzen 7 9800X3D · RTX 5080 · 32 ГБ', N'27″ OLED QHD 360 Гц · Razer Viper V3 Pro', 360, 4),
        (N'PS-', N'Console Lounge', N'Консоль', N'PlayStation 5 · SSD 1 ТБ', N'55″ 4K 120 Гц · 2 DualSense · диван', 320, 4),
        (N'XB-', N'Console Lounge', N'Консоль', N'Xbox Series X · SSD 1 ТБ', N'55″ 4K 120 Гц · 2 геймпада Xbox · диван', 300, 2)
    ) z(Prefix, Zone, Kind, Hardware, Peripherals, HourlyRate, SlotCount)
    CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8)) n(Number)
    WHERE n.Number <= z.SlotCount
    ORDER BY z.Prefix, n.Number;
END;

IF OBJECT_ID(N'dbo.Games', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Games (
        Id int IDENTITY PRIMARY KEY,
        Title nvarchar(90) NOT NULL UNIQUE,
        Genre nvarchar(35) NOT NULL,
        Platform nvarchar(30) NOT NULL,
        IsAvailable bit NOT NULL DEFAULT 1,
        IsFeatured bit NOT NULL DEFAULT 0
    );

    INSERT dbo.Games (Title, Genre, Platform, IsAvailable, IsFeatured) VALUES
    (N'Counter-Strike 2', N'Шутер', N'ПК', 1, 1),
    (N'Valorant', N'Шутер', N'ПК', 1, 1),
    (N'Dota 2', N'MOBA', N'ПК', 1, 1),
    (N'EA Sports FC 26', N'Спорт', N'ПК / PS5 / Xbox', 1, 1),
    (N'Tekken 8', N'Файтинг', N'ПК / PS5 / Xbox', 1, 1),
    (N'Forza Horizon 5', N'Гонки', N'ПК / PS5 / Xbox', 1, 1),
    (N'League of Legends', N'MOBA', N'ПК', 1, 0),
    (N'Apex Legends', N'Шутер', N'ПК / PS5 / Xbox', 1, 0),
    (N'Fortnite', N'Шутер', N'ПК / PS5 / Xbox', 1, 0),
    (N'Overwatch 2', N'Шутер', N'ПК / PS5 / Xbox', 1, 0),
    (N'Rainbow Six Siege', N'Шутер', N'ПК / PS5 / Xbox', 1, 0),
    (N'PUBG: Battlegrounds', N'Шутер', N'ПК / PS5 / Xbox', 0, 0),
    (N'Minecraft', N'Песочница', N'ПК / PS5 / Xbox', 1, 0),
    (N'Helldivers 2', N'Кооператив', N'ПК / PS5 / Xbox', 1, 0),
    (N'It Takes Two', N'Кооператив', N'ПК / PS5 / Xbox', 1, 0),
    (N'Overcooked! All You Can Eat', N'Кооператив', N'ПК / PS5 / Xbox', 1, 0),
    (N'Lethal Company', N'Кооператив', N'ПК', 1, 0),
    (N'Split Fiction', N'Кооператив', N'ПК / PS5 / Xbox', 1, 0),
    (N'Elden Ring', N'Ролевая', N'ПК / PS5 / Xbox', 1, 0),
    (N'Cyberpunk 2077', N'Ролевая', N'ПК / PS5 / Xbox', 1, 0),
    (N'Baldur''s Gate 3', N'Ролевая', N'ПК / PS5 / Xbox', 1, 0),
    (N'Civilization VII', N'Стратегия', N'ПК / PS5 / Xbox', 0, 0),
    (N'Age of Empires IV', N'Стратегия', N'ПК / Xbox', 1, 0),
    (N'Gran Turismo 7', N'Гонки', N'PS5', 1, 0),
    (N'Rocket League', N'Спорт', N'ПК / PS5 / Xbox', 1, 0),
    (N'NBA 2K26', N'Спорт', N'ПК / PS5 / Xbox', 1, 0),
    (N'Mortal Kombat 1', N'Файтинг', N'ПК / PS5 / Xbox', 1, 0),
    (N'Street Fighter 6', N'Файтинг', N'ПК / PS5 / Xbox', 1, 0),
    (N'Astro Bot', N'Платформер', N'PS5', 1, 0),
    (N'Halo Infinite', N'Шутер', N'ПК / Xbox', 1, 0);
END;

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings (
        Id int IDENTITY PRIMARY KEY,
        UserId int NOT NULL REFERENCES dbo.ClubUsers(Id),
        StationId int NOT NULL REFERENCES dbo.Stations(Id),
        StartUtc datetime2(0) NOT NULL,
        EndUtc datetime2(0) NOT NULL,
        TotalPrice decimal(10,2) NOT NULL CHECK (TotalPrice >= 0),
        CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        CancelledUtc datetime2(0) NULL,
        CONSTRAINT CK_Bookings_Range CHECK (EndUtc > StartUtc)
    );
    CREATE INDEX IX_Bookings_StationStart ON dbo.Bookings (StationId, StartUtc)
        INCLUDE (EndUtc) WHERE CancelledUtc IS NULL;
    CREATE INDEX IX_Bookings_UserStart ON dbo.Bookings (UserId, StartUtc DESC);
END;
