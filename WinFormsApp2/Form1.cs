using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace WinFormsApp2;

public partial class Form1 : Form
{
    private readonly ClubDatabase database = new();
    private readonly TextBox login = Ui.TextBox("Например, pixel_player", 32);
    private readonly TextBox displayName = Ui.TextBox("Имя для профиля", 60);
    private readonly TextBox phone = Ui.TextBox("+7 900 000-00-00", 22);
    private readonly TextBox password = Ui.TextBox("", 128);
    private readonly TextBox confirmation = Ui.TextBox("", 128);
    private readonly CheckBox consent = Ui.Check("Согласен на хранение данных аккаунта");
    private readonly Button signInTab = Ui.Button("Вход");
    private readonly Button registerTab = Ui.Button("Регистрация");
    private readonly Button submit = Ui.Button("Войти", primary: true);
    private readonly Label message = Ui.Label("", 9.5f, Ui.Error);
    private readonly Label hint = Ui.Label("", 10.5f, Ui.Muted);
    private readonly Label loginLabel;
    private readonly Label nameLabel;
    private readonly Label phoneLabel;
    private readonly Label passwordLabel;
    private readonly Label confirmationLabel;
    private bool registering;
    private bool busy;

    public Form1()
    {
        InitializeComponent();
        brandPanel.Paint += (_, e) => Ui.PaintArtwork(brandPanel, e);
        Ui.At(brandPanel, "КОМПЬЮТЕРНЫЙ КЛУБ", new Rectangle(38, 46, 350, 30), 10, Ui.Mint, true);
        Ui.At(brandPanel, "Игровые ПК, PlayStation 5\r\nи Xbox Series X", new Rectangle(38, 324, 360, 70), 15, Ui.Ink);
        Ui.At(brandPanel, "ОТКРЫТ КРУГЛОСУТОЧНО", new Rectangle(38, 588, 360, 28), 10, Ui.Mint, true);

        hint.Bounds = new Rectangle(40, 82, 397, 28);
        signInTab.Bounds = new Rectangle(40, 123, 190, 38);
        registerTab.Bounds = new Rectangle(242, 123, 190, 38);
        signInTab.TabIndex = 0;
        registerTab.TabIndex = 1;
        authPanel.Controls.AddRange([hint, signInTab, registerTab, consent, submit, message]);
        loginLabel = AddField("Логин", login, 2);
        nameLabel = AddField("Имя", displayName, 3);
        phoneLabel = AddField("Телефон", phone, 4);
        passwordLabel = AddField("Пароль", password, 5);
        confirmationLabel = AddField("Повторите пароль", confirmation, 6);
        password.UseSystemPasswordChar = true;
        confirmation.UseSystemPasswordChar = true;
        consent.TabIndex = 7;
        submit.TabIndex = 8;
        message.AutoEllipsis = false;
        message.TextAlign = ContentAlignment.TopLeft;
        signInTab.Click += (_, _) => SetMode(false);
        registerTab.Click += (_, _) => SetMode(true);
        submit.Click += async (_, _) => await SubmitAsync();
        AcceptButton = submit;
        SetMode(false);
        Shown += (_, _) => login.Focus();
    }

    private Label AddField(string title, TextBox input, int tabIndex)
    {
        var label = Ui.Label(title, 9.5f, Ui.Muted, true);
        input.AccessibleName = title;
        input.TabIndex = tabIndex;
        authPanel.Controls.AddRange([label, input]);
        return label;
    }

    private void PlaceField(Label label, TextBox input, int top)
    {
        label.Bounds = BoundsAt(40, top, 392, 20);
        input.Bounds = BoundsAt(40, top + 22, 392, 28);
    }

    private Rectangle BoundsAt(int x, int y, int width, int height)
    {
        int dpi = IsHandleCreated ? DeviceDpi : 96;
        return new Rectangle(x * dpi / 96, y * dpi / 96, width * dpi / 96, height * dpi / 96);
    }

    private void SetMode(bool createAccount)
    {
        registering = createAccount;
        authCaption.Text = registering ? "Создать аккаунт" : "Вход в клуб";
        hint.Text = registering ? "Аккаунт нужен для управления бронированиями." : "Войдите, чтобы выбрать место и время.";
        signInTab.BackColor = registering ? Ui.Input : Ui.Active;
        registerTab.BackColor = registering ? Ui.Active : Ui.Input;
        nameLabel.Visible = displayName.Visible = registering;
        phoneLabel.Visible = phone.Visible = registering;
        confirmationLabel.Visible = confirmation.Visible = registering;
        consent.Visible = registering;
        PlaceField(loginLabel, login, 176);
        PlaceField(nameLabel, displayName, 238);
        PlaceField(phoneLabel, phone, 300);
        PlaceField(passwordLabel, password, registering ? 362 : 244);
        PlaceField(confirmationLabel, confirmation, 424);
        consent.Location = BoundsAt(39, 489, 0, 0).Location;
        submit.Bounds = BoundsAt(40, registering ? 528 : 328, 392, 43);
        submit.Text = registering ? "Зарегистрироваться" : "Войти";
        message.Bounds = BoundsAt(40, registering ? 584 : 387, 392, 50);
        message.Text = "";
        password.Clear();
        confirmation.Clear();
        login.Focus();
    }

    private async Task SubmitAsync()
    {
        if (busy)
            return;

        string loginText = login.Text.Trim();
        string nameText = displayName.Text.Trim();
        string phoneText = phone.Text.Trim();
        string passwordText = password.Text;
        bool creating = registering;
        try
        {
            ValidateForm(loginText, nameText, phoneText, passwordText, creating);
            busy = true;
            authPanel.Enabled = false;
            message.ForeColor = Ui.Muted;
            message.Text = "Подключаемся к SQL Server…";
            await database.InitializeAsync();

            ClubUser user = creating
                ? await database.RegisterAsync(loginText, nameText, phoneText, passwordText)
                : await database.SignInAsync(loginText, passwordText);
            if (IsDisposed)
                return;

            password.Clear();
            confirmation.Clear();
            displayName.Clear();
            phone.Clear();
            consent.Checked = false;
            Hide();
            using var club = new Form2(database, user);
            if (club.ShowDialog(this) == DialogResult.OK)
            {
                SetMode(false);
                Show();
                login.Focus();
            }
            else
                Close();
        }
        catch (ClubException error)
        {
            ShowError(error.Message);
        }
        catch (SqlException error)
        {
            ShowError($"SQL Server недоступен или база не настроена. Код ошибки {error.Number}. Повторите попытку.");
        }
        catch (ArgumentException)
        {
            ShowError("Проверьте строку подключения PIXEL_CLUB_SQL.");
        }
        finally
        {
            busy = false;
            if (!IsDisposed)
                authPanel.Enabled = true;
        }
    }

    private void ValidateForm(string loginText, string name, string telephone, string secret, bool creating)
    {
        if (!Regex.IsMatch(loginText, @"\A[\p{L}\p{N}_.-]{3,32}\z"))
            throw new ClubException("Логин должен содержать от 3 до 32 букв, цифр или символов . _ -");
        if (!creating && secret.Length == 0)
            throw new ClubException("Введите пароль.");
        if (!creating)
            return;

        if (name.Length < 2 || name.Any(char.IsControl))
            throw new ClubException("Укажите имя длиной от двух символов.");
        if (!Regex.IsMatch(telephone, @"\A\+?[0-9 ()-]+\z") || telephone.Count(char.IsAsciiDigit) is < 10 or > 15)
            throw new ClubException("Укажите телефон с 10–15 цифрами.");
        if (secret.Length < 8 || string.IsNullOrWhiteSpace(secret))
            throw new ClubException("Пароль должен содержать не менее 8 символов.");
        if (confirmation.Text != secret)
            throw new ClubException("Пароли не совпадают.");
        if (!consent.Checked)
            throw new ClubException("Подтвердите согласие на хранение данных аккаунта.");
    }

    private void ShowError(string error)
    {
        if (IsDisposed)
            return;
        message.ForeColor = Ui.Error;
        message.Text = error;
    }
}
