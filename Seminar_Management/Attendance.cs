using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace Seminar_Management
{
    public partial class Attendance : Form
    {
        const string ConnStr = "Server=localhost;Port=3306;Database=seminar_management;Uid=root;Pwd=;";
        const int FooterHeight = 44;
        static readonly string[] Types = { "Student", "Teacher" };
        static readonly string[] Statuses = { "Present", "Late", "Absent" };

        // Layout
        BufferedPanel sidebar = null!, content = null!;
        Label titleLbl = null!, subLbl = null!, formTitle = null!, tableTitle = null!, footerLabel = null!;
        RoundedPanel formCard = null!, searchWrap = null!, viewWrap = null!, tableCard = null!;

        // Inputs
        TextBox txtName = null!, searchBox = null!;
        ComboBox cboSeminar = null!, cboType = null!, cboStatus = null!, cboViewSeminar = null!;
        RoundedButton btnAdd = null!, btnUpdate = null!, btnRemove = null!, btnClear = null!;

        // List
        DataGridView gridAttendance = null!;
        DataTable? dt;
        int? selectedId;       // attendance_id being edited
        bool loading;

        public Attendance()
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

            // make sure Load is wired exactly once, even if the Designer also wires it
            this.Load -= Attendance_Load;
            this.Load += Attendance_Load;

            BuildUI();
        }

        private void Attendance_Load(object? sender, EventArgs e)
        {
            EnsureAttendanceSchema();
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

        // =====================================================
        //  SIDEBAR
        // =====================================================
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
            AddNav("Attendance", "\uE73E", 158, true);
            AddNav("Seminars", "\uE787", 200, false);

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

        // =====================================================
        //  CONTENT
        // =====================================================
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
                Text = "Manage Attendance",
                Font = new Font("Segoe UI", 20f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            subLbl = new Label
            {
                Text = "Record students and teachers who attended a seminar.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            tableTitle = new Label
            {
                Text = "Attendance List",
                Font = new Font("Segoe UI", 15f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };

            BuildFormCard();

            // Search
            searchWrap = new RoundedPanel { Size = new Size(210, 36), Radius = 8 };
            searchBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                PlaceholderText = "Search attendees...",
                Location = new Point(34, 7),
                Width = 166
            };
            searchWrap.Paint += (s, e) => Gfx.Icon(e.Graphics, "\uE721", 11, 10, Theme.Muted);
            searchWrap.Controls.Add(searchBox);
            searchBox.TextChanged += (s, e) => ApplyFilter();

            // Seminar selector for the table
            viewWrap = new RoundedPanel { Size = new Size(330, 36), Radius = 8, BackColor = Color.White };
            cboViewSeminar = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.Body,
                Location = new Point(6, 6),
                Width = 318
            };
            cboViewSeminar.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                ClearForm();
                LoadAttendance();
            };
            viewWrap.Controls.Add(cboViewSeminar);
            HighlightOnFocus(viewWrap, cboViewSeminar);

            BuildTable();

            content.Controls.AddRange(new Control[]
            {
                titleLbl, subLbl, formCard, tableTitle, searchWrap, viewWrap, tableCard
            });

            content.Resize += (s, e) => LayoutContent();
        }

        // ---------- Form card ----------
        private void BuildFormCard()
        {
            formCard = new RoundedPanel { Radius = 10, AutoScroll = true };

            formTitle = new Label
            {
                Text = "Add Attendance",
                Font = new Font("Segoe UI", 15f),
                ForeColor = Theme.Dark,
                BackColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 18)
            };
            formCard.Controls.Add(formTitle);

            const int x = 24, w = 312;
            int y = 62;

            cboSeminar = AddCombo("Seminar", x, y, w, null);
            y += 66;

            txtName = AddTextField("Attendee Name", x, y, w);
            txtName.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    if (selectedId == null) AddAttendance();
                }
            };
            y += 66;

            cboType = AddCombo("Attendee Type", x, y, w, Types);
            y += 66;

            cboStatus = AddCombo("Status", x, y, w, Statuses);
            y += 74;

            btnAdd = MakeButton("Add", x, y, 72, Theme.Primary, Theme.PrimaryHover, Color.White, null);
            btnUpdate = MakeButton("Update", x + 80, y, 72, Color.White, Theme.Soft, Theme.Dark, Theme.Border);
            btnRemove = MakeButton("Remove", x + 160, y, 72, Color.FromArgb(254, 242, 242),
                Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), null);
            btnClear = MakeButton("Clear", x + 240, y, 72, Color.White, Theme.Soft, Theme.Dark, Theme.Border);

            btnAdd.Click += (s, e) => AddAttendance();
            btnUpdate.Click += (s, e) => UpdateAttendance();
            btnRemove.Click += (s, e) => RemoveAttendance();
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

        private TextBox AddTextField(string label, int x, int y, int w)
        {
            AddLabel(label, x, y);
            var wrap = MakeWrap(x, y + 20, w, 36);

            var tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                Location = new Point(10, 7),
                Width = w - 20,
                PlaceholderText = "Type full name"
            };

            wrap.Controls.Add(tb);
            HighlightOnFocus(wrap, tb);
            return tb;
        }

        private ComboBox AddCombo(string label, int x, int y, int w, string[]? items)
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
            if (items != null)
            {
                cbo.Items.AddRange(items);
                cbo.SelectedIndex = 0;
            }

            wrap.Controls.Add(cbo);
            HighlightOnFocus(wrap, cbo);
            return cbo;
        }

        // ---------- Table ----------
        private void BuildTable()
        {
            tableCard = new RoundedPanel { Radius = 8 };

            gridAttendance = new DataGridView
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
            gridAttendance.RowTemplate.Height = 44;

            typeof(DataGridView).GetProperty("DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(gridAttendance, true);

            var hs = gridAttendance.ColumnHeadersDefaultCellStyle;
            hs.BackColor = Color.FromArgb(249, 250, 251);
            hs.ForeColor = Theme.Muted;
            hs.Font = Theme.BodyBold;
            hs.SelectionBackColor = hs.BackColor;
            hs.SelectionForeColor = hs.ForeColor;
            hs.Alignment = DataGridViewContentAlignment.MiddleLeft;
            hs.Padding = new Padding(12, 0, 0, 0);

            var ds = gridAttendance.DefaultCellStyle;
            ds.BackColor = Color.White;
            ds.ForeColor = Theme.Dark;
            ds.Font = Theme.Body;
            ds.SelectionBackColor = Color.FromArgb(232, 242, 251);
            ds.SelectionForeColor = Theme.Dark;
            ds.Padding = new Padding(12, 0, 0, 0);

            gridAttendance.CellPainting += Grid_CellPainting;
            gridAttendance.SelectionChanged += Grid_SelectionChanged;
            gridAttendance.DataError += (s, e) => e.ThrowException = false;

            footerLabel = new Label
            {
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.White,
                AutoSize = true,
                Text = "Showing 0 of 0"
            };

            tableCard.Controls.AddRange(new Control[] { gridAttendance, footerLabel });
            tableCard.Resize += (s, e) =>
            {
                gridAttendance.SetBounds(1, 1, tableCard.Width - 2, Math.Max(100, tableCard.Height - 2 - FooterHeight));
                footerLabel.Location = new Point(16, tableCard.Height - 30);
            };
        }

        // ---------- Layout ----------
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
            viewWrap.Location = new Point(rx + rw - viewWrap.Width, top);
            searchWrap.Location = new Point(viewWrap.Left - 10 - searchWrap.Width, top);
            tableCard.SetBounds(rx, top + 48, rw, h - 48);
        }

        // =====================================================
        //  SCHEMA  (attendee name/type live in the attendance table)
        // =====================================================
        private static string S(object? o)
        {
            if (o == null || o == DBNull.Value) return "";
            if (o is byte[] b) return Encoding.UTF8.GetString(b);
            return Convert.ToString(o) ?? "";
        }

        // Adds attendee_name / attendee_type to attendance, makes user_id optional,
        // and copies the name/role of old records from users (one time, harmless to repeat).
        private void EnsureAttendanceSchema()
        {
            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();

                var cols = new Dictionary<string, (string type, bool nullable)>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new MySqlCommand(
                    @"SELECT COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE
                      FROM INFORMATION_SCHEMA.COLUMNS
                      WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'attendance'", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        cols[S(r[0])] = (S(r[1]), S(r[2]).ToUpperInvariant() == "YES");
                }

                void Run(string sql)
                {
                    using var c = new MySqlCommand(sql, conn);
                    c.ExecuteNonQuery();
                }

                if (!cols.ContainsKey("attendee_name"))
                    Run("ALTER TABLE attendance ADD COLUMN `attendee_name` VARCHAR(150) NULL");

                if (!cols.ContainsKey("attendee_type"))
                    Run("ALTER TABLE attendance ADD COLUMN `attendee_type` VARCHAR(20) NOT NULL DEFAULT 'Student'");

                // new records have no user, so user_id must accept NULL
                if (cols.TryGetValue("user_id", out var uid) && !uid.nullable)
                    Run($"ALTER TABLE attendance MODIFY `user_id` {uid.type} NULL DEFAULT NULL");

                // old records: copy the name / role they pointed to in users
                try
                {
                    Run(@"UPDATE attendance a
                          INNER JOIN users u ON u.user_id = a.user_id
                          SET a.attendee_name = u.username,
                              a.attendee_type = u.role
                          WHERE a.attendee_name IS NULL OR a.attendee_name = ''");
                }
                catch { /* users has different column names: old rows just keep showing blank */ }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not prepare the attendance table.\n\n" + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================
        //  DATA
        // =====================================================
        private DataTable GetSeminarTable()
        {
            var table = new DataTable();
            using var conn = new MySqlConnection(ConnStr);
            using var da = new MySqlDataAdapter(
                @"SELECT seminar_id AS id,
                         CONCAT(seminar_name, '  ·  ', DATE_FORMAT(seminar_date, '%b %d, %Y'),
                                '  (#', seminar_id, ')') AS name
                  FROM seminars
                  ORDER BY seminar_date DESC, seminar_id DESC", conn);
            da.Fill(table);
            return table;
        }

        private static void BindCombo(ComboBox cbo, DataTable table, int? previous)
        {
            cbo.DataSource = table;
            cbo.DisplayMember = "name";
            cbo.ValueMember = "id";
            if (previous != null) cbo.SelectedValue = previous.Value;
            if (cbo.SelectedIndex < 0 && table.Rows.Count > 0) cbo.SelectedIndex = 0;
        }

        private void LoadSeminars()
        {
            try
            {
                int? prevForm = SelectedFormSeminarId();
                int? prevView = ViewSeminarId();

                var t1 = GetSeminarTable();
                var t2 = t1.Copy();

                loading = true;
                BindCombo(cboSeminar, t1, prevForm);
                BindCombo(cboViewSeminar, t2, prevView);
                loading = false;

                LoadAttendance();
            }
            catch (Exception ex)
            {
                loading = false;
                MessageBox.Show("Unable to load seminars.\n\n" + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static int? IdFrom(ComboBox cbo)
        {
            if (cbo.SelectedItem is DataRowView row)
            {
                int id = ToInt(row["id"], 0);
                return id > 0 ? id : (int?)null;
            }
            return null;
        }

        private int? SelectedFormSeminarId() => IdFrom(cboSeminar);
        private int? ViewSeminarId() => IdFrom(cboViewSeminar);

        private void LoadAttendance()
        {
            int? sid = ViewSeminarId();

            loading = true;
            try
            {
                if (sid == null)
                {
                    dt = new DataTable();
                    gridAttendance.DataSource = null;
                    footerLabel.Text = "Showing 0 of 0";
                    subLbl.Text = "No seminars found. Add a seminar first.";
                    return;
                }

                var table = new DataTable();
                using (var conn = new MySqlConnection(ConnStr))
                using (var cmd = new MySqlCommand(
                    @"SELECT a.attendance_id                       AS `ID`,
                             COALESCE(a.attendee_name, '')         AS `Attendee`,
                             COALESCE(a.attendee_type, 'Student')  AS `Type`,
                             a.attendance_status                   AS `Status`,
                             a.check_in_time                       AS `CheckIn`
                      FROM attendance a
                      WHERE a.seminar_id = @sid
                      ORDER BY a.attendance_id DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", sid.Value);
                    using var da = new MySqlDataAdapter(cmd);
                    da.Fill(table);
                }
                dt = table;

                gridAttendance.DataSource = dt.DefaultView;
                ConfigureColumns();
                ApplyFilter();
                UpdateSummary();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load attendance records.\n\n" + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loading = false;
            }
        }

        private void ConfigureColumns()
        {
            void Weight(string name, float weight, string? header = null)
            {
                if (!gridAttendance.Columns.Contains(name)) return;
                gridAttendance.Columns[name].FillWeight = weight;
                if (header != null) gridAttendance.Columns[name].HeaderText = header;
            }

            Weight("ID", 8);
            Weight("Attendee", 32);
            Weight("Type", 16);
            Weight("Status", 18);
            Weight("CheckIn", 28, "Check-in Time");

            if (gridAttendance.Columns.Contains("CheckIn"))
            {
                var c = gridAttendance.Columns["CheckIn"];
                c.DefaultCellStyle.Format = "MMM dd, yyyy  hh:mm tt";
                c.DefaultCellStyle.NullValue = "—";
            }

            foreach (DataGridViewColumn c in gridAttendance.Columns)
                c.SortMode = DataGridViewColumnSortMode.NotSortable;

            gridAttendance.ClearSelection();
        }

        private void ApplyFilter()
        {
            if (dt == null || dt.Columns.Count == 0) return;

            string q = searchBox.Text.Trim();
            string filter = "";

            if (q.Length > 0)
            {
                string e = EscapeLike(q);
                filter = $"(Convert([ID], 'System.String') LIKE '%{e}%' OR [Attendee] LIKE '%{e}%' " +
                         $"OR [Type] LIKE '%{e}%' OR [Status] LIKE '%{e}%')";
            }

            loading = true;
            try { dt.DefaultView.RowFilter = filter; }
            catch { dt.DefaultView.RowFilter = ""; }
            gridAttendance.ClearSelection();
            loading = false;

            footerLabel.Text = $"Showing {dt.DefaultView.Count} of {dt.Rows.Count}";
        }

        private static string EscapeLike(string s) =>
            s.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");

        private void UpdateSummary()
        {
            if (dt == null) return;

            int students = 0, teachers = 0, present = 0;
            foreach (DataRow r in dt.Rows)
            {
                string type = Str(r["Type"]);
                if (type.Equals("Student", StringComparison.OrdinalIgnoreCase)) students++;
                else if (type.Equals("Teacher", StringComparison.OrdinalIgnoreCase)) teachers++;
                if (Str(r["Status"]) == "Present") present++;
            }
            subLbl.Text = $"{dt.Rows.Count} attendees  ·  {students} students  ·  {teachers} teachers  ·  {present} present";
        }

        // =====================================================
        //  FORM
        // =====================================================
        private void Grid_SelectionChanged(object? sender, EventArgs e)
        {
            if (loading || gridAttendance.SelectedRows.Count == 0) return;

            if (gridAttendance.SelectedRows[0].DataBoundItem is DataRowView row)
                FillForm(row);
        }

        private static void SelectIgnoreCase(ComboBox cbo, string[] items, string value)
        {
            int idx = Array.FindIndex(items, i => string.Equals(i, value, StringComparison.OrdinalIgnoreCase));
            cbo.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void FillForm(DataRowView row)
        {
            selectedId = ToInt(row["ID"], 0);

            txtName.Text = Str(row["Attendee"]);
            SelectIgnoreCase(cboType, Types, Str(row["Type"]));
            SelectIgnoreCase(cboStatus, Statuses, Str(row["Status"]));

            int? vid = ViewSeminarId();
            if (vid != null)
            {
                loading = true;
                cboSeminar.SelectedValue = vid.Value;
                loading = false;
            }

            formTitle.Text = "Edit Attendance #" + selectedId;
        }

        private void ClearForm()
        {
            selectedId = null;

            txtName.Clear();
            cboType.SelectedIndex = 0;
            cboStatus.SelectedIndex = 0;

            // form seminar follows the seminar shown in the table
            int? vid = ViewSeminarId();
            if (vid != null)
            {
                loading = true;
                cboSeminar.SelectedValue = vid.Value;
                loading = false;
            }

            formTitle.Text = "Add Attendance";

            loading = true;
            gridAttendance.ClearSelection();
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

        private static void NoSelection(string title)
        {
            MessageBox.Show("Select an attendee from the list first.", title,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ValidateInput(out int seminarId, out string name, out string type)
        {
            seminarId = 0; name = ""; type = "";

            int? sid = SelectedFormSeminarId();
            if (sid == null)
            {
                MessageBox.Show("Please select a seminar.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            name = txtName.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Please enter the attendee's name.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtName.Focus();
                return false;
            }
            if (name.Length > 150)
            {
                MessageBox.Show("The name is too long (150 characters max).", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtName.Focus();
                return false;
            }

            seminarId = sid.Value;
            type = cboType.Text;
            return true;
        }

        // =====================================================
        //  CRUD  (attendance table only, users is never touched)
        // =====================================================
        private static bool Exists(MySqlConnection conn, int sid, string name, string type, int? excludeId)
        {
            using var cmd = new MySqlCommand(
                @"SELECT COUNT(*) FROM attendance
                  WHERE seminar_id = @sid AND attendee_name = @name AND attendee_type = @type
                    AND (@ex IS NULL OR attendance_id <> @ex)", conn);
            cmd.Parameters.AddWithValue("@sid", sid);
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@type", type);
            cmd.Parameters.AddWithValue("@ex", excludeId.HasValue ? (object)excludeId.Value : DBNull.Value);
            return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
        }

        private static void ShowDuplicate()
        {
            MessageBox.Show("This person is already on the attendance list for that seminar.",
                "Duplicate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static void ShowDbError(MySqlException ex)
        {
            if (ex.Number == 1062)
                ShowDuplicate();
            else
                MessageBox.Show("Database error:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // CREATE
        private void AddAttendance()
        {
            if (selectedId != null)
            {
                MessageBox.Show("You are editing an existing record. Click Clear to add a new attendee.",
                    "Add", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ValidateInput(out int sid, out string name, out string type)) return;

            string status = cboStatus.Text;

            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();

                if (Exists(conn, sid, name, type, null)) { ShowDuplicate(); return; }

                using var cmd = new MySqlCommand(
                    @"INSERT INTO attendance
                        (seminar_id, user_id, attendee_name, attendee_type, attendance_status, check_in_time)
                      VALUES (@sid, NULL, @name, @type, @status, @checkin)", conn);
                cmd.Parameters.AddWithValue("@sid", sid);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@checkin",
                    status == "Absent" ? (object)DBNull.Value : DateTime.Now);
                cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex)
            {
                ShowDbError(ex);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ShowSeminarInTable(sid);
            ClearForm();
        }

        // UPDATE
        private void UpdateAttendance()
        {
            if (selectedId == null) { NoSelection("Update"); return; }
            if (!ValidateInput(out int sid, out string name, out string type)) return;

            string status = cboStatus.Text;
            int attId = selectedId.Value;

            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();

                if (Exists(conn, sid, name, type, attId)) { ShowDuplicate(); return; }

                using var cmd = new MySqlCommand(
                    @"UPDATE attendance
                      SET seminar_id = @sid,
                          attendee_name = @name,
                          attendee_type = @type,
                          attendance_status = @status,
                          check_in_time = CASE WHEN @status = 'Absent' THEN NULL
                                               ELSE COALESCE(check_in_time, @now) END
                      WHERE attendance_id = @id", conn);
                cmd.Parameters.AddWithValue("@sid", sid);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@now", DateTime.Now);
                cmd.Parameters.AddWithValue("@id", attId);
                cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex)
            {
                ShowDbError(ex);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ShowSeminarInTable(sid);
            ClearForm();
        }

        // DELETE
        private void RemoveAttendance()
        {
            if (selectedId == null) { NoSelection("Remove"); return; }

            var confirm = MessageBox.Show(
                $"Remove \"{txtName.Text}\" from this seminar's attendance?\nThis cannot be undone.",
                "Confirm Remove", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();
                using var cmd = new MySqlCommand("DELETE FROM attendance WHERE attendance_id = @id", conn);
                cmd.Parameters.AddWithValue("@id", selectedId.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            LoadAttendance();
            ClearForm();
        }

        // switches the table to a seminar and reloads it
        private void ShowSeminarInTable(int sid)
        {
            loading = true;
            cboViewSeminar.SelectedValue = sid;
            loading = false;
            LoadAttendance();
        }

        // =====================================================
        //  GRID PAINTING (pills)
        // =====================================================
        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = gridAttendance.Columns[e.ColumnIndex].Name;
            if (col != "ID" && col != "Status" && col != "Type") return;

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
            else if (col == "Type")
            {
                if (text.Equals("Teacher", StringComparison.OrdinalIgnoreCase))
                { fill = Color.FromArgb(237, 233, 254); fore = Color.FromArgb(91, 33, 182); }
                else if (text.Equals("Student", StringComparison.OrdinalIgnoreCase))
                { fill = Color.FromArgb(224, 238, 249); fore = Color.FromArgb(22, 100, 160); }
                else
                { fill = Theme.Soft; fore = Theme.Muted; }
            }
            else
            {
                switch (text)
                {
                    case "Present": fill = Color.FromArgb(222, 244, 238); fore = Color.FromArgb(20, 110, 88); break;
                    case "Late": fill = Color.FromArgb(255, 240, 224); fore = Color.FromArgb(194, 100, 10); break;
                    case "Absent": fill = Color.FromArgb(254, 226, 226); fore = Color.FromArgb(185, 28, 28); break;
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

                case "Seminars":
                    AppNav.Go<Seminar>(this);
                    break;
            }
        }

        private void DoLogout() => AppNav.Logout(this);
    }
}