using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace Seminar_Management
{
    public partial class Seminar : Form
    {
        const string ConnStr = "Server=localhost;Port=3306;Database=seminar_management;Uid=root;Pwd=;";
        const int FooterHeight = 44;
        static readonly string[] Statuses = { "Upcoming", "Ongoing", "Completed", "Cancelled" };

        // Layout
        BufferedPanel sidebar = null!, content = null!;
        Label titleLbl = null!, subLbl = null!, formTitle = null!, tableTitle = null!, footerLabel = null!;
        RoundedPanel formCard = null!, searchWrap = null!, tableCard = null!;

        // Inputs
        TextBox txtName = null!, txtDescription = null!, txtVenue = null!, txtSpeaker = null!, searchBox = null!;
        DateTimePicker dtpDate = null!, dtpStart = null!, dtpEnd = null!;
        NumericUpDown nudSlots = null!;
        ComboBox cboStatus = null!;
        RoundedButton btnAdd = null!, btnUpdate = null!, btnDelete = null!, btnClear = null!, filterBtn = null!;

        // List
        DataGridView gridSeminars = null!;
        ContextMenuStrip filterMenu = null!;
        DataTable? dt;
        int? selectedId;
        bool loading;
        string statusFilter = "All";

        public Seminar()
        {
            InitializeComponent();

            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.DoubleBuffered = true;

            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) ClearForm();
            };

            BuildUI();
        }

        private void Seminar_Load(object sender, EventArgs e)
        {
            LoadSeminars();
            ClearForm();
        }

        private void BuildUI()
        {
            this.SuspendLayout();
            this.Controls.Clear();

            BuildContent();
            BuildSidebar();

            this.ResumeLayout(true);
            LayoutContent();
        }

        // Sidebar
        private void BuildSidebar()
        {
            sidebar = new BufferedPanel
            {
                Dock = DockStyle.Left,
                Width = 230,
                BackColor = Theme.SidebarBg
            };
            this.Controls.Add(sidebar);

            sidebar.Paint += (s, e) =>
            {
                using var pen = new Pen(Theme.Border);
                e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            };

            var logo = new BufferedPanel { Location = new Point(18, 20), Size = new Size(36, 36), BackColor = Theme.SidebarBg };
            logo.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = Gfx.Round(new Rectangle(0, 0, 35, 35), 9);
                using var b = new SolidBrush(Theme.Primary);
                e.Graphics.FillPath(b, path);
                Gfx.Text(e.Graphics, "S", Theme.BodyBold, Color.White,
                    new Rectangle(0, 0, 36, 36), TextFormatFlags.HorizontalCenter);
            };
            sidebar.Controls.Add(logo);

            sidebar.Controls.Add(new Label
            {
                Text = "Seminar",
                Font = new Font("Segoe UI Semibold", 13f),
                ForeColor = Theme.Dark,
                BackColor = Theme.SidebarBg,
                AutoSize = true,
                Location = new Point(62, 20)
            });
            sidebar.Controls.Add(new Label
            {
                Text = "Management System",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Theme.SidebarBg,
                AutoSize = true,
                Location = new Point(63, 42)
            });
            sidebar.Controls.Add(new Label
            {
                Text = "Menu",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Theme.SidebarBg,
                AutoSize = true,
                Location = new Point(20, 90)
            });

            AddNav("Dashboard", "\uE80F", 116, false);
            AddNav("Attendance", "\uE73E", 158, false);
            AddNav("Seminars", "\uE787", 200, true);

            var profile = new RoundedPanel
            {
                Size = new Size(198, 56),
                Radius = 10,
                BackColor = Theme.SidebarBg
            };
            profile.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var b = new SolidBrush(Color.FromArgb(224, 238, 249));
                g.FillEllipse(b, 12, 12, 32, 32);
                Gfx.Text(g, "A", Theme.BodyBold, Theme.Primary, new Rectangle(12, 12, 32, 32), TextFormatFlags.HorizontalCenter);
                Gfx.Text(g, "Administrator", Theme.BodyBold, Theme.Dark, new Rectangle(52, 10, 140, 20));
                Gfx.Text(g, "Admin Account", Theme.Small, Theme.Muted, new Rectangle(52, 28, 140, 18));
            };
            sidebar.Controls.Add(profile);

            var logout = new RoundedButton
            {
                Text = "Logout",
                Size = new Size(198, 40),
                Fill = Color.FromArgb(254, 242, 242),
                HoverFill = Color.FromArgb(254, 226, 226),
                TextColor = Color.FromArgb(185, 28, 28),
                Font = Theme.BodyBold
            };
            logout.Click += (s, e) => DoLogout();
            sidebar.Controls.Add(logout);

            sidebar.Resize += (s, e) =>
            {
                logout.Location = new Point(16, sidebar.Height - 56);
                profile.Location = new Point(16, sidebar.Height - 124);
            };
            logout.Location = new Point(16, 640);
            profile.Location = new Point(16, 572);
        }

        private void AddNav(string text, string glyph, int y, bool active)
        {
            var b = new NavButton
            {
                Text = text,
                Glyph = glyph,
                Active = active,
                Location = new Point(16, y),
                Size = new Size(198, 38)
            };
            b.Click += (s, e) => NavClick(b);
            sidebar.Controls.Add(b);
        }

        // ---------- CONTENT ----------
        private void BuildContent()
        {
            content = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            this.Controls.Add(content);

            titleLbl = new Label
            {
                Text = "Manage Seminars",
                Font = new Font("Segoe UI", 20f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            subLbl = new Label
            {
                Text = "Add, edit and remove seminars.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            tableTitle = new Label
            {
                Text = "Seminar List",
                Font = new Font("Segoe UI", 15f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };

            BuildFormCard();

            // Search
            searchWrap = new RoundedPanel { Size = new Size(260, 36), Radius = 8 };
            searchBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                PlaceholderText = "Search seminars...",
                Location = new Point(34, 7),
                Width = 216
            };
            searchWrap.Paint += (s, e) => Gfx.Icon(e.Graphics, "\uE721", 11, 10, Theme.Muted);
            searchWrap.Controls.Add(searchBox);
            searchBox.TextChanged += (s, e) => ApplyFilter();

            // Filter
            filterBtn = new RoundedButton
            {
                Text = "Filter  ▾",
                Size = new Size(130, 36),
                Fill = Color.White,
                HoverFill = Theme.Soft,
                Stroke = Theme.Border,
                TextColor = Theme.Dark
            };
            filterMenu = new ContextMenuStrip();
            filterMenu.Items.Add("All", null, (o, a) => SetStatusFilter("All"));
            foreach (var st in Statuses)
            {
                string captured = st;
                filterMenu.Items.Add(captured, null, (o, a) => SetStatusFilter(captured));
            }
            filterBtn.Click += (s, e) => filterMenu.Show(filterBtn, new Point(0, filterBtn.Height));

            BuildTable();

            content.Controls.AddRange(new Control[]
            {
                titleLbl, subLbl, formCard, tableTitle, searchWrap, filterBtn, tableCard
            });

            content.Resize += (s, e) => LayoutContent();
        }

        private void SetStatusFilter(string status)
        {
            statusFilter = status;
            filterBtn.Text = (status == "All" ? "Filter" : status) + "  ▾";
            ApplyFilter();
        }

        // Form Card
        private void BuildFormCard()
        {
            formCard = new RoundedPanel { Radius = 10, AutoScroll = true };

            formTitle = new Label
            {
                Text = "New Seminar",
                Font = new Font("Segoe UI", 15f),
                ForeColor = Theme.Dark,
                BackColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 18)
            };
            formCard.Controls.Add(formTitle);

            const int x = 24, w = 312, half = 150, gap = 12;
            int y = 62;

            txtName = AddTextField("Seminar Name", x, y, w);
            y += 66;

            txtDescription = AddTextField("Description", x, y, w, 70, true);
            y += 100;

            dtpDate = AddPicker("Date", x, y, half, false);
            nudSlots = AddNumber("Total Slots", x + half + gap, y, half);
            y += 66;

            dtpStart = AddPicker("Start Time", x, y, half, true);
            dtpEnd = AddPicker("End Time", x + half + gap, y, half, true);
            y += 66;

            txtVenue = AddTextField("Venue", x, y, w);
            y += 66;

            txtSpeaker = AddTextField("Speaker", x, y, w);
            y += 66;

            cboStatus = AddCombo("Status", x, y, w);
            y += 74;

            // Buttons
            btnAdd = MakeButton("Add", x, y, 72, Theme.Primary, Theme.PrimaryHover, Color.White, null);
            btnUpdate = MakeButton("Update", x + 80, y, 72, Color.White, Theme.Soft, Theme.Dark, Theme.Border);
            btnDelete = MakeButton("Delete", x + 160, y, 72, Color.FromArgb(254, 242, 242),
                Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), null);
            btnClear = MakeButton("Clear", x + 240, y, 72, Color.White, Theme.Soft, Theme.Dark, Theme.Border);

            btnAdd.Click += (s, e) => AddSeminar();
            btnUpdate.Click += (s, e) => UpdateSeminar();
            btnDelete.Click += (s, e) => DeleteSeminar();
            btnClear.Click += (s, e) => ClearForm();


            formCard.Controls.Add(new Label { Location = new Point(0, y + 60), Size = new Size(1, 1) });
        }

        private RoundedButton MakeButton(string text, int x, int y, int w, Color fill, Color hover, Color fore, Color? stroke)
        {
            var b = new RoundedButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 40),
                Fill = fill,
                HoverFill = hover,
                TextColor = fore,
                Font = Theme.BodyBold
            };
            if (stroke.HasValue) b.Stroke = stroke.Value;
            formCard.Controls.Add(b);
            return b;
        }

        private void AddLabel(string text, int x, int y)
        {
            formCard.Controls.Add(new Label
            {
                Text = text,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.White,
                AutoSize = true,
                Location = new Point(x, y)
            });
        }

        private RoundedPanel MakeWrap(int x, int y, int w, int h)
        {
            var wrap = new RoundedPanel
            {
                Radius = 8,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.White
            };
            formCard.Controls.Add(wrap);
            return wrap;
        }

        private static void HighlightOnFocus(RoundedPanel wrap, Control input)
        {
            input.Enter += (s, e) => { wrap.Stroke = Theme.Primary; wrap.Invalidate(); };
            input.Leave += (s, e) => { wrap.Stroke = Theme.Border; wrap.Invalidate(); };
        }

        private TextBox AddTextField(string label, int x, int y, int w, int h = 36, bool multiline = false)
        {
            AddLabel(label, x, y);
            var wrap = MakeWrap(x, y + 20, w, h);

            var tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                Multiline = multiline,
                Location = new Point(10, multiline ? 8 : 7),
                Width = w - 20
            };
            if (multiline)
            {
                tb.Height = h - 16;
                tb.ScrollBars = ScrollBars.Vertical;
            }

            wrap.Controls.Add(tb);
            HighlightOnFocus(wrap, tb);
            return tb;
        }

        private DateTimePicker AddPicker(string label, int x, int y, int w, bool timeOnly)
        {
            AddLabel(label, x, y);
            var wrap = MakeWrap(x, y + 20, w, 36);

            var dtp = new DateTimePicker
            {
                Font = Theme.Body,
                Location = new Point(6, 6),
                Width = w - 12,
                Format = timeOnly ? DateTimePickerFormat.Custom : DateTimePickerFormat.Short,
                CustomFormat = "hh:mm tt",
                ShowUpDown = timeOnly
            };

            wrap.Controls.Add(dtp);
            HighlightOnFocus(wrap, dtp);
            return dtp;
        }

        private NumericUpDown AddNumber(string label, int x, int y, int w)
        {
            AddLabel(label, x, y);
            var wrap = MakeWrap(x, y + 20, w, 36);

            var nud = new NumericUpDown
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                Minimum = 1,
                Maximum = 10000,
                Value = 50,
                Location = new Point(10, 7),
                Width = w - 20
            };

            wrap.Controls.Add(nud);
            HighlightOnFocus(wrap, nud);
            return nud;
        }

        private ComboBox AddCombo(string label, int x, int y, int w)
        {
            AddLabel(label, x, y);
            var wrap = MakeWrap(x, y + 20, w, 36);

            var cbo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.Body,
                Location = new Point(6, 6),
                Width = w - 12
            };
            cbo.Items.AddRange(Statuses);
            cbo.SelectedIndex = 0;

            wrap.Controls.Add(cbo);
            HighlightOnFocus(wrap, cbo);
            return cbo;
        }

        // Table
        private void BuildTable()
        {
            tableCard = new RoundedPanel { Radius = 8 };

            gridSeminars = new DataGridView
            {
                Location = new Point(1, 1),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                ScrollBars = ScrollBars.Vertical,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 42,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Theme.Border
            };
            gridSeminars.RowTemplate.Height = 44;

            typeof(DataGridView).GetProperty("DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(gridSeminars, true);

            var hs = gridSeminars.ColumnHeadersDefaultCellStyle;
            hs.BackColor = Color.FromArgb(249, 250, 251);
            hs.ForeColor = Theme.Muted;
            hs.Font = Theme.BodyBold;
            hs.SelectionBackColor = hs.BackColor;
            hs.SelectionForeColor = hs.ForeColor;
            hs.Alignment = DataGridViewContentAlignment.MiddleLeft;
            hs.Padding = new Padding(12, 0, 0, 0);

            var ds = gridSeminars.DefaultCellStyle;
            ds.BackColor = Color.White;
            ds.ForeColor = Theme.Dark;
            ds.Font = Theme.Body;
            ds.SelectionBackColor = Color.FromArgb(232, 242, 251);
            ds.SelectionForeColor = Theme.Dark;
            ds.Padding = new Padding(12, 0, 0, 0);

            gridSeminars.CellPainting += Grid_CellPainting;
            gridSeminars.SelectionChanged += Grid_SelectionChanged;
            gridSeminars.DataError += (s, e) => e.ThrowException = false;

            footerLabel = new Label
            {
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.White,
                AutoSize = true,
                Text = "Showing 0 of 0"
            };

            tableCard.Controls.AddRange(new Control[] { gridSeminars, footerLabel });
            tableCard.Resize += (s, e) =>
            {
                gridSeminars.SetBounds(1, 1, tableCard.Width - 2, Math.Max(100, tableCard.Height - 2 - FooterHeight));
                footerLabel.Location = new Point(16, tableCard.Height - 30);
            };
        }

        // Layout
        private void LayoutContent()
        {
            if (content == null || titleLbl == null) return;

            const int pad = 36, gap = 20, formW = 360, top = 108;
            int h = Math.Max(400, content.ClientSize.Height - top - 30);

            titleLbl.Location = new Point(pad, 24);
            subLbl.Location = new Point(pad + 2, 68);

            formCard.SetBounds(pad, top, formW, h);

            int rx = pad + formW + gap;
            int rw = Math.Max(500, content.ClientSize.Width - rx - pad);

            tableTitle.Location = new Point(rx, top + 2);
            filterBtn.Location = new Point(rx + rw - filterBtn.Width, top);
            searchWrap.Location = new Point(filterBtn.Left - 10 - searchWrap.Width, top);
            tableCard.SetBounds(rx, top + 48, rw, h - 48);
        }

        // Data
        private void LoadSeminars()
        {
            loading = true;
            try
            {
                using (var conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();

                    const string query = @"
                        SELECT
                            seminar_id   AS `ID`,
                            seminar_name AS `Seminar`,
                            description  AS `Description`,
                            seminar_date AS `Date`,
                            start_time   AS `Start`,
                            end_time     AS `End`,
                            CONCAT(TIME_FORMAT(start_time, '%h:%i %p'), ' - ',
                                   TIME_FORMAT(end_time, '%h:%i %p')) AS `Time`,
                            venue        AS `Venue`,
                            speaker      AS `Speaker`,
                            total_slots  AS `Slots`,
                            status       AS `Status`
                        FROM seminars
                        ORDER BY seminar_id DESC";

                    using (var adapter = new MySqlDataAdapter(query, conn))
                    {
                        var table = new DataTable();
                        adapter.Fill(table);
                        dt = table;
                    }
                }

                gridSeminars.DataSource = dt!.DefaultView;
                ConfigureColumns();
                ApplyFilter();
                UpdateSummary();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load seminar records.\n\n" + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loading = false;
            }
        }

        private void ConfigureColumns()
        {
            void Weight(string name, float weight)
            {
                if (gridSeminars.Columns.Contains(name))
                    gridSeminars.Columns[name].FillWeight = weight;
            }

            // columns used only to fill the form
            foreach (var hidden in new[] { "Description", "Start", "End" })
                if (gridSeminars.Columns.Contains(hidden))
                    gridSeminars.Columns[hidden].Visible = false;

            Weight("ID", 7);
            Weight("Seminar", 22);
            Weight("Date", 14);
            Weight("Time", 20);
            Weight("Venue", 15);
            Weight("Speaker", 14);
            Weight("Slots", 7);
            Weight("Status", 13);

            if (gridSeminars.Columns.Contains("Date"))
                gridSeminars.Columns["Date"].DefaultCellStyle.Format = "MMM dd, yyyy";

            foreach (DataGridViewColumn c in gridSeminars.Columns)
                c.SortMode = DataGridViewColumnSortMode.NotSortable;

            gridSeminars.ClearSelection();
        }

        private void ApplyFilter()
        {
            if (dt == null) return;

            var parts = new List<string>();
            string q = searchBox.Text.Trim();

            if (q.Length > 0)
            {
                string e = EscapeLike(q);
                parts.Add($"(Convert([ID], 'System.String') LIKE '%{e}%' OR [Seminar] LIKE '%{e}%' " +
                          $"OR [Venue] LIKE '%{e}%' OR [Speaker] LIKE '%{e}%' OR [Status] LIKE '%{e}%')");
            }
            if (statusFilter != "All")
                parts.Add($"[Status] = '{statusFilter}'");

            loading = true;
            try { dt.DefaultView.RowFilter = string.Join(" AND ", parts); }
            catch { dt.DefaultView.RowFilter = ""; }
            gridSeminars.ClearSelection();
            loading = false;

            footerLabel.Text = $"Showing {dt.DefaultView.Count} of {dt.Rows.Count}";
        }

        private static string EscapeLike(string s) =>
            s.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");

        private void UpdateSummary()
        {
            if (dt == null) return;
            int upcoming = dt.Select("Status = 'Upcoming'").Length;
            subLbl.Text = $"{dt.Rows.Count} seminars  ·  {upcoming} upcoming";
        }

        // Form
        private void Grid_SelectionChanged(object? sender, EventArgs e)
        {
            if (loading || gridSeminars.SelectedRows.Count == 0) return;

            if (gridSeminars.SelectedRows[0].DataBoundItem is DataRowView row)
                FillForm(row);
        }

        private void FillForm(DataRowView row)
        {
            selectedId = ToInt(row["ID"], 0);

            txtName.Text = Str(row["Seminar"]);
            txtDescription.Text = Str(row["Description"]);
            txtVenue.Text = Str(row["Venue"]);
            txtSpeaker.Text = Str(row["Speaker"]);

            dtpDate.Value = row["Date"] is DateTime d ? d : DateTime.Today;
            dtpStart.Value = DateTime.Today + ToTime(row["Start"]);
            dtpEnd.Value = DateTime.Today + ToTime(row["End"]);

            int slots = ToInt(row["Slots"], 50);
            nudSlots.Value = Math.Max(nudSlots.Minimum, Math.Min(nudSlots.Maximum, slots));

            int idx = Array.IndexOf(Statuses, Str(row["Status"]));
            cboStatus.SelectedIndex = idx >= 0 ? idx : 0;

            formTitle.Text = "Edit Seminar #" + selectedId;
        }

        private void ClearForm()
        {
            selectedId = null;

            txtName.Clear();
            txtDescription.Clear();
            txtVenue.Clear();
            txtSpeaker.Clear();

            dtpDate.Value = DateTime.Today;
            dtpStart.Value = DateTime.Today.AddHours(9);
            dtpEnd.Value = DateTime.Today.AddHours(12);
            nudSlots.Value = 50;
            cboStatus.SelectedIndex = 0;

            formTitle.Text = "New Seminar";

            loading = true;
            gridSeminars.ClearSelection();
            loading = false;

            txtName.Focus();
        }

        private static string Str(object? o) =>
            o == null || o == DBNull.Value ? "" : (o.ToString() ?? "");

        private static int ToInt(object? o, int fallback)
        {
            if (o == null || o == DBNull.Value) return fallback;
            return int.TryParse(o.ToString(), out int n) ? n : fallback;
        }

        private static TimeSpan ToTime(object? o)
        {
            if (o is TimeSpan t) return t;
            return TimeSpan.TryParse(o?.ToString(), out var parsed) ? parsed : TimeSpan.Zero;
        }

        // VALIDATION
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
                return Fail("Please enter the seminar name.", txtName);

            if (string.IsNullOrWhiteSpace(txtVenue.Text))
                return Fail("Please enter the venue.", txtVenue);

            if (string.IsNullOrWhiteSpace(txtSpeaker.Text))
                return Fail("Please enter the speaker.", txtSpeaker);

            if (dtpEnd.Value.TimeOfDay <= dtpStart.Value.TimeOfDay)
                return Fail("End time must be later than the start time.", dtpEnd);

            return true;
        }

        private static bool Fail(string message, Control focus)
        {
            MessageBox.Show(message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            focus.Focus();
            return false;
        }

        // =====================================================
        //  CRUD
        // =====================================================
        private void BindFields(MySqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
            cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
            cmd.Parameters.AddWithValue("@date", dtpDate.Value.Date);
            cmd.Parameters.AddWithValue("@start", dtpStart.Value.TimeOfDay);
            cmd.Parameters.AddWithValue("@end", dtpEnd.Value.TimeOfDay);
            cmd.Parameters.AddWithValue("@venue", txtVenue.Text.Trim());
            cmd.Parameters.AddWithValue("@speaker", txtSpeaker.Text.Trim());
            cmd.Parameters.AddWithValue("@slots", (int)nudSlots.Value);
            cmd.Parameters.AddWithValue("@status", cboStatus.Text);
        }

        private bool Run(string sql, Action<MySqlCommand> bind)
        {
            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();
                using var cmd = new MySqlCommand(sql, conn);
                bind(cmd);
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (MySqlException ex) when (ex.Number == 1451)
            {
                MessageBox.Show("This seminar can't be deleted because it already has registrations or attendance records.",
                    "Cannot Delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // True when another active seminar uses the same venue at an overlapping time
        private bool HasConflict()
        {
            const string sql = @"
                SELECT COUNT(*) FROM seminars
                WHERE venue = @venue AND seminar_date = @date
                  AND status <> 'Cancelled'
                  AND start_time < @end AND end_time > @start
                  AND seminar_id <> @id";
            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();
                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@venue", txtVenue.Text.Trim());
                cmd.Parameters.AddWithValue("@date", dtpDate.Value.Date);
                cmd.Parameters.AddWithValue("@start", dtpStart.Value.TimeOfDay);
                cmd.Parameters.AddWithValue("@end", dtpEnd.Value.TimeOfDay);
                cmd.Parameters.AddWithValue("@id", selectedId ?? 0);
                return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
            }
            catch
            {
                return false;
            }
        }

        private bool ConfirmNoConflict()
        {
            if (cboStatus.Text == "Cancelled" || !HasConflict()) return true;

            return MessageBox.Show(
                "Another seminar is already scheduled in this venue at an overlapping time.\n\nSave anyway?",
                "Schedule Conflict", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        // CREATE
        private void AddSeminar()
        {
            if (!ValidateInput() || !ConfirmNoConflict()) return;

            const string sql = @"
                INSERT INTO seminars
                    (seminar_name, description, seminar_date, start_time, end_time,
                     venue, speaker, total_slots, status)
                VALUES
                    (@name, @desc, @date, @start, @end, @venue, @speaker, @slots, @status)";

            if (Run(sql, BindFields))
            {
                MessageBox.Show("Seminar added successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadSeminars();
                ClearForm();
            }
        }

        // UPDATE
        private void UpdateSeminar()
        {
            if (selectedId == null)
            {
                MessageBox.Show("Select a seminar from the list first.", "Update",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ValidateInput() || !ConfirmNoConflict()) return;

            const string sql = @"
                UPDATE seminars SET
                    seminar_name = @name, description = @desc, seminar_date = @date,
                    start_time = @start, end_time = @end, venue = @venue,
                    speaker = @speaker, total_slots = @slots, status = @status
                WHERE seminar_id = @id";

            bool ok = Run(sql, cmd =>
            {
                BindFields(cmd);
                cmd.Parameters.AddWithValue("@id", selectedId.Value);
            });

            if (ok)
            {
                MessageBox.Show("Seminar updated successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadSeminars();
                ClearForm();
            }
        }

        // DELETE
        private void DeleteSeminar()
        {
            if (selectedId == null)
            {
                MessageBox.Show("Select a seminar from the list first.", "Delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Delete \"{txtName.Text}\"?\nThis cannot be undone.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            int id = selectedId.Value;
            bool ok = Run("DELETE FROM seminars WHERE seminar_id = @id",
                cmd => cmd.Parameters.AddWithValue("@id", id));

            if (ok)
            {
                LoadSeminars();
                ClearForm();
            }
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = gridSeminars.Columns[e.ColumnIndex].Name;
            if (col != "ID" && col != "Status") return;

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                                  DataGridViewPaintParts.SelectionBackground |
                                  DataGridViewPaintParts.Border);

            string text = e.Value?.ToString() ?? "";
            var g = e.Graphics!;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill, fore, stroke = Color.Empty;
            if (col == "ID")
            {
                fill = Color.White; fore = Theme.Dark; stroke = Theme.Border;
            }
            else
            {
                switch (text)
                {
                    case "Upcoming": fill = Color.FromArgb(224, 238, 249); fore = Color.FromArgb(22, 100, 160); break;
                    case "Ongoing": fill = Color.FromArgb(255, 240, 224); fore = Color.FromArgb(194, 100, 10); break;
                    case "Completed": fill = Color.FromArgb(222, 244, 238); fore = Color.FromArgb(20, 110, 88); break;
                    case "Cancelled": fill = Color.FromArgb(254, 226, 226); fore = Color.FromArgb(185, 28, 28); break;
                    default: fill = Theme.Soft; fore = Theme.Muted; break;
                }
            }

            var font = col == "ID" ? Theme.Body : Theme.Small;
            int tw = Gfx.Measure(text, font).Width;
            var pill = new Rectangle(e.CellBounds.X + 12, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, tw + 22, 24);

            using (var path = Gfx.Round(pill, 12))
            using (var b = new SolidBrush(fill))
            {
                g.FillPath(b, path);
                if (stroke != Color.Empty)
                    using (var pen = new Pen(stroke)) g.DrawPath(pen, path);
            }
            Gfx.Text(g, text, font, fore, pill, TextFormatFlags.HorizontalCenter);

            e.Handled = true;
        }

        // =====================================================
        //  NAVIGATION
        // =====================================================
        private void NavClick(NavButton b)
        {
            switch (b.Text)
            {
                case "Dashboard":
                    AppNav.Go<Dashboard>(this);
                    break;

                case "Attendance":
                    AppNav.Go<Attendance>(this);
                    break;
            }
        }

        private void DoLogout() => AppNav.Logout(this);
    }
}