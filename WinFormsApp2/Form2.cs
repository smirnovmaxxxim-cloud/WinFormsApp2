using Microsoft.Data.SqlClient;

namespace WinFormsApp2;

public partial class Form2 : Form
{
    private enum Section { Information, Catalog, Booking, Profile }

    private readonly ClubDatabase database;
    private readonly ClubUser? user;
    private readonly Panel viewport = new() { Dock = DockStyle.Fill, BackColor = Ui.Background };
    private readonly Label status = Ui.Label("", 9.5f, Ui.Muted);
    private readonly Label sqlStatus = Ui.Label("SQL Server", 9, Ui.Muted, true);
    private readonly Button logout = Ui.Button("Выйти из аккаунта");
    private readonly Button[] navigation;
    private Section section;
    private bool busy;

    public Form2() : this(new ClubDatabase(), null) { }

    internal Form2(ClubDatabase database, ClubUser? user)
    {
        this.database = database;
        this.user = user;
        InitializeComponent();
        Ui.At(sidebarPanel, "КОМПЬЮТЕРНЫЙ КЛУБ", new Rectangle(20, 63, 185, 24), 8.5f, Ui.Mint, true);
        var accountPanel = new Panel { Dock = DockStyle.Bottom, Height = 108 };
        Ui.At(accountPanel, user?.DisplayName ?? "", new Rectangle(18, 2, 186, 30), 10, Ui.Ink, true);
        logout.Bounds = new Rectangle(16, 42, 192, 39);
        logout.Click += (_, _) => DialogResult = DialogResult.OK;
        accountPanel.Controls.Add(logout);
        sidebarPanel.Controls.Add(accountPanel);

        navigation = [informationButton, catalogButton, bookingButton, profileButton];
        for (int index = 0; index < navigation.Length; index++)
        {
            Section target = (Section)index;
            navigation[index].Click += async (_, _) => await NavigateAsync(target);
            navigation[index].FlatAppearance.MouseOverBackColor = Ui.Active;
        }
        UpdateNavigation();

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 35, Padding = new Padding(24, 0, 24, 0) };
        status.Dock = DockStyle.Fill;
        sqlStatus.Dock = DockStyle.Right;
        sqlStatus.TextAlign = ContentAlignment.MiddleRight;
        sqlStatus.Width = 142;
        footer.Controls.Add(status);
        footer.Controls.Add(sqlStatus);
        pageHost.Controls.Add(viewport);
        pageHost.Controls.Add(footer);
        Shown += async (_, _) => await NavigateAsync(Section.Information);
    }

    private async Task NavigateAsync(Section target, Station? preferred = null)
    {
        await RunAsync(async () =>
        {
            Control view = target switch
            {
                Section.Information => await InformationPageAsync(),
                Section.Catalog => await CatalogPageAsync(),
                Section.Booking => await BookingPageAsync(preferred),
                Section.Profile => await ProfilePageAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(target))
            };
            if (IsDisposed)
            {
                view.Dispose();
                return;
            }

            viewport.SuspendLayout();
            if (viewport.Controls.Count != 0)
                viewport.Controls[0].Dispose();
            if (DeviceDpi != 96)
                view.Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
            viewport.Controls.Add(view);
            viewport.ResumeLayout();
            section = target;
            UpdateNavigation();
        }, "Загружаем данные клуба…");
    }

    private async Task RunAsync(Func<Task> operation, string pending)
    {
        if (busy || user is null || IsDisposed)
            return;

        busy = true;
        viewport.Enabled = logout.Enabled = false;
        foreach (Button button in navigation)
            button.Enabled = false;
        SetStatus(pending, Ui.Muted);
        try
        {
            await operation();
            if (IsDisposed)
                return;
            sqlStatus.Text = "●  SQL подключён";
            sqlStatus.ForeColor = Ui.Mint;
            if (status.Text == pending)
                SetStatus("", Ui.Muted);
        }
        catch (ClubException error)
        {
            SetStatus(error.Message, Ui.Amber);
        }
        catch (SqlException error)
        {
            if (!IsDisposed)
            {
                sqlStatus.Text = "●  Ошибка SQL";
                sqlStatus.ForeColor = Ui.Error;
                SetStatus($"Ошибка SQL Server ({error.Number}). Повторите действие.", Ui.Error);
            }
        }
        finally
        {
            busy = false;
            if (!IsDisposed)
            {
                viewport.Enabled = logout.Enabled = true;
                foreach (Button button in navigation)
                    button.Enabled = true;
            }
        }
    }

    private void SetStatus(string text, Color color)
    {
        if (IsDisposed)
            return;
        status.Text = text;
        status.ForeColor = color;
    }

    private void UpdateNavigation()
    {
        for (int index = 0; index < navigation.Length; index++)
            navigation[index].BackColor = index == (int)section ? Ui.Active : Ui.Surface;
    }

    private TableLayoutPanel Page(string title, string subtitle, Section? refreshSection, params int[] rowHeights)
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 13, 24, 0),
            Margin = Padding.Empty,
            ColumnCount = 1,
            RowCount = rowHeights.Length + 1
        };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        foreach (int height in rowHeights)
            page.RowStyles.Add(height > 0 ? new RowStyle(SizeType.Absolute, height) : new RowStyle(SizeType.Percent, 100));

        var heading = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        Ui.At(heading, title, new Rectangle(0, 0, 650, 43), 25, Ui.Ink, true);
        Ui.At(heading, subtitle, new Rectangle(1, 44, 650, 22), 10, Ui.Muted);
        if (refreshSection is Section current)
        {
            Button refresh = Ui.Button("Обновить");
            refresh.Size = new Size(114, 34);
            refresh.Location = new Point(heading.Width - refresh.Width, 10);
            refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            refresh.Click += async (_, _) => await NavigateAsync(current);
            heading.Controls.Add(refresh);
        }
        page.Controls.Add(heading, 0, 0);
        return page;
    }

    private async Task<Control> InformationPageAsync()
    {
        Task<List<Station>> stationTask = database.GetStationsAsync();
        Task<List<Game>> gameTask = database.GetGamesAsync();
        await Task.WhenAll(stationTask, gameTask);
        List<Station> stations = await stationTask;
        List<Game> games = await gameTask;

        var page = Page("Информация и игры", "Статус клуба и библиотека игр", Section.Information, 143, 84, 65, 0, 29);
        var hero = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), BackColor = Ui.Surface };
        hero.Paint += (_, e) => Ui.PaintArtwork(hero, e);
        Ui.At(hero, "●  ОТКРЫТО 24/7", new Rectangle(18, 12, 415, 24), 9, Ui.Mint, true);
        Ui.At(hero, "Игровые ПК, PS5 и Xbox Series X", new Rectangle(18, 40, 650, 41), 22, Ui.Ink, true);
        Ui.At(hero, "Wi-Fi · гарнитуры · зона отдыха. Начало сеанса можно выбрать с шагом 15 минут.",
            new Rectangle(19, 89, 690, 26), 10, Ui.Ink);
        page.Controls.Add(hero, 0, 1);

        var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 3, RowCount = 1 };
        int freePcs = stations.Count(station => station.Kind == "ПК" && station.IsFree);
        int freeConsoles = stations.Count(station => station.Kind == "Консоль" && station.IsFree);
        int availableGames = games.Count(game => game.IsAvailable);
        AddMetric($"{freePcs} из {stations.Count(station => station.Kind == "ПК")}", "ПК свободно сейчас", 0);
        AddMetric($"{freeConsoles} из {stations.Count(station => station.Kind == "Консоль")}", "Консолей свободно сейчас", 1);
        AddMetric(availableGames.ToString(), "Игр доступно", 2);
        page.Controls.Add(metrics, 0, 2);

        var search = Ui.TextBox("Найти игру", 90);
        search.AccessibleName = "Поиск игры";
        search.Width = 221;
        var platform = Ui.Combo(["Все платформы", "ПК", "PS5", "Xbox"], 145);
        platform.AccessibleName = "Платформа";
        var genre = Ui.Combo(new[] { "Все жанры" }.Concat(games.Select(game => game.Genre).Distinct().Order()), 151);
        genre.AccessibleName = "Жанр";
        var gameCount = Ui.Label("", 9, Ui.Muted);
        var toolbar = Toolbar(Field(search, "Поиск игры"), Field(platform, "Платформа"), Field(genre, "Жанр"));
        toolbar.Padding = new Padding(0, 6, 0, 0);
        page.Controls.Add(toolbar, 0, 3);

        var grid = Ui.Grid(("Игра", 41), ("Жанр", 16), ("Платформы", 25), ("Статус", 18));
        grid.AccessibleName = "Библиотека игр";
        page.Controls.Add(grid, 0, 4);
        gameCount.Dock = DockStyle.Fill;
        page.Controls.Add(gameCount, 0, 5);

        search.TextChanged += (_, _) => FillGames();
        platform.SelectedIndexChanged += (_, _) => FillGames();
        genre.SelectedIndexChanged += (_, _) => FillGames();
        FillGames();
        return page;

        void AddMetric(string value, string description, int index)
        {
            metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Surface, Margin = new Padding(0, 0, index == 2 ? 0 : 10, 4) };
            Ui.At(card, value, new Rectangle(14, 4, 175, 40), 21, Ui.Mint, true);
            Ui.At(card, description, new Rectangle(15, 45, 195, 23), 9.5f, Ui.Muted);
            metrics.Controls.Add(card, index, 0);
        }

        void FillGames()
        {
            grid.Rows.Clear();
            foreach (Game game in games.Where(game => game.Title.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)
                && (platform.SelectedIndex == 0 || game.Platform.Split(" / ").Contains(platform.Text))
                && (genre.SelectedIndex == 0 || genre.Text == game.Genre)))
            {
                Ui.GridRow(grid, game, game.IsAvailable ? Ui.Mint : Ui.Amber,
                    game.Title, game.Genre, game.Platform, game.IsAvailable ? "Доступна" : "На обновлении");
            }
            gameCount.Text = grid.Rows.Count == 0 ? "По этим фильтрам игр нет." : $"Показано игр: {grid.Rows.Count} из {games.Count}";
        }
    }

    private async Task<Control> CatalogPageAsync()
    {
        List<Station> stations = await database.GetStationsAsync();
        var page = Page("Каталог", "Игровые места, оборудование, тарифы и состояние на текущий момент", Section.Catalog, 66, 0, 101);
        var kind = Ui.Combo(["Все места", "ПК", "Консоль"], 145);
        kind.AccessibleName = "Тип места";
        var zone = ZoneFilter(stations);
        var search = Ui.TextBox("Номер места или модель", 60);
        search.Width = 224;
        search.AccessibleName = "Поиск места";
        var toolbar = Toolbar(Field(kind, "Тип места"), Field(zone, "Зона"), Field(search, "Поиск по номеру или модели"));
        toolbar.Padding = new Padding(0, 4, 0, 0);
        page.Controls.Add(toolbar, 0, 1);

        var grid = Ui.Grid(("Место", 12), ("Зона", 17), ("Оборудование", 43), ("За час", 12), ("Статус", 16));
        grid.AccessibleName = "Каталог мест";
        page.Controls.Add(grid, 0, 2);

        var detail = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Surface, Margin = new Padding(0, 10, 0, 0) };
        Label name = Ui.At(detail, "", new Rectangle(14, 5, 490, 31), 12, Ui.Ink, true);
        Label specs = Ui.At(detail, "", new Rectangle(14, 40, 526, 32), 10, Ui.Muted);
        Button choose = RightButton(detail, "Выбрать время", 172, 24, true);
        choose.Click += async (_, _) =>
        {
            if (grid.CurrentRow?.Tag is Station station)
                await NavigateAsync(Section.Booking, station);
        };
        page.Controls.Add(detail, 0, 3);

        grid.CurrentCellChanged += (_, _) => UpdateDetails();
        kind.SelectedIndexChanged += (_, _) => FillStations();
        zone.SelectedIndexChanged += (_, _) => FillStations();
        search.TextChanged += (_, _) => FillStations();
        FillStations();
        return page;

        void FillStations()
        {
            grid.Rows.Clear();
            string query = search.Text.Trim();
            foreach (Station station in stations.Where(station => (kind.SelectedIndex == 0 || kind.Text == station.Kind)
                && (zone.SelectedIndex == 0 || zone.Text == station.Zone)
                && (station.Code.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || station.Hardware.Contains(query, StringComparison.CurrentCultureIgnoreCase))))
            {
                Ui.GridRow(grid, station, StationColor(station), station.Code, station.Zone,
                    station.Hardware, Ui.Money(station.HourlyRate), station.Status);
            }
            Ui.SelectFirst(grid);
            UpdateDetails();
        }

        void UpdateDetails()
        {
            Station? station = grid.CurrentRow?.Tag as Station;
            name.Text = station is null ? "Мест по этим фильтрам нет" : $"{station.Code} · {station.Zone} · {Ui.Money(station.HourlyRate)} / ч";
            specs.Text = station?.Peripherals ?? "";
            choose.Enabled = station?.IsActive == true;
        }
    }

    private static Color StationColor(Station station) => station.IsFree ? Ui.Mint : station.IsActive ? Ui.Amber : Ui.Muted;

    private static ComboBox ZoneFilter(IEnumerable<Station> stations)
    {
        ComboBox zones = Ui.Combo(new[] { "Все зоны" }.Concat(stations.Select(station => station.Zone).Distinct()), 155);
        zones.AccessibleName = "Зона";
        return zones;
    }

    private static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = new Padding(0, 11, 0, 0)
        };
        foreach (Control control in controls)
        {
            control.Margin = new Padding(0, 0, 10, 0);
            toolbar.Controls.Add(control);
        }
        return toolbar;
    }

    private static Button RightButton(Panel parent, string text, int width, int top, bool primary)
    {
        Button button = Ui.Button(text, primary);
        button.Size = new Size(width, 39);
        button.Location = new Point(parent.Width - width - 14, top);
        button.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        parent.Controls.Add(button);
        return button;
    }

    private void informationButton_Click(object sender, EventArgs e)
    {

    }
}
