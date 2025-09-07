using System;
using System.Net.Http;
using System.Windows.Forms;
using System.Text.Json;
using System.Text;
using System.Web;

namespace SchoolSecurityApp
{
    public partial class LoginForm : Form
    {
        //private const string BaseUrl = "http://127.0.0.1:5000";
        private const string BaseUrl = "https://schoolserver20250719161913-dedagwd7c2hvhag7.canadacentral-01.azurewebsites.net";
        private readonly HttpClient _httpClient;

        public LoginForm()
        {
            InitializeComponent();
            _httpClient = new HttpClient();
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                var queryString = HttpUtility.ParseQueryString(string.Empty);
                queryString["tckn"] = txtUsername.Text;
                queryString["pin"] = txtPassword.Text;

                var url = $"{BaseUrl}/api/school/validate-person?{queryString}";
                
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadAsStringAsync();
                    var person = JsonSerializer.Deserialize<PersonResponse>(result);

                    if (person != null)
                    {
                        // SignalR bağlantısı yap
                        await Program.SignalRService.ConnectAsync(person.TCKN);

                        MessageBox.Show($"Giriş başarılı! Hoş geldiniz {person.Name}");
                        var mainForm = new MainForm(person.Id.ToString(), person.SchoolId);
                        this.Hide();
                        mainForm.ShowDialog();
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Giriş başarısız: Kullanıcı bilgileri alınamadı.");
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Giriş başarısız. Sunucu yanıtı: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bir hata oluştu: {ex.Message}");
            }
        }

        private void btnForgotPassword_Click(object sender, EventArgs e)
        {
            var resetForm = new Form
            {
                Text = "PIN Sıfırlama",
                Size = new System.Drawing.Size(400, 300),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblTckn = new Label { Text = "TC Kimlik No:", Location = new System.Drawing.Point(20, 20), AutoSize = true };
            var txtTckn = new TextBox { Location = new System.Drawing.Point(120, 20), Size = new System.Drawing.Size(200, 23) };

            var lblTelNo = new Label { Text = "Telefon No:", Location = new System.Drawing.Point(20, 50), AutoSize = true };
            var txtTelNo = new TextBox { Location = new System.Drawing.Point(120, 50), Size = new System.Drawing.Size(200, 23) };

            var lblNewPin = new Label { Text = "Yeni PIN:", Location = new System.Drawing.Point(20, 80), AutoSize = true };
            var txtNewPin = new TextBox { Location = new System.Drawing.Point(120, 80), Size = new System.Drawing.Size(200, 23), PasswordChar = '*' };

            var lblConfirmPin = new Label { Text = "PIN Tekrar:", Location = new System.Drawing.Point(20, 110), AutoSize = true };
            var txtConfirmPin = new TextBox { Location = new System.Drawing.Point(120, 110), Size = new System.Drawing.Size(200, 23), PasswordChar = '*' };

            var btnReset = new Button
            {
                Text = "PIN Belirle",
                Location = new System.Drawing.Point(120, 150),
                Size = new System.Drawing.Size(100, 30)
            };

            btnReset.Click += async (s, ev) =>
            {
                if (string.IsNullOrEmpty(txtTckn.Text) || string.IsNullOrEmpty(txtTelNo.Text) || 
                    string.IsNullOrEmpty(txtNewPin.Text) || string.IsNullOrEmpty(txtConfirmPin.Text))
                {
                    MessageBox.Show("Lütfen tüm alanları doldurun.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (txtNewPin.Text != txtConfirmPin.Text)
                {
                    MessageBox.Show("PIN'ler eşleşmiyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    var queryString = HttpUtility.ParseQueryString(string.Empty);
                    queryString["tckn"] = txtTckn.Text;
                    queryString["telNo"] = txtTelNo.Text;
                    queryString["yeniPin"] = txtNewPin.Text;

                    var url = $"{BaseUrl}/api/school/update-pin?{queryString}";
                    var response = await _httpClient.PostAsync(url, null);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("PIN başarıyla güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        resetForm.Close();
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"PIN güncellenirken bir hata oluştu: {error}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Bir hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            resetForm.Controls.AddRange(new Control[] { 
                lblTckn, txtTckn,
                lblTelNo, txtTelNo,
                lblNewPin, txtNewPin,
                lblConfirmPin, txtConfirmPin,
                btnReset
            });

            resetForm.ShowDialog();
        }
    }

    public class PersonResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TelNo { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public int SchoolId { get; set; }
    }
} 