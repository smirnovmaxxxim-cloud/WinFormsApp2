namespace WinFormsApp2;

partial class Form1
{
    private Panel brandPanel;
    private Panel authPanel;
    private Label brandCaption;
    private Label authCaption;

    private void InitializeComponent()
    {
        brandPanel = new Panel();
        authPanel = new Panel();
        brandCaption = new Label();
        authCaption = new Label();
        brandPanel.SuspendLayout();
        authPanel.SuspendLayout();
        SuspendLayout();
        //
        // brandPanel
        //
        brandPanel.BackColor = Color.FromArgb(45, 37, 81);
        brandPanel.Controls.Add(brandCaption);
        brandPanel.Dock = DockStyle.Fill;
        brandPanel.Name = "brandPanel";
        //
        // brandCaption
        //
        brandCaption.BackColor = Color.Transparent;
        brandCaption.Font = new Font("Segoe UI", 36F, FontStyle.Bold);
        brandCaption.ForeColor = Color.White;
        brandCaption.Location = new Point(34, 175);
        brandCaption.Name = "brandCaption";
        brandCaption.Size = new Size(390, 142);
        brandCaption.Text = "Pixel\r\nDistrict";
        //
        // authPanel
        //
        authPanel.BackColor = Color.FromArgb(20, 23, 35);
        authPanel.Controls.Add(authCaption);
        authPanel.Dock = DockStyle.Right;
        authPanel.Name = "authPanel";
        authPanel.Width = 474;
        //
        // authCaption
        //
        authCaption.Font = new Font("Segoe UI", 27F, FontStyle.Bold);
        authCaption.ForeColor = Color.FromArgb(244, 245, 253);
        authCaption.Location = new Point(38, 27);
        authCaption.Name = "authCaption";
        authCaption.Size = new Size(397, 55);
        authCaption.Text = "Вход в клуб";
        //
        // Form1
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(15, 17, 26);
        ClientSize = new Size(926, 657);
        Controls.Add(brandPanel);
        Controls.Add(authPanel);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Pixel District · Вход и регистрация";
        brandPanel.ResumeLayout(false);
        authPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
