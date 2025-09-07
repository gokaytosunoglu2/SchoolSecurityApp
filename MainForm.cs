using System.Net.Http;
using System.Text.Json;
using System.Windows.Forms;
using System.Drawing;
using System.IO;

namespace SchoolSecurityApp
{
    public partial class MainForm : Form
    {
        private readonly string _token;
        private readonly int _schoolId;
        private readonly HttpClient _httpClient;
        //private const string BaseUrl = "http://127.0.0.1:5000";
        private const string BaseUrl = "https://schoolserver20250719161913-dedagwd7c2hvhag7.canadacentral-01.azurewebsites.net";

        private TabControl? tabControl;
        private TabPage? studentsTab;
        private TabPage? teachersTab;
        private TabPage? classesTab;
        private TabPage? parentsTab;
        private TabPage? managersTab;
        private TabPage? menuTab;

        public MainForm(string token, int schoolId)
        {
            _token = token;
            _schoolId = schoolId;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
            InitializeComponent();
            InitializeTabs();
        }

        private void InitializeComponent()
        {
            this.Text = "Okul Güvenlik Sistemi";
            this.Size = new Size(780, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            
            managersTab = new TabPage("Yöneticiler");
            teachersTab = new TabPage("Öğretmenler");
            classesTab = new TabPage("Sınıflar");
            parentsTab = new TabPage("Veliler");
            studentsTab = new TabPage("Öğrenciler");
            menuTab = new TabPage("Yemek Menüsü");

            tabControl.TabPages.Add(managersTab);
            tabControl.TabPages.Add(teachersTab);
            tabControl.TabPages.Add(classesTab);
            tabControl.TabPages.Add(parentsTab);
            tabControl.TabPages.Add(studentsTab);
            tabControl.TabPages.Add(menuTab);

            // Tab seçildiğinde combobox'ları yeniden doldur
            tabControl.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl.SelectedTab == studentsTab)
                {
                    var panel = studentsTab.Controls[0] as Panel;
                    if (panel != null)
                    {
                        var cmbTeacher = panel.Controls.OfType<ComboBox>().FirstOrDefault(c => c.Name == "cmbTeacher");
                        var cmbParent = panel.Controls.OfType<ComboBox>().FirstOrDefault(c => c.Name == "cmbParent");
                        var cmbClass = panel.Controls.OfType<ComboBox>().FirstOrDefault(c => c.Name == "cmbClass");
                        
                        if (cmbTeacher != null) LoadTeachersForComboBox(cmbTeacher);
                        if (cmbParent != null) LoadParentsForComboBox(cmbParent);
                        if (cmbClass != null) LoadClassesForComboBox(cmbClass);
                    }
                }
            };

            this.Controls.Add(tabControl);
        }

        private void InitializeTabs()
        {
            InitializeManagerTab();
            InitializeTeacherTab();
            InitializeClassTab();
            InitializeParentTab();
            InitializeStudentTab();
            InitializeMenuTab();
        }

        private void InitializeClassTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            var txtName = new TextBox() { Location = new Point(120, 20), Size = new Size(200, 23) };
            var lblName = new Label() { Location = new Point(20, 23), Text = "Sınıf Adı:" };

            var btnAdd = new Button() { Location = new Point(120, 60), Text = "Sınıf Ekle", Size = new Size(100, 23) };
            var btnRemove = new Button() { Location = new Point(220, 60), Text = "Sınıf Çıkar", Size = new Size(100, 23) };

            var dataGridView = new DataGridView();
            dataGridView.Location = new Point(20, 100);
            dataGridView.Size = new Size(720, 420);
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView.MultiSelect = false;
            dataGridView.CellClick += (s, e) => {
                if (e.RowIndex >= 0)
                {
                    var row = dataGridView.Rows[e.RowIndex];
                    txtName.Text = row.Cells[0].Value?.ToString() ?? string.Empty;
                }
            };

            btnAdd.Click += async (s, e) =>
            {
                try
                {
                    var values = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("ad", txtName.Text),
                        new KeyValuePair<string, string>("schoolId", _schoolId.ToString())
                    };
                    var content = new FormUrlEncodedContent(values);
                    var response = await _httpClient.PostAsync($"{BaseUrl}/api/sinif/add", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Sınıf başarıyla eklendi.");
                        LoadClasses(dataGridView);
                        txtName.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Sınıf eklenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };
            
            btnRemove.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(txtName.Text))
                    {
                        MessageBox.Show("Lütfen çıkarılacak sınıfı seçin.");
                        return;
                    }

                    // Seçili sınıfın ID'sini bul
                    int sinifId = 0;
                    foreach (DataGridViewRow row in dataGridView.Rows)
                    {
                        if (row.Cells[0].Value?.ToString() == txtName.Text)
                        {
                            if (row.DataBoundItem is Class classItem)
                            {
                                sinifId = classItem.Id;
                                break;
                            }
                        }
                    }

                    if (sinifId == 0)
                    {
                        MessageBox.Show("Seçili sınıf bulunamadı.");
                        return;
                    }

                    var url = $"{BaseUrl}/api/sinif/remove?sinifId={sinifId}&schoolId={_schoolId}";
                    var response = await _httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Sınıf başarıyla çıkarıldı.");
                        LoadClasses(dataGridView);
                        txtName.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Sınıf çıkarılırken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            panel.Controls.AddRange(new Control[] {
                lblName, txtName,
                btnAdd, btnRemove,
                dataGridView
            });

            classesTab?.Controls.Clear();
            classesTab?.Controls.Add(panel);
            LoadClasses(dataGridView);
        }

        private async void LoadClasses(DataGridView grid)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/sinif/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var classes = JsonSerializer.Deserialize<List<Class>>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (classes != null)
                    {
                        grid.DataSource = classes;
                        grid.Columns.Clear();
                        grid.Columns.Add("Ad", "Sınıf Adı");
                        grid.Columns["Ad"].DataPropertyName = "Ad";
                        grid.Columns["Ad"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sınıf listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private void InitializeParentTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            var txtName = new TextBox() { Location = new Point(120, 20), Size = new Size(200, 23) };
            var lblName = new Label() { Location = new Point(20, 23), Text = "Ad Soyad:" };

            var txtTckn = new TextBox() { Location = new Point(120, 50), Size = new Size(200, 23) };
            var lblTckn = new Label() { Location = new Point(20, 53), Text = "TC Kimlik No:" };

            var txtTelNo = new TextBox() { Location = new Point(120, 80), Size = new Size(200, 23) };
            var lblTelNo = new Label() { Location = new Point(20, 83), Text = "Telefon No:" };

            var btnAdd = new Button() { Location = new Point(120, 120), Text = "Veli Ekle", Size = new Size(100, 23) };
            var btnRemove = new Button() { Location = new Point(220, 120), Text = "Veli Çıkar", Size = new Size(100, 23) };

            var dataGridView = new DataGridView();
            dataGridView.Location = new Point(20, 160);
            dataGridView.Size = new Size(720, 350);
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView.MultiSelect = false;
            dataGridView.CellClick += (s, e) => {
                if (e.RowIndex >= 0)
                {
                    var row = dataGridView.Rows[e.RowIndex];
                    txtName.Text = row.Cells[0].Value?.ToString() ?? string.Empty;
                    txtTckn.Text = row.Cells[1].Value?.ToString() ?? string.Empty;
                    txtTelNo.Text = row.Cells[2].Value?.ToString() ?? string.Empty;
                }
            };

            btnAdd.Click += async (s, e) =>
            {
                try
                {
                    var values = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("name", txtName.Text),
                        new KeyValuePair<string, string>("tckn", txtTckn.Text),
                        new KeyValuePair<string, string>("telNo", txtTelNo.Text ?? string.Empty),
                        new KeyValuePair<string, string>("schoolId", _schoolId.ToString())
                    };
                    var content = new FormUrlEncodedContent(values);
                    var response = await _httpClient.PostAsync($"{BaseUrl}/api/parent/add", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Veli başarıyla eklendi.");
                        LoadParents(dataGridView);
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Veli eklenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };
            
            btnRemove.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(txtTckn.Text))
                    {
                        MessageBox.Show("Lütfen çıkarılacak veliyi seçin.");
                        return;
                    }

                    var url = $"{BaseUrl}/api/parent/remove?schoolId={_schoolId}&tckn={txtTckn.Text}";
                    var response = await _httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Veli başarıyla çıkarıldı.");
                        LoadParents(dataGridView);
                        txtName.Text = string.Empty;
                        txtTckn.Text = string.Empty;
                        txtTelNo.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Veli çıkarılırken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            panel.Controls.AddRange(new Control[] {
                lblName, txtName,
                lblTckn, txtTckn,
                lblTelNo, txtTelNo,
                btnAdd, btnRemove,
                dataGridView
            });

            parentsTab?.Controls.Clear();
            parentsTab?.Controls.Add(panel);
            LoadParents(dataGridView);
        }

        private void InitializeStudentTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            var txtName = new TextBox() { Location = new System.Drawing.Point(120, 20), Size = new System.Drawing.Size(200, 23) };
            var lblName = new Label() { Location = new System.Drawing.Point(20, 23), Text = "Ad Soyad:" };

            var txtTckn = new TextBox() { Location = new System.Drawing.Point(120, 50), Size = new System.Drawing.Size(200, 23) };
            var lblTckn = new Label() { Location = new System.Drawing.Point(20, 53), Text = "TC Kimlik No:" };

            var txtTelNo = new TextBox() { Location = new System.Drawing.Point(120, 80), Size = new System.Drawing.Size(200, 23) };
            var lblTelNo = new Label() { Location = new System.Drawing.Point(20, 83), Text = "Telefon No:" };

            var lblTeacher = new Label() { Location = new System.Drawing.Point(350, 23), Text = "Öğretmen:" };
            var cmbTeacher = new ComboBox() { Name = "cmbTeacher", Location = new System.Drawing.Point(450, 20), Size = new System.Drawing.Size(220, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblParent = new Label() { Location = new System.Drawing.Point(350, 53), Text = "Veli:" };
            var cmbParent = new ComboBox() { Name = "cmbParent", Location = new System.Drawing.Point(450, 50), Size = new System.Drawing.Size(220, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblClass = new Label() { Location = new System.Drawing.Point(350, 83), Text = "Sınıf:" };
            var cmbClass = new ComboBox() { Name = "cmbClass", Location = new System.Drawing.Point(450, 80), Size = new System.Drawing.Size(220, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            var dataGridView = new DataGridView();
            dataGridView.Location = new System.Drawing.Point(20, 160);
            dataGridView.Size = new System.Drawing.Size(720, 350);
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView.MultiSelect = false;
            dataGridView.CellClick += async (s, e) => {
                if (e.RowIndex >= 0)
                {
                    var row = dataGridView.Rows[e.RowIndex];
                    txtName.Text = row.Cells[0].Value?.ToString() ?? string.Empty;
                    txtTckn.Text = row.Cells[1].Value?.ToString() ?? string.Empty;
                    txtTelNo.Text = row.Cells[2].Value?.ToString() ?? string.Empty;
                    
                    // GetStudentInfo API'sini çağır
                    var studentTckn = row.Cells[1].Value?.ToString();
                    if (!string.IsNullOrEmpty(studentTckn))
                    {
                        var studentInfo = await GetStudentInfo(studentTckn);
                        if (studentInfo != null)
                        {
                            // Parent seçimi
                            if (!string.IsNullOrEmpty(studentInfo.ParentTCKN) && cmbParent.Items.Count > 0)
                            {
                                for (int i = 0; i < cmbParent.Items.Count; i++)
                                {
                                    if (cmbParent.Items[i] is Parent parent && parent.TCKN == studentInfo.ParentTCKN)
                                    {
                                        cmbParent.SelectedIndex = i;
                                        break;
                                    }
                                }
                            }
                            
                            // Teacher seçimi
                            if (!string.IsNullOrEmpty(studentInfo.TeacherTCKN) && cmbTeacher.Items.Count > 0)
                            {
                                for (int i = 0; i < cmbTeacher.Items.Count; i++)
                                {
                                    if (cmbTeacher.Items[i] is Teacher teacher && teacher.TCKN == studentInfo.TeacherTCKN)
                                    {
                                        cmbTeacher.SelectedIndex = i;
                                        break;
                                    }
                                }
                            }
                            
                            // Class seçimi
                            if (studentInfo.SinifId.HasValue && studentInfo.SinifId.Value > 0 && cmbClass.Items.Count > 0)
                            {
                                for (int i = 0; i < cmbClass.Items.Count; i++)
                                {
                                    if (cmbClass.Items[i] is Class classItem && classItem.Id == studentInfo.SinifId.Value)
                                    {
                                        cmbClass.SelectedIndex = i;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            };

            var btnAdd = new Button() { Location = new System.Drawing.Point(120, 120), Text = "Öğrenci Ekle", Size = new System.Drawing.Size(100, 23) };
            btnAdd.Click += async (s, e) =>
            {
                try
                {
                    int teacherId = 0;
                    if (cmbTeacher.SelectedItem != null)
                    {
                        var selectedTeacher = (Teacher)cmbTeacher.SelectedItem;
                        teacherId = selectedTeacher.Id;
                    }
                    int parentId = 0;
                    if (cmbParent.SelectedItem != null)
                    {
                        var selectedParent = (Parent)cmbParent.SelectedItem;
                        parentId = selectedParent.Id;
                    }
                    int classId = 0;
                    if (cmbClass.SelectedItem != null)
                    {
                        var selectedClass = (Class)cmbClass.SelectedItem;
                        classId = selectedClass.Id;
                    }

                    var values = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("name", txtName.Text),
                        new KeyValuePair<string, string>("tckn", txtTckn.Text),
                        new KeyValuePair<string, string>("telNo", txtTelNo.Text),
                        new KeyValuePair<string, string>("schoolId", _schoolId.ToString()),
                        new KeyValuePair<string, string>("teacherId", teacherId.ToString()),
                        new KeyValuePair<string, string>("parentId", parentId.ToString()),
                        new KeyValuePair<string, string>("classId", classId.ToString())
                    };
                    var content = new FormUrlEncodedContent(values);
                    var response = await _httpClient.PostAsync($"{BaseUrl}/api/student/add", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Öğrenci başarıyla eklendi.");
                        LoadStudents(dataGridView);
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Öğrenci eklenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            var btnRemove = new Button() { Location = new System.Drawing.Point(220, 120), Text = "Öğrenci Çıkar", Size = new System.Drawing.Size(100, 23) };
            btnRemove.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(txtTckn.Text))
                    {
                        MessageBox.Show("Lütfen çıkarılacak öğrenciyi seçin.");
                        return;
                    }

                    var url = $"{BaseUrl}/api/student/remove?schoolId={_schoolId}&tckn={txtTckn.Text}";
                    var response = await _httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Öğrenci başarıyla çıkarıldı.");
                        LoadStudents(dataGridView);
                        txtName.Text = string.Empty;
                        txtTckn.Text = string.Empty;
                        txtTelNo.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Öğrenci çıkarılırken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            panel.Controls.AddRange(new Control[] {
                lblName, txtName,
                lblTckn, txtTckn,
                lblTelNo, txtTelNo,
                lblTeacher, cmbTeacher,
                lblParent, cmbParent,
                lblClass, cmbClass,
                btnAdd, btnRemove,
                dataGridView
            });

            studentsTab?.Controls.Clear();
            studentsTab?.Controls.Add(panel);
            LoadStudents(dataGridView);
            LoadTeachersForComboBox(cmbTeacher);
            LoadParentsForComboBox(cmbParent);
            LoadClassesForComboBox(cmbClass);
        }

        private async void LoadParentsForComboBox(ComboBox comboBox)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/parent/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var parents = JsonSerializer.Deserialize<List<Parent>>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (parents != null)
                    {
                        comboBox.DataSource = parents;
                        comboBox.DisplayMember = "Name";
                        comboBox.ValueMember = "Id";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Veli listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private async void LoadTeachersForComboBox(ComboBox comboBox)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/teacher/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var teachers = JsonSerializer.Deserialize<List<Teacher>>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (teachers != null)
                    {
                        comboBox.DataSource = teachers;
                        comboBox.DisplayMember = "Name";
                        comboBox.ValueMember = "Id";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Öğretmen listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private async void LoadStudents(DataGridView grid)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/student/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions 
                    { 
                        PropertyNameCaseInsensitive = true 
                    };
                    var students = JsonSerializer.Deserialize<List<Student>>(content, options);
                    
                    grid.DataSource = null; // Önce data source'u temizle
                    
                    // DataGridView ayarlarını yapılandır
                    if (grid.Columns.Count == 0)
                    {
                        grid.AutoGenerateColumns = false;
                        
                        var nameColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "Name",
                            HeaderText = "Ad Soyad",
                            Width = 150
                        };
                        
                        var tcknColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TCKN",
                            HeaderText = "TC Kimlik No",
                            Width = 120
                        };
                        
                        var telNoColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TelNo",
                            HeaderText = "Telefon No",
                            Width = 120
                        };
                        
                        grid.Columns.AddRange(new DataGridViewColumn[] 
                        { 
                            nameColumn, tcknColumn, telNoColumn 
                        });
                    }
                    
                    grid.DataSource = students;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Öğrenci listesi alınırken bir hata oluştu: {error}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Öğrenci listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private void InitializeTeacherTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            var txtName = new TextBox() { Location = new Point(120, 20), Size = new Size(200, 23) };
            var lblName = new Label() { Location = new Point(20, 23), Text = "Ad Soyad:" };

            var txtTckn = new TextBox() { Location = new Point(120, 50), Size = new Size(200, 23) };
            var lblTckn = new Label() { Location = new Point(20, 53), Text = "TC Kimlik No:" };

            var txtTelNo = new TextBox() { Location = new Point(120, 80), Size = new Size(200, 23) };
            var lblTelNo = new Label() { Location = new Point(20, 83), Text = "Telefon No:" };
            
            var dataGridView = new DataGridView();
            dataGridView.Location = new Point(20, 160);
            dataGridView.Size = new Size(720, 350);
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView.MultiSelect = false;
            dataGridView.CellClick += (s, e) => {
                if (e.RowIndex >= 0)
                {
                    var row = dataGridView.Rows[e.RowIndex];
                    txtName.Text = row.Cells[0].Value?.ToString() ?? string.Empty;
                    txtTckn.Text = row.Cells[1].Value?.ToString() ?? string.Empty;
                    txtTelNo.Text = row.Cells[2].Value?.ToString() ?? string.Empty;
                }
            };

            var btnAdd = new Button() { Location = new Point(120, 120), Text = "Öğretmen Ekle", Size = new Size(100, 23) };
            btnAdd.Click += async (s, e) =>
            {
                try
                {
                    var values = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("name", txtName.Text),
                        new KeyValuePair<string, string>("tckn", txtTckn.Text),
                        new KeyValuePair<string, string>("telNo", txtTelNo.Text ?? string.Empty),
                        new KeyValuePair<string, string>("schoolId", _schoolId.ToString())
                    };
                    var content = new FormUrlEncodedContent(values);
                    var response = await _httpClient.PostAsync($"{BaseUrl}/api/teacher/add", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Öğretmen başarıyla eklendi.");
                        LoadTeachers(dataGridView);
                        
                        // Öğrenci tabındaki combobox'ı güvenli bir şekilde bulma ve güncelleme
                        var studentPanel = studentsTab?.Controls[0] as Panel;
                        if (studentPanel != null)
                        {
                            var studentComboBox = studentPanel.Controls.OfType<ComboBox>().FirstOrDefault();
                            if (studentComboBox != null)
                            {
                                LoadTeachersForComboBox(studentComboBox);
                            }
                        }
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Öğretmen eklenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };
            
            var btnRemove = new Button() { Location = new Point(220, 120), Text = "Öğretmen Çıkar", Size = new Size(100, 23) };
            btnRemove.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(txtTckn.Text))
                    {
                        MessageBox.Show("Lütfen çıkarılacak öğretmeni seçin.");
                        return;
                    }

                    // DELETE isteği için query string oluşturuyoruz
                    var url = $"{BaseUrl}/api/teacher/remove?schoolId={_schoolId}&tckn={txtTckn.Text}";
                    
                    var response = await _httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Öğretmen başarıyla çıkarıldı.");
                        LoadTeachers(dataGridView);
                        
                        // Öğrenci tabındaki combobox'ı güvenli bir şekilde bulma ve güncelleme
                        var studentPanel = studentsTab?.Controls[0] as Panel;
                        if (studentPanel != null)
                        {
                            var studentComboBox = studentPanel.Controls.OfType<ComboBox>().FirstOrDefault();
                            if (studentComboBox != null)
                            {
                                LoadTeachersForComboBox(studentComboBox);
                            }
                        }
                        
                        txtName.Text = string.Empty;
                        txtTckn.Text = string.Empty;
                        txtTelNo.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Öğretmen çıkarılırken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            panel.Controls.AddRange(new Control[] {
                lblName, txtName,
                lblTckn, txtTckn,
                lblTelNo, txtTelNo,
                btnAdd, btnRemove,
                dataGridView
            });

            teachersTab?.Controls.Clear();
            teachersTab?.Controls.Add(panel);
            LoadTeachers(dataGridView);
        }

        private async void LoadTeachers(DataGridView grid)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/teacher/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var teachers = JsonSerializer.Deserialize<List<Teacher>>(content, options);
                    
                    grid.DataSource = null;
                    
                    if (grid.Columns.Count == 0)
                    {
                        grid.AutoGenerateColumns = false;
                        
                        var nameColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "Name",
                            HeaderText = "Ad Soyad",
                            Width = 150
                        };
                        
                        var tcknColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TCKN",
                            HeaderText = "TC Kimlik No",
                            Width = 120
                        };
                        
                        var telNoColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TelNo",
                            HeaderText = "Telefon No",
                            Width = 120
                        };
                        
                        grid.Columns.AddRange(new DataGridViewColumn[] 
                        { 
                            nameColumn, tcknColumn, telNoColumn 
                        });
                    }
                    
                    grid.DataSource = teachers;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Öğretmen listesi alınırken hata oluştu: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Öğretmen listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private async void LoadParents(DataGridView grid)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/parent/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var parents = JsonSerializer.Deserialize<List<Parent>>(content, options);
                    
                    grid.DataSource = null;
                    
                    if (grid.Columns.Count == 0)
                    {
                        grid.AutoGenerateColumns = false;
                        
                        var nameColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "Name",
                            HeaderText = "Ad Soyad",
                            Width = 150
                        };
                        
                        var tcknColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TCKN",
                            HeaderText = "TC Kimlik No",
                            Width = 120
                        };
                        
                        var telNoColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TelNo",
                            HeaderText = "Telefon No",
                            Width = 120
                        };
                        
                        grid.Columns.AddRange(new DataGridViewColumn[] 
                        { 
                            nameColumn, tcknColumn, telNoColumn 
                        });
                    }
                    
                    grid.DataSource = parents;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Veli listesi alınırken hata oluştu: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Veli listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private void InitializeManagerTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            var txtName = new TextBox() { Location = new Point(120, 20), Size = new Size(200, 23) };
            var lblName = new Label() { Location = new Point(20, 23), Text = "Ad Soyad:" };

            var txtTckn = new TextBox() { Location = new Point(120, 50), Size = new Size(200, 23) };
            var lblTckn = new Label() { Location = new Point(20, 53), Text = "TC Kimlik No:" };

            var txtTelNo = new TextBox() { Location = new Point(120, 80), Size = new Size(200, 23) };
            var lblTelNo = new Label() { Location = new Point(20, 83), Text = "Telefon No:" };

            var btnAdd = new Button() { Location = new Point(120, 120), Text = "Yönetici Ekle", Size = new Size(100, 23) };
            var btnRemove = new Button() { Location = new Point(220, 120), Text = "Yönetici Çıkar", Size = new Size(100, 23) };
            
            var dataGridView = new DataGridView();
            dataGridView.Location = new Point(20, 160);
            dataGridView.Size = new Size(720, 350);
            dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView.MultiSelect = false;
            dataGridView.CellClick += (s, e) => {
                if (e.RowIndex >= 0)
                {
                    var row = dataGridView.Rows[e.RowIndex];
                    txtName.Text = row.Cells[0].Value?.ToString() ?? string.Empty;
                    txtTckn.Text = row.Cells[1].Value?.ToString() ?? string.Empty;
                    txtTelNo.Text = row.Cells[2].Value?.ToString() ?? string.Empty;
                }
            };

            btnAdd.Click += async (s, e) =>
            {
                try
                {
                    var values = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("name", txtName.Text),
                        new KeyValuePair<string, string>("tckn", txtTckn.Text),
                        new KeyValuePair<string, string>("telNo", txtTelNo.Text ?? string.Empty),
                        new KeyValuePair<string, string>("schoolId", _schoolId.ToString())
                    };
                    var content = new FormUrlEncodedContent(values);
                    var response = await _httpClient.PostAsync($"{BaseUrl}/api/manager/add", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Yönetici başarıyla eklendi.");
                        LoadManagers(dataGridView);
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Yönetici eklenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };
            
            btnRemove.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrEmpty(txtTckn.Text))
                    {
                        MessageBox.Show("Lütfen çıkarılacak yöneticiyi seçin.");
                        return;
                    }

                    // DELETE isteği için query string oluşturuyoruz
                    var url = $"{BaseUrl}/api/manager/remove?schoolId={_schoolId}&tckn={txtTckn.Text}";
                    
                    var response = await _httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Yönetici başarıyla çıkarıldı.");
                        LoadManagers(dataGridView);
                        txtName.Text = string.Empty;
                        txtTckn.Text = string.Empty;
                        txtTelNo.Text = string.Empty;
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Yönetici çıkarılırken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            panel.Controls.AddRange(new Control[] {
                lblName, txtName,
                lblTckn, txtTckn,
                lblTelNo, txtTelNo,
                btnAdd, btnRemove,
                dataGridView
            });

            managersTab?.Controls.Clear();
            managersTab?.Controls.Add(panel);
            LoadManagers(dataGridView);
        }

        private async void LoadManagers(DataGridView grid)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/manager/get?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var managers = JsonSerializer.Deserialize<List<Manager>>(content, options);
                    
                    grid.DataSource = null;
                    
                    if (grid.Columns.Count == 0)
                    {
                        grid.AutoGenerateColumns = false;
                        
                        var nameColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "Name",
                            HeaderText = "Ad Soyad",
                            Width = 150
                        };
                        
                        var tcknColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TCKN",
                            HeaderText = "TC Kimlik No",
                            Width = 120
                        };
                        
                        var telNoColumn = new DataGridViewTextBoxColumn
                        {
                            DataPropertyName = "TelNo",
                            HeaderText = "Telefon No",
                            Width = 120
                        };
                        
                        grid.Columns.AddRange(new DataGridViewColumn[] 
                        { 
                            nameColumn, tcknColumn, telNoColumn 
                        });
                    }
                    
                    grid.DataSource = managers;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Yönetici listesi alınırken hata oluştu: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Yönetici listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private void InitializeMenuTab()
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;

            // Upload Section
            var uploadGroup = new GroupBox();
            uploadGroup.Text = "Menü Yükleme";
            uploadGroup.Location = new Point(10, 10);
            uploadGroup.Size = new Size(200, 500);

            var datePicker = new DateTimePicker();
            datePicker.Location = new Point(10, 30);
            datePicker.Size = new Size(170, 23);
            datePicker.Format = DateTimePickerFormat.Short;

            var btnSelectFile = new Button();
            btnSelectFile.Location = new Point(10, 70);
            btnSelectFile.Size = new Size(170, 30);
            btnSelectFile.Text = "Dosya Seç";

            var lblSelectedFile = new Label();
            lblSelectedFile.Location = new Point(10, 110);
            lblSelectedFile.Size = new Size(170, 40);
            lblSelectedFile.Text = "Dosya seçilmedi";
            lblSelectedFile.AutoSize = false;
            lblSelectedFile.TextAlign = ContentAlignment.MiddleLeft;

            var btnUpload = new Button();
            btnUpload.Location = new Point(10, 160);
            btnUpload.Size = new Size(170, 30);
            btnUpload.Text = "Yükle";

            // Download Section
            var downloadGroup = new GroupBox();
            downloadGroup.Text = "Menü Görüntüleme";
            downloadGroup.Location = new Point(220, 10);
            downloadGroup.Size = new Size(550, 500);

            var downloadDatePicker = new DateTimePicker();
            downloadDatePicker.Location = new Point(10, 30);
            downloadDatePicker.Size = new Size(150, 23);
            downloadDatePicker.Format = DateTimePickerFormat.Short;

            var btnDownload = new Button();
            btnDownload.Location = new Point(170, 30);
            btnDownload.Size = new Size(150, 23);
            btnDownload.Text = "Menüyü Göster";

            var pictureBox = new PictureBox();
            pictureBox.Location = new Point(10, 70);
            pictureBox.Size = new Size(520, 410);
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox.BorderStyle = BorderStyle.FixedSingle;

            // Event Handlers
            string? selectedFilePath = null;

            btnSelectFile.Click += (s, e) =>
            {
                using (OpenFileDialog openFileDialog = new OpenFileDialog())
                {
                    openFileDialog.Filter = "JPEG Dosyaları|*.jpg";
                    openFileDialog.Title = "Yemek Menüsü Seç";

                    if (openFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        selectedFilePath = openFileDialog.FileName;
                        lblSelectedFile.Text = Path.GetFileName(selectedFilePath);
                    }
                }
            };

            btnUpload.Click += async (s, e) =>
            {
                if (string.IsNullOrEmpty(selectedFilePath))
                {
                    MessageBox.Show("Lütfen bir dosya seçin.");
                    return;
                }

                try
                {
                    using (var formData = new MultipartFormDataContent())
                    {
                        formData.Add(new StringContent(datePicker.Value.ToString("yyyyMMdd")), "date");
                        formData.Add(new StringContent("Yemek Menüsü"), "description");
                        
                        var fileContent = new StreamContent(File.OpenRead(selectedFilePath));
                        formData.Add(fileContent, "file", Path.GetFileName(selectedFilePath));

                        var response = await _httpClient.PostAsync($"{BaseUrl}/api/school/upload-daily-menu", formData);

                        if (response.IsSuccessStatusCode)
                        {
                            MessageBox.Show("Menü başarıyla yüklendi.");
                            selectedFilePath = null;
                            lblSelectedFile.Text = "Dosya seçilmedi";
                        }
                        else
                        {
                            var error = await response.Content.ReadAsStringAsync();
                            MessageBox.Show($"Menü yüklenirken bir hata oluştu: {error}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            btnDownload.Click += async (s, e) =>
            {
                try
                {
                    var date = downloadDatePicker.Value.ToString("yyyyMMdd");
                    var response = await _httpClient.GetAsync($"{BaseUrl}/api/school/get-daily-menu?date={date}");

                    if (response.IsSuccessStatusCode)
                    {
                        var imageBytes = await response.Content.ReadAsByteArrayAsync();
                        using (var ms = new MemoryStream(imageBytes))
                        {
                            pictureBox.Image = Image.FromStream(ms);
                        }
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Menü görüntülenirken bir hata oluştu: {error}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}");
                }
            };

            // Add controls to groups
            uploadGroup.Controls.AddRange(new Control[] {
                datePicker,
                btnSelectFile,
                lblSelectedFile,
                btnUpload
            });

            downloadGroup.Controls.AddRange(new Control[] {
                downloadDatePicker,
                btnDownload,
                pictureBox
            });

            // Add groups to panel
            panel.Controls.AddRange(new Control[] {
                uploadGroup,
                downloadGroup
            });

            menuTab?.Controls.Clear();
            menuTab?.Controls.Add(panel);
        }

        private async void LoadClassesForComboBox(ComboBox comboBox)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/sinif/getAll?schoolId={_schoolId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var classes = JsonSerializer.Deserialize<List<Class>>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (classes != null)
                    {
                        comboBox.DataSource = classes;
                        comboBox.DisplayMember = "Ad";
                        comboBox.ValueMember = "Id";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sınıf listesi yüklenirken hata oluştu: {ex.Message}");
            }
        }

        private async Task<StudentInfo?> GetStudentInfo(string studentTckn)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{BaseUrl}/api/student/getStudentInfo?schoolId={_schoolId}&studentTckn={studentTckn}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    return JsonSerializer.Deserialize<StudentInfo>(content, options);
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Öğrenci bilgileri alınırken hata oluştu: {error}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Öğrenci bilgileri yüklenirken hata oluştu: {ex.Message}");
            }
            return null;
        }
    }

    public class Parent
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public string TelNo { get; set; } = string.Empty;
        public int StudentId { get; set; }
        public int SchoolId { get; set; }
    }

    public class Manager
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public string TelNo { get; set; } = string.Empty;
        public int SchoolId { get; set; }
    }

    public class Student
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public string TelNo { get; set; } = string.Empty;
        public int SchoolId { get; set; }
        public int TeacherId { get; set; }
        public int ParentId { get; set; }
        public int ClassId { get; set; }
    }

    public class Teacher
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public string TelNo { get; set; } = string.Empty;
        public int SchoolId { get; set; }
    }

    public class Class
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int OkulId { get; set; }
    }

    public class StudentInfo
    {
        public string StudentTCKN { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string? ParentTCKN { get; set; }
        public string? TeacherTCKN { get; set; }
        public int? SinifId { get; set; }
    }
} 
