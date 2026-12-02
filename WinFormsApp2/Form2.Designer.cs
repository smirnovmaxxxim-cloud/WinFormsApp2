namespace WinFormsApp2;

partial class Form2
{
    private Panel sidebarPanel;
    private Panel pageHost;
    private Label logo;
    private Button informationButton;
    private Button catalogButton;
    private Button bookingButton;
    private Button profileButton;

    private void InitializeComponent()
    {
        sidebarPanel = new Panel();
        logo = new Label();
        informationButton = new Button();
        catalogButton = new Button();
        bookingButton = new Button();
        profileButton = new Button();
        pageHost = new Panel();
        sidebarPanel.SuspendLayout();
        SuspendLayout();
        // 
        // sidebarPanel
        // 
        sidebarPanel.BackColor = Color.FromArgb(20, 23, 35);
        sidebarPanel.Controls.Add(logo);
        sidebarPanel.Controls.Add(informationButton);
        sidebarPanel.Controls.Add(catalogButton);
        sidebarPanel.Controls.Add(bookingButton);
        sidebarPanel.Controls.Add(profileButton);
        sidebarPanel.Dock = DockStyle.Left;
        sidebarPanel.Location = new Point(0, 0);
        sidebarPanel.Name = "sidebarPanel";
        sidebarPanel.Size = new Size(224, 727);
        sidebarPanel.TabIndex = 1;
        // 
        // logo
        // 
        logo.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        logo.ForeColor = Color.FromArgb(244, 245, 253);
        logo.Location = new Point(18, 23);
        logo.Name = "logo";
        logo.Size = new Size(196, 38);
        logo.TabIndex = 0;
        logo.Text = "Pixel District";
        // 
        // informationButton
        // 
        informationButton.BackColor = Color.FromArgb(26, 30, 45);
        informationButton.FlatAppearance.BorderSize = 0;
        informationButton.FlatStyle = FlatStyle.Flat;
        informationButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        informationButton.ForeColor = Color.FromArgb(244, 245, 253);
        informationButton.Location = new Point(16, 122);
        informationButton.Name = "informationButton";
        informationButton.Padding = new Padding(10, 0, 0, 0);
        informationButton.Size = new Size(192, 42);
        informationButton.TabIndex = 0;
        informationButton.Text = "Информация и игры";
        informationButton.TextAlign = ContentAlignment.MiddleLeft;
        informationButton.UseVisualStyleBackColor = false;
        informationButton.Click += informationButton_Click;
        // 
        // catalogButton
        // 
        catalogButton.BackColor = Color.FromArgb(26, 30, 45);
        catalogButton.FlatAppearance.BorderSize = 0;
        catalogButton.FlatStyle = FlatStyle.Flat;
        catalogButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        catalogButton.ForeColor = Color.FromArgb(244, 245, 253);
        catalogButton.Location = new Point(16, 173);
        catalogButton.Name = "catalogButton";
        catalogButton.Padding = new Padding(10, 0, 0, 0);
        catalogButton.Size = new Size(192, 42);
        catalogButton.TabIndex = 1;
        catalogButton.Text = "Каталог";
        catalogButton.TextAlign = ContentAlignment.MiddleLeft;
        catalogButton.UseVisualStyleBackColor = false;
        // 
        // bookingButton
        // 
        bookingButton.BackColor = Color.FromArgb(26, 30, 45);
        bookingButton.FlatAppearance.BorderSize = 0;
        bookingButton.FlatStyle = FlatStyle.Flat;
        bookingButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        bookingButton.ForeColor = Color.FromArgb(244, 245, 253);
        bookingButton.Location = new Point(16, 224);
        bookingButton.Name = "bookingButton";
        bookingButton.Padding = new Padding(10, 0, 0, 0);
        bookingButton.Size = new Size(192, 42);
        bookingButton.TabIndex = 2;
        bookingButton.Text = "Бронирование";
        bookingButton.TextAlign = ContentAlignment.MiddleLeft;
        bookingButton.UseVisualStyleBackColor = false;
        // 
        // profileButton
        // 
        profileButton.BackColor = Color.FromArgb(26, 30, 45);
        profileButton.FlatAppearance.BorderSize = 0;
        profileButton.FlatStyle = FlatStyle.Flat;
        profileButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        profileButton.ForeColor = Color.FromArgb(244, 245, 253);
        profileButton.Location = new Point(16, 275);
        profileButton.Name = "profileButton";
        profileButton.Padding = new Padding(10, 0, 0, 0);
        profileButton.Size = new Size(192, 42);
        profileButton.TabIndex = 3;
        profileButton.Text = "Профиль";
        profileButton.TextAlign = ContentAlignment.MiddleLeft;
        profileButton.UseVisualStyleBackColor = false;
        // 
        // pageHost
        // 
        pageHost.BackColor = Color.FromArgb(15, 17, 26);
        pageHost.Dock = DockStyle.Fill;
        pageHost.Location = new Point(224, 0);
        pageHost.Name = "pageHost";
        pageHost.Size = new Size(896, 727);
        pageHost.TabIndex = 0;
        // 
        // Form2
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(15, 17, 26);
        ClientSize = new Size(1120, 727);
        Controls.Add(pageHost);
        Controls.Add(sidebarPanel);
        MinimumSize = new Size(1040, 640);
        Name = "Form2";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Pixel District · Компьютерный клуб";
        sidebarPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
