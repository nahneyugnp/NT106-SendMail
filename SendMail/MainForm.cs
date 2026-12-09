using System.Text;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace GuiSendMail;

class TextBoxStream : Stream
{
    private readonly TextBox _box;
    public TextBoxStream(TextBox box) => _box = box;

    public override void Write(byte[] buffer, int offset, int count)
    {
        string text = Encoding.UTF8.GetString(buffer, offset, count);
        if (_box.IsHandleCreated)
            _box.BeginInvoke(() => _box.AppendText(text));
    }

    public override void Flush() { }
    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}

public class MainForm : Form
{
    private readonly TextBox txtUser = new() { Width = 420 };
    private readonly TextBox txtPass = new() { Width = 420, UseSystemPasswordChar = true };
    private readonly TextBox txtTo = new() { Width = 420 };
    private readonly TextBox txtSubject = new() { Width = 420 };
    private readonly TextBox txtBody = new() { Width = 420, Height = 110, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly ListBox lstFiles = new() { Width = 420, Height = 60 };
    private readonly Button btnAttach = new() { Text = "Chọn tệp...", AutoSize = true };
    private readonly Button btnRemove = new() { Text = "Xoá tệp chọn", AutoSize = true };
    private readonly Button btnSend = new() { Text = "GỬI EMAIL", Height = 36, Width = 140, BackColor = Color.SeaGreen, ForeColor = Color.White };
    private readonly TextBox txtLog = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        BackColor = Color.Black, ForeColor = Color.Lime, Font = new Font("Consolas", 9),
        Dock = DockStyle.Fill
    };

    public MainForm()
    {
        Text = "Gửi email có tiếng việt và có tệp đính kèm";
        Width = 760; Height = 760;
        StartPosition = FormStartPosition.CenterScreen;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(10)
        };
        AddRow(table, "Gmail người gửi:", txtUser);
        AddRow(table, "App password:", txtPass);
        AddRow(table, "Gmail người nhận:", txtTo);
        AddRow(table, "Tiêu đề:", txtSubject);
        AddRow(table, "Nội dung:", txtBody);
        AddRow(table, "Tệp đính kèm:", lstFiles);

        var pnlFileBtn = new FlowLayoutPanel { AutoSize = true };
        pnlFileBtn.Controls.AddRange(new Control[] { btnAttach, btnRemove });
        AddRow(table, "", pnlFileBtn);
        AddRow(table, "", btnSend);

        var lblLog = new Label { Text = "Log giao thức SMTP:", Dock = DockStyle.Top, Padding = new Padding(10, 5, 0, 0), Height = 25 };

        Controls.Add(txtLog);
        Controls.Add(lblLog);
        Controls.Add(table);

        btnAttach.Click += BtnAttach_Click;
        btnRemove.Click += (_, _) =>
        {
            if (lstFiles.SelectedIndex >= 0) lstFiles.Items.RemoveAt(lstFiles.SelectedIndex);
        };
        btnSend.Click += BtnSend_Click;
    }

    private static void AddRow(TableLayoutPanel t, string label, Control c)
    {
        int row = t.RowCount++;
        t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Padding = new Padding(0, 6, 0, 0) }, 0, row);
        t.Controls.Add(c, 1, row);
    }

    private void BtnAttach_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Multiselect = true, Title = "Chọn tệp đính kèm" };
        if (dlg.ShowDialog() == DialogResult.OK)
            foreach (var f in dlg.FileNames) lstFiles.Items.Add(f);
    }

    private async void BtnSend_Click(object? sender, EventArgs e)
    {
        string user = txtUser.Text.Trim();
        string pass = txtPass.Text.Replace(" ", "");
        string to = txtTo.Text.Trim();

        if (user == "" || pass == "" || to == "")
        {
            MessageBox.Show("Nhập đủ Gmail, App password và người nhận.", "Thiếu thông tin");
            return;
        }

        btnSend.Enabled = false;
        txtLog.Clear();

        try
        {
            var thu = new MimeMessage();
            thu.From.Add(MailboxAddress.Parse(user));
            thu.To.Add(MailboxAddress.Parse(to));
            thu.Subject = txtSubject.Text;

            var than = new BodyBuilder { TextBody = txtBody.Text };
            foreach (string path in lstFiles.Items.Cast<string>())
                than.Attachments.Add(path);   
            thu.Body = than.ToMessageBody();

            var logger = new ProtocolLogger(new TextBoxStream(txtLog)) { RedactSecrets = true };
            using var may = new SmtpClient(logger);
            await may.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
            await may.AuthenticateAsync(user, pass);
            await may.SendAsync(thu);
            await may.DisconnectAsync(true);

            MessageBox.Show("Gửi email thành công!", "Xong");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSend.Enabled = true;
        }
    }
}
