namespace WinFormsApp2;

public partial class Form2
{
    private async Task<Control> BookingPageAsync(Station? preferred)
    {
        const int step = 15;
        DateTime now = DateTime.Now;
        int next = (int)now.TimeOfDay.TotalMinutes / step * step + step;
        while (TimeZoneInfo.Local.IsInvalidTime(now.Date.AddMinutes(next)) ||
            TimeZoneInfo.Local.IsAmbiguousTime(now.Date.AddMinutes(next)))
        {
            next += step;
        }
        var date = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            Width = 126,
            Font = new Font("Segoe UI", 10),
            MinDate = now.Date,
            MaxDate = now.Date.AddDays(30),
            Value = now.Date.AddMinutes(next).Date,
            AccessibleName = "Дата начала"
        };
        var time = Ui.Combo(Enumerable.Range(0, 24 * 60 / step)
            .Select(index => now.Date.AddMinutes(index * step).ToString("HH:mm")), 93);
        time.AccessibleName = "Время начала";
        time.SelectedIndex = next % (24 * 60) / step;
        int[] durations = Enumerable.Range(0, (480 - 30) / step + 1).Select(index => 30 + index * step).ToArray();
        var duration = Ui.Combo(durations.Select(DurationText), 126);
        duration.AccessibleName = "Длительность";
        duration.SelectedIndex = Array.IndexOf(durations, 90);
        BookingPeriod firstPeriod = ReadPeriod();
        List<Station> stations = await database.GetStationsAsync(firstPeriod);
        BookingPeriod? checkedPeriod = firstPeriod;
        int? selectedStationId = preferred?.Id;
        var zone = ZoneFilter(stations);
        zone.Width = 149;
        if (preferred is not null && zone.Items.Contains(preferred.Zone))
            zone.SelectedItem = preferred.Zone;

        var page = Page("Бронирование", "Выберите дату, время и длительность. Время отображается по часам компьютера.",
            null, 77, 39, 0, 103);
        var find = Ui.Button("Найти места");
        find.Width = 124;
        find.Height = 34;
        var filters = Toolbar(Field(date, "Дата"), Field(time, "Начало"), Field(duration, "Длительность"),
            Field(zone, "Зона"), find);
        filters.Padding = new Padding(0, 3, 0, 0);
        find.Margin = new Padding(0, 19, 0, 0);
        page.Controls.Add(filters, 0, 1);

        var interval = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var count = Ui.At(interval, "", new Rectangle(0, 0, 531, 31), 9.5f, Ui.Muted);
        var freeOnly = Ui.Check("Только свободные");
        freeOnly.Checked = preferred is null;
        freeOnly.Location = new Point(interval.Width - 165, 6);
        freeOnly.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        interval.Controls.Add(freeOnly);
        page.Controls.Add(interval, 0, 2);

        var grid = Ui.Grid(("Место", 12), ("Зона", 18), ("Оборудование", 40), ("За сеанс", 14), ("Статус", 16));
        grid.AccessibleName = "Доступность мест на выбранное время";
        page.Controls.Add(grid, 0, 3);
        var order = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0), BackColor = Ui.Surface };
        var orderTitle = Ui.At(order, "", new Rectangle(14, 7, 490, 34), 12, Ui.Ink, true);
        var orderDetails = Ui.At(order, "", new Rectangle(14, 44, 530, 29), 10, Ui.Muted);
        var book = RightButton(order, "Забронировать", 176, 26, true);
        page.Controls.Add(order, 0, 4);

        date.ValueChanged += (_, _) => InvalidateResults();
        time.SelectedIndexChanged += (_, _) => InvalidateResults();
        duration.SelectedIndexChanged += (_, _) => InvalidateResults();
        zone.SelectedIndexChanged += (_, _) => FillResults();
        freeOnly.CheckedChanged += (_, _) => FillResults();
        grid.CurrentCellChanged += (_, _) =>
        {
            if (grid.CurrentRow?.Tag is Station selected)
                selectedStationId = selected.Id;
            ShowOrder();
        };
        find.Click += async (_, _) => await RunAsync(() => FindAsync(selectedStationId),
            "Проверяем доступность мест…");
        book.Click += async (_, _) =>
        {
            if (grid.CurrentRow?.Tag is not Station { IsFree: true } station || checkedPeriod is not BookingPeriod period)
                return;

            decimal price = period.Price(station.HourlyRate);
            string when = Ui.TimeRange(period.StartUtc, period.EndUtc);
            if (MessageBox.Show(this, $"Место {station.Code} · {station.Zone}\n{when}\nСтоимость {Ui.Money(price)}",
                "Подтвердить бронирование", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            await RunAsync(async () =>
            {
                int id;
                try
                {
                    id = await database.BookAsync(user!.Id, station.Id, period, price);
                }
                catch (ClubException)
                {
                    InvalidateResults();
                    throw;
                }
                if (IsDisposed)
                    return;
                InvalidateResults();
                await FindAsync(station.Id);
                SetStatus($"Бронь №{id} подтверждена. Подробности в профиле.", Ui.Mint);
            }, "Сохраняем бронирование…");
        };
        FillResults();
        return page;

        BookingPeriod ReadPeriod() => BookingPeriod.FromLocal(date.Value, time.SelectedIndex * step, durations[duration.SelectedIndex]);

        void InvalidateResults()
        {
            checkedPeriod = null;
            FillResults();
        }

        async Task FindAsync(int? selectedId)
        {
            BookingPeriod period = ReadPeriod();
            List<Station> current = await database.GetStationsAsync(period);
            if (IsDisposed)
                return;
            stations = current;
            checkedPeriod = period;
            FillResults(selectedId);
        }

        void FillResults(int? selectedId = null)
        {
            int? requestedId = selectedId ?? selectedStationId;
            grid.Rows.Clear();
            if (checkedPeriod is BookingPeriod period)
            {
                foreach (Station station in stations.Where(station => (zone.SelectedIndex == 0 || zone.Text == station.Zone)
                    && (!freeOnly.Checked || station.IsFree)))
                {
                    Ui.GridRow(grid, station, StationColor(station), station.Code, station.Zone, station.Hardware,
                        Ui.Money(period.Price(station.HourlyRate)), station.Status);
                }
                count.Text = Ui.TimeRange(period.StartUtc, period.EndUtc) + $"  ·  Мест в списке: {grid.Rows.Count}";
                Ui.SelectFirst(grid, item => requestedId is int id && item is Station station && station.Id == id);
                if (grid.CurrentRow?.Tag is Station selected)
                    selectedStationId = selected.Id;
            }
            else
                count.Text = "Нажмите «Найти места», чтобы проверить выбранное время.";

            ShowOrder();
        }

        void ShowOrder()
        {
            Station? station = grid.CurrentRow?.Tag as Station;
            if (station is null || checkedPeriod is not BookingPeriod period)
            {
                orderTitle.Text = checkedPeriod is null ? "Выберите время сеанса" : "Мест по этим условиям нет";
                orderDetails.Text = checkedPeriod is null ? "От 30 минут до 8 часов · шаг 15 минут" : "Попробуйте другую зону или время.";
                book.Enabled = false;
                return;
            }

            orderTitle.Text = $"{station.Code} · {station.Zone} · {Ui.Money(period.Price(station.HourlyRate))}";
            orderDetails.Text = station.IsFree
                ? $"{Ui.TimeRange(period.StartUtc, period.EndUtc)}  ·  {Ui.Money(station.HourlyRate)} / ч"
                : $"{station.Status} в выбранный интервал";
            book.Enabled = station.IsFree;
        }
    }

    private async Task<Control> ProfilePageAsync()
    {
        ClubUser account = user!;
        List<Booking> bookings = await database.GetBookingsAsync(account.Id);
        var page = Page("Профиль", "Данные аккаунта и история бронирований", Section.Profile, 124, 48, 0, 69);
        var details = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Ui.Surface };
        Ui.At(details, account.DisplayName, new Rectangle(15, 6, 650, 46), 20, Ui.Ink, true);
        Ui.At(details, $"@{account.Login}   ·   {account.Phone}", new Rectangle(17, 53, 650, 27), 11, Ui.Muted);
        Ui.At(details, "В клубе с " + account.CreatedUtc.ToLocalTime().ToString("d MMMM yyyy", Ui.Russian),
            new Rectangle(17, 81, 650, 23), 9.5f, Ui.Muted);
        page.Controls.Add(details, 0, 1);

        var bookingsHeading = Ui.Label("Мои бронирования", 14, Ui.Ink, true);
        bookingsHeading.Dock = DockStyle.Fill;
        page.Controls.Add(bookingsHeading, 0, 2);
        var grid = Ui.Grid(("Бронь", 11), ("Место", 13), ("Зона", 17), ("Сеанс", 33), ("Сумма", 10), ("Статус", 16));
        grid.AccessibleName = "Мои бронирования";
        page.Controls.Add(grid, 0, 3);

        var actions = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 9, 0, 0), BackColor = Ui.Surface };
        var note = Ui.At(actions, "", new Rectangle(14, 8, 521, 42), 9.5f, Ui.Muted);
        var cancel = RightButton(actions, "Отменить бронь", 176, 10, false);
        page.Controls.Add(actions, 0, 4);
        grid.CurrentCellChanged += (_, _) => UpdateActions();
        cancel.Click += async (_, _) =>
        {
            if (grid.CurrentRow?.Tag is not Booking { CanCancel: true } booking)
                return;
            if (MessageBox.Show(this, $"Отменить бронь №{booking.Id} на {Ui.TimeRange(booking.StartUtc, booking.EndUtc)}?",
                "Отмена бронирования", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            await RunAsync(async () =>
            {
                await database.CancelAsync(account.Id, booking.Id);
                if (IsDisposed)
                    return;
                // Keep the confirmed change visible even if the following list refresh fails.
                bookings = bookings.Select(item => item.Id == booking.Id ? item with { IsCancelled = true } : item).ToList();
                FillBookings(booking.Id);
                bookings = await database.GetBookingsAsync(account.Id);
                if (!IsDisposed)
                    FillBookings(booking.Id);
                SetStatus($"Бронь №{booking.Id} отменена.", Ui.Mint);
            }, "Отменяем бронь…");
        };
        FillBookings();
        return page;

        void FillBookings(int? selectedId = null)
        {
            grid.Rows.Clear();
            foreach (Booking booking in bookings)
            {
                Color color = booking.IsCancelled ? Ui.Error : booking.CanCancel ? Ui.Mint
                    : booking.EndUtc > DateTime.UtcNow ? Ui.Amber : Ui.Muted;
                Ui.GridRow(grid, booking, color, $"№{booking.Id}", booking.Code, booking.Zone,
                    Ui.TimeRange(booking.StartUtc, booking.EndUtc), Ui.Money(booking.TotalPrice), booking.Status);
            }
            Ui.SelectFirst(grid, item => selectedId is int id && item is Booking booking && booking.Id == id);
            UpdateActions();
        }

        void UpdateActions()
        {
            cancel.Enabled = grid.CurrentRow?.Tag is Booking { CanCancel: true };
            note.Text = bookings.Count == 0 ? "У вас пока нет бронирований." : "Бронь можно отменить до начала сеанса.";
        }
    }

    private static Panel Field(Control control, string caption)
    {
        var group = new Panel { Width = control.Width, Height = 57 };
        Ui.At(group, caption, new Rectangle(0, 0, group.Width, 20), 9, Ui.Muted, true);
        control.Location = new Point(0, 21);
        group.Controls.Add(control);
        return group;
    }

    private static string DurationText(int minutes)
    {
        int hours = minutes / 60;
        int remainder = minutes % 60;
        if (hours == 0)
            return $"{remainder} мин";
        return remainder == 0 ? $"{hours} ч" : $"{hours} ч {remainder} мин";
    }
}
