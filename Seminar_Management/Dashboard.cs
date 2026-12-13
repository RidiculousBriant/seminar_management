using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.ComponentModel;

namespace Seminar_Management
{
    public partial class Dashboard : Form
    {
        const string ConnStr = "Server=localhost;Port=3306;Database=seminar_management;Uid=root;Pwd=;";
        const int FooterHeight = 44;

        // ---------- Controls ----------
        BufferedPanel sidebar = null!, content = null!;
        Label titleLbl = null!, subLbl = null!, tableTitle = null!, footerLabel = null!;
        StatCard cardSeminars = null!, cardAttendance = null!;
        RoundedPanel searchWrap = null!, tableCard = null!;
        TextBox searchBox = null!;
        RoundedButton filterBtn = null!, refreshBtn = null!;
        DataGridView gridSeminars = null!;
        ContextMenuStrip filterMenu = null!;

        DataTable? dt;
        string statusFilter = "All";

        public Dashboard()
        {
            InitializeComponent();

            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.DoubleBuffered = true;

            BuildDashboard();
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            LoadData();
        }

        // =====================================================
        //  BUILD UI
        // =====================================================
        private void BuildDashboard()
        {
            this.SuspendLayout();

            // Remove the old designer controls (panel1..panel5, pageContent, buttons...)
            this.Controls.Clear();

            // ORDER MATTERS: WinForms docks the last-added control first.
            // Fill first, then the Left sidebar.
            BuildContent();
            BuildSidebar();

            this.ResumeLayout(true);
            LayoutContent();
        }

        // ---------- SIDEBAR ----------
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

            // Logo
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

            AddNav("Dashboard", "\uE80F", 116, true);
            AddNav("Attendance", "\uE73E", 158);
            AddNav("Seminars", "\uE787", 200);

            // Profile card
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

            // Logout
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

        private void AddNav(string text, string glyph, int y, bool active = false)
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

        private void NavClick(NavButton b)
        {
            switch (b.Text)
            {
                case "Dashboard":
                    return;                         // already here

                case "Attendance":
                    AppNav.Go<Attendance>(this);
                    break;

                case "Seminars":
                    AppNav.Go<Seminar>(this);
                    break;
            }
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
                Text = "Dashboard",
                Font = new Font("Segoe UI", 20f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            subLbl = new Label
            {
                Text = "Here's what's happening in your seminar management system.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoSize = true
            };

            refreshBtn = new RoundedButton
            {
                Text = "Refresh",
                Size = new Size(110, 36),
                Fill = Color.White,
                HoverFill = Theme.Soft,
                Stroke = Theme.Border,
                TextColor = Theme.Dark
            };
            refreshBtn.Click += (s, e) => LoadData();

            cardSeminars = new StatCard { Title = "Seminars", Glyph = "\uE787", Accent = Theme.Primary };
            cardAttendance = new StatCard { Title = "Attendance", Glyph = "\uE73E", Accent = Color.FromArgb(22, 163, 74) };

            tableTitle = new Label
            {
                Text = "All Seminars",
                Font = new Font("Segoe UI", 15f),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };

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
            foreach (var st in new[] { "All", "Upcoming", "Ongoing", "Completed", "Cancelled" })
            {
                filterMenu.Items.Add(st, null, (o, a) =>
                {
                    statusFilter = st;
                    filterBtn.Text = (st == "All" ? "Filter" : st) + "  ▾";
                    ApplyFilter();
                });
            }
            filterBtn.Click += (s, e) => filterMenu.Show(filterBtn, new Point(0, filterBtn.Height));

            BuildTable();

            content.Controls.AddRange(new Control[]
            {
                titleLbl, subLbl, refreshBtn,
                cardSeminars, cardAttendance,
                tableTitle, searchWrap, filterBtn, tableCard
            });

            content.Resize += (s, e) => LayoutContent();
        }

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

            // reduce flicker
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
            ds.SelectionBackColor = Color.FromArgb(244, 247, 251);
            ds.SelectionForeColor = Theme.Dark;
            ds.Padding = new Padding(12, 0, 0, 0);

            gridSeminars.CellPainting += Grid_CellPainting;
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

        // ---------- LAYOUT ----------
        private void LayoutContent()
        {
            if (content == null || titleLbl == null) return;

            const int pad = 36, gap = 20, cardTop = 112, cardH = 108;
            int w = Math.Max(content.ClientSize.Width - pad * 2, 700);

            titleLbl.Location = new Point(pad, 24);
            subLbl.Location = new Point(pad + 2, 68);
            refreshBtn.Location = new Point(pad + w - refreshBtn.Width, 30);

            // Two stat cards share the row evenly
            int cw = (w - gap) / 2;
            cardSeminars.SetBounds(pad, cardTop, cw, cardH);
            cardAttendance.SetBounds(pad + cw + gap, cardTop, w - cw - gap, cardH);

            int y2 = cardTop + cardH + 28;
            tableTitle.Location = new Point(pad, y2 + 2);
            filterBtn.Location = new Point(pad + w - filterBtn.Width, y2);
            searchWrap.Location = new Point(filterBtn.Left - 10 - searchWrap.Width, y2);

            int tableTop = y2 + 48;
            tableCard.SetBounds(pad, tableTop, w, Math.Max(260, content.ClientSize.Height - tableTop - 30));
        }

        // =====================================================
        //  DATA
        // =====================================================
        private void LoadData()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();

                    const string query = @"
                        SELECT
                            seminar_id   AS `ID`,
                            seminar_name AS `Seminar`,
                            seminar_date AS `Date`,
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
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load seminar records.\n\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            // Stat cards
            cardSeminars.Value = ScalarCount("SELECT COUNT(*) FROM seminars");
            cardAttendance.Value = ScalarCount("SELECT COUNT(*) FROM attendance");
        }

        private string ScalarCount(string sql)
        {
            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();
                using var cmd = new MySqlCommand(sql, conn);
                return Convert.ToInt64(cmd.ExecuteScalar()).ToString("N0");
            }
            catch
            {
                return "—";
            }
        }

        private void ConfigureColumns()
        {
            void Weight(string name, float weight)
            {
                if (gridSeminars.Columns.Contains(name))
                    gridSeminars.Columns[name].FillWeight = weight;
            }

            Weight("ID", 8);
            Weight("Seminar", 22);
            Weight("Date", 14);
            Weight("Time", 19);
            Weight("Venue", 16);
            Weight("Speaker", 14);
            Weight("Slots", 8);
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

            try { dt.DefaultView.RowFilter = string.Join(" AND ", parts); }
            catch { dt.DefaultView.RowFilter = ""; }

            footerLabel.Text = $"Showing {dt.DefaultView.Count} of {dt.Rows.Count}";
            gridSeminars.ClearSelection();
        }

        private static string EscapeLike(string s) =>
            s.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");

        // ---------- Status / ID pills ----------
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

        // ---------- LOGOUT ----------
        private void DoLogout() => AppNav.Logout(this);

        // =====================================================
        //  Designer-referenced handlers (kept so the project compiles)
        // =====================================================
        private void button4_Click(object sender, EventArgs e) { DoLogout(); }
        private void pageContent_Paint(object sender, PaintEventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void panel3_Paint(object sender, PaintEventArgs e) { }
        private void panel4_Paint(object sender, PaintEventArgs e) { }
        private void panel5_Paint(object sender, PaintEventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }

        private void button2_Click(object sender, EventArgs e)
        {

        }
    }

    // =========================================================
    //  NAVIGATION + LOGOUT (shared by Dashboard, Seminar, Attendance)
    // =========================================================
    static class AppNav
    {
        static bool navigating;   // prevents double-click opening two pages

        // Opens page T, and only retires the page you are leaving if T really opened.
        public static void Go<T>(Form current) where T : Form, new()
        {
            if (current is T) return;
            if (navigating) return;
            navigating = true;

            T? next = null;
            try
            {
                next = new T();                                     // constructor errors are caught here
                next.FormClosed += (s, e) => Application.Exit();    // closing any page ends the app

                next.StartPosition = FormStartPosition.Manual;
                next.Show();                                        // Load-event errors surface here / or leave it invisible

                if (next.IsDisposed || !next.Visible)
                    throw new InvalidOperationException(
                        $"The {typeof(T).Name} page failed to open. Check its constructor and its Load event " +
                        "(database query, missing control, null reference).");

                next.WindowState = FormWindowState.Maximized;
                next.BringToFront();
                next.Activate();

                Retire(current);                                    // only now leave the current page
            }
            catch (Exception ex)
            {
                // Clean up the half-open page and STAY on the current page
                try { if (next != null && !next.IsDisposed) { next.Hide(); next.Dispose(); } } catch { }

                MessageBox.Show(
                    $"Unable to open {typeof(T).Name}.\n\n{ex.GetBaseException().Message}\n\n{ex.GetBaseException().StackTrace}",
                    "Navigation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                navigating = false;
            }
        }

        // Closes every page and shows the login form only.
        public static void Logout(Form current)
        {
            var result = MessageBox.Show("Are you sure you want to logout?", "Confirm Logout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;

            // Reuse the login form the app started with (it is only hidden), otherwise make a new one
            var login = Application.OpenForms.OfType<Form1>().FirstOrDefault(f => !f.IsDisposed);
            bool reused = login != null;

            if (login == null)
            {
                login = new Form1();
                login.FormClosed += (s, e) => Application.Exit();
            }
            else
            {
                ClearInputs(login);   // don't keep the previous username / password
            }

            login.Show();
            login.WindowState = FormWindowState.Normal;
            login.BringToFront();
            login.Activate();

            foreach (Form f in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (f == login) continue;
                if (reused) Retire(f);   // fully close it
                else f.Hide();           // login is new, so keep the original main form alive but hidden
            }
        }

        // Hides a page and disposes it once the current click has finished.
        // Dispose (instead of Close) does not raise FormClosed, so no parent form gets closed by accident.
        static void Retire(Form f)
        {
            f.Hide();
            if (f.IsHandleCreated)
                f.BeginInvoke(new Action(() => { if (!f.IsDisposed) f.Dispose(); }));
            else
                f.Dispose();
        }

        static void ClearInputs(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is TextBox t) t.Clear();
                else if (c.HasChildren) ClearInputs(c);
            }
        }
    }

    // =========================================================
    //  THEME + DRAWING HELPERS
    // =========================================================
    static class Theme
    {
        public static readonly Color Primary = Color.FromArgb(22, 119, 183);
        public static readonly Color PrimaryHover = Color.FromArgb(18, 100, 156);
        public static readonly Color Dark = Color.FromArgb(17, 24, 39);
        public static readonly Color Muted = Color.FromArgb(107, 114, 128);
        public static readonly Color Border = Color.FromArgb(229, 231, 235);
        public static readonly Color Soft = Color.FromArgb(243, 244, 246);
        public static readonly Color SidebarBg = Color.FromArgb(250, 250, 251);

        public static readonly Font Small = new Font("Segoe UI", 9f);
        public static readonly Font Body = new Font("Segoe UI", 10f);
        public static readonly Font BodyBold = new Font("Segoe UI Semibold", 10f);
        public static readonly Font Big = new Font("Segoe UI", 24f);
    }

    static class Gfx
    {
        static readonly FontFamily? IconFamily = FindIconFamily();

        static FontFamily? FindIconFamily()
        {
            using var fc = new InstalledFontCollection();
            foreach (var f in fc.Families)
                if (f.Name == "Segoe MDL2 Assets") return new FontFamily("Segoe MDL2 Assets");
            return null; // icons are skipped if the font is missing
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
            if (radius == 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Text(Graphics g, string text, Font font, Color color, Rectangle rect,
                                TextFormatFlags extra = TextFormatFlags.Left)
        {
            TextRenderer.DrawText(g, text, font, rect, color,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | extra);
        }

        public static Size Measure(string text, Font font) =>
            TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);

        public static void Icon(Graphics g, string glyph, int x, int y, Color color, float size = 11f)
        {
            if (IconFamily == null) return;
            using var f = new Font(IconFamily, size);
            TextRenderer.DrawText(g, glyph, f, new Point(x, y), color, TextFormatFlags.NoPadding);
        }

        public static void IconCentered(Graphics g, string glyph, Rectangle rect, Color color, float size)
        {
            if (IconFamily == null) return;
            using var f = new Font(IconFamily, size);
            TextRenderer.DrawText(g, glyph, f, rect, color,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        public static Color Tint(Color c, double amount) => Color.FromArgb(
            (int)(c.R + (255 - c.R) * amount),
            (int)(c.G + (255 - c.G) * amount),
            (int)(c.B + (255 - c.B) * amount));
    }

    // =========================================================
    //  CUSTOM CONTROLS
    // =========================================================
    class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    class RoundedPanel : BufferedPanel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Radius { get; set; } = 10;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Fill { get; set; } = Color.White;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Stroke { get; set; } = Theme.Border;

        public RoundedPanel() { BackColor = Color.White; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = Gfx.Round(new Rectangle(0, 0, Width - 1, Height - 1), Radius);
            using var b = new SolidBrush(Fill);
            using var pen = new Pen(Stroke);
            e.Graphics.FillPath(b, path);
            e.Graphics.DrawPath(pen, path);
            base.OnPaint(e); // raises Paint event so handlers draw on top
        }
    }

    class RoundedButton : Button
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Radius { get; set; } = 8;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Fill { get; set; } = Theme.Primary;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HoverFill { get; set; } = Theme.PrimaryHover;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Stroke { get; set; } = Color.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color TextColor { get; set; } = Color.White;
        bool hover;

        public RoundedButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = Theme.Body;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowFocusCues => false;
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var path = Gfx.Round(new Rectangle(0, 0, Width - 1, Height - 1), Radius);
            using var b = new SolidBrush(hover ? HoverFill : Fill);
            g.FillPath(b, path);
            if (Stroke != Color.Empty)
            {
                using var pen = new Pen(Stroke);
                g.DrawPath(pen, path);
            }
            Gfx.Text(g, Text, Font, TextColor, new Rectangle(0, 0, Width, Height), TextFormatFlags.HorizontalCenter);
        }
    }

    class NavButton : Button
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Glyph { get; set; } = "";
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Active { get; set; }
        bool hover;

        public NavButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowFocusCues => false;
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.SidebarBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Active || hover)
            {
                using var path = Gfx.Round(r, 8);
                using var b = new SolidBrush(Active ? Color.White : Color.FromArgb(242, 243, 246));
                g.FillPath(b, path);
                if (Active)
                {
                    using var pen = new Pen(Theme.Border);
                    g.DrawPath(pen, path);
                }
            }

            Gfx.Icon(g, Glyph, 14, (Height - 16) / 2, Active ? Theme.Primary : Theme.Muted);
            Gfx.Text(g, Text, Theme.Body, Active ? Theme.Dark : Color.FromArgb(75, 85, 99),
                new Rectangle(42, 0, Width - 46, Height));
        }
    }

    // ---------- Stat card (title, big number, tinted icon) ----------
    class StatCard : RoundedPanel
    {
        string value = "0";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title { get; set; } = "";
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Glyph { get; set; } = "";
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Accent { get; set; } = Theme.Primary;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Value
        {
            get => value;
            set { this.value = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Gfx.Text(g, Title, Theme.Body, Theme.Muted, new Rectangle(24, 20, Width - 100, 22));
            Gfx.Text(g, Value, Theme.Big, Theme.Dark, new Rectangle(24, 50, Width - 100, 42));

            var box = new Rectangle(Width - 24 - 46, 22, 46, 46);
            using (var path = Gfx.Round(box, 12))
            using (var b = new SolidBrush(Gfx.Tint(Accent, 0.88)))
                g.FillPath(b, path);
            Gfx.IconCentered(g, Glyph, box, Accent, 14f);
        }
    }
}