using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HRM
{
    /// <summary>
    /// Full Employer Recommendations management form.
    /// Uses dbo.EmployerRecommendations table linked to dbo.Employee.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmEmployerRecommendations : Form
    {

        // ── State ─────────────────────────────────────────────────────
        private DataTable    _recTable;
        private BindingSource _recBS      = new BindingSource();
        private bool         _isNewRecord = false;
        private bool         _suppressSelection = false;
        private bool         _loaded = false;

        public frmEmployerRecommendations()
        {
            InitializeComponent();
        }

        private void frmEmployerRecommendations_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            splitMain.Panel1MinSize = 200;
            splitMain.Panel2MinSize = 300;
            SyncEmployee();
            LoadRecommendations();

            if (!_loaded)
            {
                splitMain.SizeChanged += (s, ev) => UpdateSplitter();
                if (this.MdiParent is frmMain parent)
                    parent.BindingSource.CurrentChanged += (s, ev) =>
                    {
                        SyncEmployee();
                        LoadRecommendations();
                    };
                _loaded = true;
            }

            UpdateSplitter();
        }

        private void UpdateSplitter()
        {
            if (splitMain.Width <= 510) return;
            int target = (int)(splitMain.Width * 0.58);
            splitMain.SplitterDistance = Math.Max(200, Math.Min(target, splitMain.Width - 304));
        }

        // ══════════════════════════════════════════════════════════════
        //  EMPLOYEE SYNC
        // ══════════════════════════════════════════════════════════════
        private void SyncEmployee()
        {
            if (!(this.MdiParent is frmMain parent)) return;
            if (!(parent.BindingSource.Current is DataRowView row)) return;

            string fn = row["FirstName"]?.ToString() ?? "";
            string ln = row["LastName"]?.ToString()  ?? "";
            lblEmployeeName.Text = $"Preporuke:  {fn} {ln}".Trim();
        }

        private int? CurrentEmployeeId()
        {
            if (!(this.MdiParent is frmMain parent)) return null;
            if (!(parent.BindingSource.Current is DataRowView row)) return null;
            return int.TryParse(row["EmployeeId"]?.ToString(), out int id) ? (int?)id : null;
        }

        // ══════════════════════════════════════════════════════════════
        //  DATA LOADING
        // ══════════════════════════════════════════════════════════════
        private void LoadRecommendations()
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) return;
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                var conditions = new List<string> { "r.EmployeeId = @EmpId" };

                // Rating filter
                string ratingFilter = (cboFilterRating.SelectedItem?.ToString() ?? "Sve");
                if (ratingFilter != "Sve" && int.TryParse(ratingFilter.Substring(0, 1), out int ratingVal))
                    conditions.Add("r.Rating = @Rating");

                // Status filter
                string statusFilter = cboFilterStatus.SelectedItem?.ToString() ?? "Svi";
                if (statusFilter != "Svi")
                    conditions.Add("r.Status = @Status");

                // Year filter
                string yearFilter = cboFilterYear.SelectedItem?.ToString() ?? "Sve";
                if (yearFilter != "Sve")
                    conditions.Add("YEAR(r.DateReceived) = @Year");

                string where = string.Join(" AND ", conditions);

                string query = $@"
                    SELECT r.RecommendationId,
                           r.EmployeeId,
                           r.RecommenderName,
                           r.RecommenderTitle,
                           r.RecommenderCompany,
                           r.RecommenderEmail,
                           r.RecommenderPhone,
                           r.RecommendationType,
                           r.Content,
                           r.Rating,
                           r.Status,
                           r.DateReceived,
                           r.Notes,
                           r.CreatedDate
                    FROM dbo.EmployerRecommendations r
                    WHERE {where}
                    ORDER BY r.DateReceived DESC, r.CreatedDate DESC";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@EmpId", empId.Value);
                    if (ratingFilter != "Sve" && int.TryParse(ratingFilter.Substring(0, 1), out int rv))
                        cmd.Parameters.AddWithValue("@Rating", rv);
                    if (statusFilter != "Svi")
                        cmd.Parameters.AddWithValue("@Status", statusFilter);
                    if (yearFilter != "Sve")
                        cmd.Parameters.AddWithValue("@Year", int.Parse(yearFilter));

                    conn.Open();
                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        _recTable = new DataTable();
                        adapter.Fill(_recTable);
                    }
                }

                _recBS.DataSource    = _recTable;
                dgvRecommendations.DataSource = _recBS;

                ConfigureGridColumns();
                UpdateSummaryCards(empId.Value);
                // Do NOT call ClearDetail() — SelectionChanged populates the detail for the auto-selected row
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri učitavanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureGridColumns()
        {
            if (dgvRecommendations.Columns.Count == 0) return;

            void Hide(string n) { if (dgvRecommendations.Columns[n] != null) dgvRecommendations.Columns[n].Visible = false; }
            void SetHdr(string n, string h, int w)
            {
                if (dgvRecommendations.Columns[n] == null) return;
                dgvRecommendations.Columns[n].HeaderText = h;
                dgvRecommendations.Columns[n].FillWeight  = w;
            }

            Hide("RecommendationId"); Hide("EmployeeId"); Hide("Content"); Hide("Notes");

            SetHdr("RecommenderName",    "Ime preporučitelja",  130);
            SetHdr("RecommenderTitle",   "Pozicija",             110);
            SetHdr("RecommenderCompany", "Kompanija",            120);
            SetHdr("RecommenderEmail",   "Email",                130);
            SetHdr("RecommenderPhone",   "Telefon",               90);
            SetHdr("RecommendationType", "Vrsta",                 80);
            SetHdr("Rating",             "Ocjena",                60);
            SetHdr("Status",             "Status",                90);
            SetHdr("DateReceived",       "Datum",                 90);
            SetHdr("CreatedDate",        "Kreirano",              90);

            foreach (DataGridViewColumn col in dgvRecommendations.Columns)
            {
                if (col.Name == "DateReceived" || col.Name == "CreatedDate")
                    col.DefaultCellStyle.Format = "dd.MM.yyyy";
            }
        }

        private void UpdateSummaryCards(int employeeId)
        {
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                string q = @"
                    SELECT
                        COUNT(*)                                        AS Total,
                        ISNULL(CAST(AVG(CAST(Rating AS FLOAT)) AS DECIMAL(3,1)), 0) AS AvgRating,
                        SUM(CASE WHEN Rating >= 4 THEN 1 ELSE 0 END)   AS HighRating,
                        SUM(CASE WHEN Status = N'Primljeno' THEN 1 ELSE 0 END) AS Received
                    FROM dbo.EmployerRecommendations
                    WHERE EmployeeId = @EmpId";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(q, conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@EmpId", employeeId);
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            SetCard(cardTotal,     rdr["Total"].ToString(),    "Ukupno");
                            SetCard(cardAvg,       rdr["AvgRating"].ToString(), "Prosjek ★");
                            SetCard(cardHigh,      rdr["HighRating"].ToString(),"Odlično (4-5★)");
                            SetCard(cardReceived,  rdr["Received"].ToString(),  "Primljeno");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateSummaryCards error: {ex.Message}");
            }
        }

        private void SetCard(Panel card, string val, string lbl)
        {
            foreach (Control c in card.Controls)
            {
                if (c is Label l)
                {
                    if (l.Name == "valLabel") l.Text = val;
                    if (l.Name == "lblLabel") l.Text = lbl;
                }
            }
        }

        // ══════════════════════════════════════════════════════════════
        //  DETAIL PANEL — populate from selected grid row
        // ══════════════════════════════════════════════════════════════
        private void dgvRecommendations_SelectionChanged(object sender, EventArgs e)
        {
            if (_suppressSelection) return;
            if (dgvRecommendations.CurrentRow == null) return;
            var row = dgvRecommendations.CurrentRow;

            try
            {
                tbxRecommenderName.Text    = row.Cells["RecommenderName"]?.Value?.ToString()    ?? "";
                tbxRecommenderTitle.Text   = row.Cells["RecommenderTitle"]?.Value?.ToString()   ?? "";
                tbxRecommenderCompany.Text = row.Cells["RecommenderCompany"]?.Value?.ToString() ?? "";
                tbxRecommenderEmail.Text   = row.Cells["RecommenderEmail"]?.Value?.ToString()   ?? "";
                tbxRecommenderPhone.Text   = row.Cells["RecommenderPhone"]?.Value?.ToString()   ?? "";
                tbxContent.Text            = row.Cells["Content"]?.Value?.ToString()            ?? "";
                tbxNotes.Text              = row.Cells["Notes"]?.Value?.ToString()              ?? "";

                string recType = row.Cells["RecommendationType"]?.Value?.ToString() ?? "Pisana";
                SelectComboItem(cboType, recType);

                string status = row.Cells["Status"]?.Value?.ToString() ?? "Primljeno";
                SelectComboItem(cboStatus, status);

                if (row.Cells["Rating"]?.Value != null && row.Cells["Rating"].Value != DBNull.Value)
                {
                    decimal rating = Convert.ToDecimal(row.Cells["Rating"].Value);
                    nudRating.Value = Math.Max(nudRating.Minimum, Math.Min(nudRating.Maximum, rating));
                }

                if (row.Cells["DateReceived"]?.Value is DateTime dr)
                    dtpDateReceived.Value = dr;
                else
                    dtpDateReceived.Value = DateTime.Today;

                _isNewRecord = false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SelectionChanged error: {ex.Message}");
            }
        }

        private void SelectComboItem(ComboBox cbo, string value)
        {
            for (int i = 0; i < cbo.Items.Count; i++)
                if (cbo.Items[i].ToString() == value)
                { cbo.SelectedIndex = i; return; }
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        private void ClearDetail()
        {
            tbxRecommenderName.Text    = "";
            tbxRecommenderTitle.Text   = "";
            tbxRecommenderCompany.Text = "";
            tbxRecommenderEmail.Text   = "";
            tbxRecommenderPhone.Text   = "";
            tbxContent.Text            = "";
            tbxNotes.Text              = "";
            cboType.SelectedIndex      = 0;
            cboStatus.SelectedIndex    = 0;
            nudRating.Value            = 5;
            dtpDateReceived.Value      = DateTime.Today;
        }

        // ══════════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ══════════════════════════════════════════════════════════════
        private void btnNew_Click(object sender, EventArgs e)
        {
            _suppressSelection = true;
            dgvRecommendations.ClearSelection();
            _suppressSelection = false;

            ClearDetail();
            _isNewRecord = true;
            tbxRecommenderName.Focus();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) { ShowWarn("Odaberite zaposlenika."); return; }

            if (string.IsNullOrWhiteSpace(tbxRecommenderName.Text))
            { ShowWarn("Ime preporučitelja je obavezno."); return; }

            if (!string.IsNullOrEmpty(tbxRecommenderEmail.Text) &&
                !IsValidEmail(tbxRecommenderEmail.Text))
            { ShowWarn("Email adresa nije ispravna."); return; }

            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();

                    if (_isNewRecord || dgvRecommendations.CurrentRow == null)
                    {
                        string sql = @"
                            INSERT INTO dbo.EmployerRecommendations
                                (EmployeeId, RecommenderName, RecommenderTitle,
                                 RecommenderCompany, RecommenderEmail, RecommenderPhone,
                                 RecommendationType, Content, Rating, Status,
                                 DateReceived, Notes, CreatedDate)
                            VALUES
                                (@EmpId, @Name, @Title,
                                 @Company, @Email, @Phone,
                                 @Type, @Content, @Rating, @Status,
                                 @DateReceived, @Notes, GETDATE())";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int recId = Convert.ToInt32(
                            dgvRecommendations.CurrentRow.Cells["RecommendationId"].Value);
                        string sql = @"
                            UPDATE dbo.EmployerRecommendations
                            SET RecommenderName    = @Name,
                                RecommenderTitle   = @Title,
                                RecommenderCompany = @Company,
                                RecommenderEmail   = @Email,
                                RecommenderPhone   = @Phone,
                                RecommendationType = @Type,
                                Content            = @Content,
                                Rating             = @Rating,
                                Status             = @Status,
                                DateReceived       = @DateReceived,
                                Notes              = @Notes
                            WHERE RecommendationId = @RecId AND EmployeeId = @EmpId";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value);
                            cmd.Parameters.AddWithValue("@RecId", recId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadRecommendations();
                _isNewRecord = false;
                ShowInfo("Preporuka je uspješno snimljena.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri snimanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildParams(SqlCommand cmd, int empId)
        {
            object NullIfEmpty(string s) =>
                string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();

            cmd.Parameters.AddWithValue("@EmpId",        empId);
            cmd.Parameters.AddWithValue("@Name",         tbxRecommenderName.Text.Trim());
            cmd.Parameters.AddWithValue("@Title",        NullIfEmpty(tbxRecommenderTitle.Text));
            cmd.Parameters.AddWithValue("@Company",      NullIfEmpty(tbxRecommenderCompany.Text));
            cmd.Parameters.AddWithValue("@Email",        NullIfEmpty(tbxRecommenderEmail.Text));
            cmd.Parameters.AddWithValue("@Phone",        NullIfEmpty(tbxRecommenderPhone.Text));
            cmd.Parameters.AddWithValue("@Type",         cboType.SelectedItem?.ToString() ?? "Pisana");
            cmd.Parameters.AddWithValue("@Content",      NullIfEmpty(tbxContent.Text));
            cmd.Parameters.AddWithValue("@Rating",       (int)nudRating.Value);
            cmd.Parameters.AddWithValue("@Status",       cboStatus.SelectedItem?.ToString() ?? "Primljeno");
            cmd.Parameters.AddWithValue("@DateReceived", dtpDateReceived.Value.Date);
            cmd.Parameters.AddWithValue("@Notes",        NullIfEmpty(tbxNotes.Text));
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvRecommendations.CurrentRow == null) { ShowWarn("Odaberite preporuku."); return; }
            if (!(this.MdiParent is frmMain parent)) return;

            string name = dgvRecommendations.CurrentRow.Cells["RecommenderName"]?.Value?.ToString() ?? "";
            if (MessageBox.Show($"Obrisati preporuku od \"{name}\"?", "Potvrda",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int recId = Convert.ToInt32(
                    dgvRecommendations.CurrentRow.Cells["RecommendationId"].Value);
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(
                    "DELETE FROM dbo.EmployerRecommendations WHERE RecommendationId = @Id", conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", recId);
                    cmd.ExecuteNonQuery();
                }
                LoadRecommendations();
                ClearDetail();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri brisanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Returns true when <paramref name="email"/> matches a basic but robust
        /// RFC 5322-style pattern: local-part @ domain.tld.
        /// </summary>
        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            // Validates: something@something.something (at least one dot in domain)
            return Regex.IsMatch(email.Trim(),
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                RegexOptions.IgnoreCase);
        }

        private void btnFilter_Click(object sender, EventArgs e)     => LoadRecommendations();
        private void btnClearFilter_Click(object sender, EventArgs e)
        {
            cboFilterRating.SelectedIndex = 0;
            cboFilterStatus.SelectedIndex = 0;
            cboFilterYear.SelectedIndex   = 0;
            LoadRecommendations();
        }

        // ── Grid formatting ───────────────────────────────────────────
        private void dgvRecommendations_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            var col = dgvRecommendations.Columns[e.ColumnIndex];
            if (col == null) return;

            if (col.Name == "Status")
            {
                var (_, fore) = UiHelper.GetStatusColors(e.Value?.ToString());
                e.CellStyle.ForeColor          = fore;
                e.CellStyle.SelectionForeColor = fore;
                e.CellStyle.Font               = AppTheme.FontBold;
                e.FormattingApplied            = true;
            }
            else if (col.Name == "Rating" && e.Value != null && e.Value != DBNull.Value)
            {
                int stars = Convert.ToInt32(e.Value);
                e.Value              = new string('★', stars) + new string('☆', 5 - stars);
                e.CellStyle.ForeColor = stars >= 4 ? AppTheme.Warning : AppTheme.TextMid;
                e.CellStyle.Font      = AppTheme.FontBold;
                e.FormattingApplied   = true;
            }
        }

        // ── Helpers ───────────────────────────────────────────────────
        private static void ShowWarn(string msg) =>
            MessageBox.Show(msg, "Validacija", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        private static void ShowInfo(string msg) =>
            MessageBox.Show(msg, "Uspješno",   MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void frmEmployerRecommendations_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }

        // ── Designer-generated members ──

        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlHeader       = new System.Windows.Forms.Panel();
            this.lblEmployeeName = new System.Windows.Forms.Label();
            this.pnlCards        = new System.Windows.Forms.Panel();
            this.cardTotal       = BuildSummaryCard("cardTotal",    "0",    "Ukupno",         AppTheme.Primary);
            this.cardAvg         = BuildSummaryCard("cardAvg",      "0",    "Prosjek ★",      AppTheme.Warning);
            this.cardHigh        = BuildSummaryCard("cardHigh",     "0",    "Odlično (4-5★)", AppTheme.Success);
            this.cardReceived    = BuildSummaryCard("cardReceived", "0",    "Primljeno",       AppTheme.Accent);

            this.pnlFilter          = new System.Windows.Forms.Panel();
            this.lblFilterRating    = new System.Windows.Forms.Label();
            this.cboFilterRating    = new System.Windows.Forms.ComboBox();
            this.lblFilterStatus    = new System.Windows.Forms.Label();
            this.cboFilterStatus    = new System.Windows.Forms.ComboBox();
            this.lblFilterYear      = new System.Windows.Forms.Label();
            this.cboFilterYear      = new System.Windows.Forms.ComboBox();
            this.btnFilter          = new System.Windows.Forms.Button();
            this.btnClearFilter     = new System.Windows.Forms.Button();

            this.splitMain          = new System.Windows.Forms.SplitContainer();
            this.dgvRecommendations = new System.Windows.Forms.DataGridView();
            this.pnlDetail          = new System.Windows.Forms.Panel();
            this.grpDetail          = new System.Windows.Forms.GroupBox();
            this.lblNameLbl         = new System.Windows.Forms.Label();
            this.tbxRecommenderName = new System.Windows.Forms.TextBox();
            this.lblTitleLbl        = new System.Windows.Forms.Label();
            this.tbxRecommenderTitle = new System.Windows.Forms.TextBox();
            this.lblCompanyLbl      = new System.Windows.Forms.Label();
            this.tbxRecommenderCompany = new System.Windows.Forms.TextBox();
            this.lblEmailLbl        = new System.Windows.Forms.Label();
            this.tbxRecommenderEmail = new System.Windows.Forms.TextBox();
            this.lblPhoneLbl        = new System.Windows.Forms.Label();
            this.tbxRecommenderPhone = new System.Windows.Forms.TextBox();
            this.lblTypeLbl         = new System.Windows.Forms.Label();
            this.cboType            = new System.Windows.Forms.ComboBox();
            this.lblRatingLbl       = new System.Windows.Forms.Label();
            this.nudRating          = new System.Windows.Forms.NumericUpDown();
            this.lblStatusLbl       = new System.Windows.Forms.Label();
            this.cboStatus          = new System.Windows.Forms.ComboBox();
            this.lblDateLbl         = new System.Windows.Forms.Label();
            this.dtpDateReceived    = new System.Windows.Forms.DateTimePicker();
            this.lblContentLbl      = new System.Windows.Forms.Label();
            this.tbxContent         = new System.Windows.Forms.TextBox();
            this.lblNotesLbl        = new System.Windows.Forms.Label();
            this.tbxNotes           = new System.Windows.Forms.TextBox();
            this.pnlActions         = new System.Windows.Forms.Panel();
            this.btnNew             = new System.Windows.Forms.Button();
            this.btnSave            = new System.Windows.Forms.Button();
            this.btnDelete          = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecommendations)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRating)).BeginInit();
            this.pnlHeader.SuspendLayout();
            this.pnlCards.SuspendLayout();
            this.pnlFilter.SuspendLayout();
            this.pnlDetail.SuspendLayout();
            this.grpDetail.SuspendLayout();
            this.pnlActions.SuspendLayout();
            this.SuspendLayout();

            // ── HEADER ────────────────────────────────────────────────
            this.pnlHeader.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Height    = 52;
            this.pnlHeader.BackColor = AppTheme.Primary;
            this.pnlHeader.Controls.Add(this.lblEmployeeName);

            this.lblEmployeeName.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblEmployeeName.Font      = AppTheme.FontH2;
            this.lblEmployeeName.ForeColor = System.Drawing.Color.White;
            this.lblEmployeeName.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblEmployeeName.Padding   = new System.Windows.Forms.Padding(20, 0, 0, 0);
            this.lblEmployeeName.Text      = "Preporuke poslodavaca";

            // ── SUMMARY CARDS ─────────────────────────────────────────
            this.pnlCards.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlCards.Height    = 80;
            this.pnlCards.BackColor = AppTheme.Surface;
            this.pnlCards.Padding   = new System.Windows.Forms.Padding(10, 6, 10, 6);
            this.pnlCards.AutoScroll = true;
            this.pnlCards.MinimumSize = new System.Drawing.Size(480, 80);
            var tblCards = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 4, RowCount = 1,
                BackColor = System.Drawing.Color.Transparent
            };
            for (int i = 0; i < 4; i++)
                tblCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                    System.Windows.Forms.SizeType.Percent, 25f));
            tblCards.Controls.Add(this.cardTotal,    0, 0);
            tblCards.Controls.Add(this.cardAvg,      1, 0);
            tblCards.Controls.Add(this.cardHigh,     2, 0);
            tblCards.Controls.Add(this.cardReceived, 3, 0);
            this.pnlCards.Controls.Add(tblCards);

            // ── FILTER BAR (FlowLayoutPanel) ──────────────────────────
            this.pnlFilter.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlFilter.Height    = 44;
            this.pnlFilter.BackColor = AppTheme.White;

            var flowFilter = new System.Windows.Forms.FlowLayoutPanel
            {
                Dock          = System.Windows.Forms.DockStyle.Fill,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                WrapContents  = false,
                Padding       = new System.Windows.Forms.Padding(8, 8, 4, 4)
            };

            DesignerFilterLabel(this.lblFilterRating, "Ocjena:");
            DesignerFilterCombo(this.cboFilterRating, 130);
            this.cboFilterRating.Items.AddRange(new object[] {
                "Sve", "5 ★★★★★", "4 ★★★★☆", "3 ★★★☆☆", "2 ★★☆☆☆", "1 ★☆☆☆☆" });
            this.cboFilterRating.SelectedIndex = 0;

            DesignerFilterLabel(this.lblFilterStatus, "Status:");
            DesignerFilterCombo(this.cboFilterStatus, 130);
            this.cboFilterStatus.Items.AddRange(new object[] {
                "Svi", "Primljeno", "Na čekanju", "Zatraženo" });
            this.cboFilterStatus.SelectedIndex = 0;

            DesignerFilterLabel(this.lblFilterYear, "Godina:");
            DesignerFilterCombo(this.cboFilterYear, 85);
            int curYear = System.DateTime.Today.Year;
            this.cboFilterYear.Items.Add("Sve");
            for (int y = curYear + 1; y >= curYear - 10; y--)
                this.cboFilterYear.Items.Add(y.ToString());
            this.cboFilterYear.SelectedIndex = 0;

            this.btnFilter.Text      = "🔍 Filtriraj";
            this.btnFilter.Size      = new System.Drawing.Size(100, 28);
            this.btnFilter.Margin    = new System.Windows.Forms.Padding(0, 4, 6, 0);
            this.btnFilter.BackColor = AppTheme.Primary;
            this.btnFilter.ForeColor = AppTheme.White;
            this.btnFilter.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFilter.Font      = AppTheme.FontBody;
            this.btnFilter.FlatAppearance.BorderSize = 0;
            this.btnFilter.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnFilter.Click    += new System.EventHandler(this.btnFilter_Click);

            this.btnClearFilter.Text      = "✕ Poništi";
            this.btnClearFilter.Size      = new System.Drawing.Size(90, 28);
            this.btnClearFilter.Margin    = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.btnClearFilter.BackColor = AppTheme.White;
            this.btnClearFilter.ForeColor = AppTheme.TextMid;
            this.btnClearFilter.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClearFilter.Font      = AppTheme.FontBody;
            this.btnClearFilter.FlatAppearance.BorderColor = AppTheme.Border;
            this.btnClearFilter.FlatAppearance.BorderSize  = 1;
            this.btnClearFilter.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnClearFilter.Click    += new System.EventHandler(this.btnClearFilter_Click);

            flowFilter.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.lblFilterRating, this.cboFilterRating,
                this.lblFilterStatus, this.cboFilterStatus,
                this.lblFilterYear,   this.cboFilterYear,
                this.btnFilter,       this.btnClearFilter });
            this.pnlFilter.Controls.Add(flowFilter);

            // ── SPLIT CONTAINER ───────────────────────────────────────
            this.splitMain.Dock             = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Orientation      = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterWidth    = 4;
            this.splitMain.BackColor        = AppTheme.BorderLight;
            this.splitMain.Panel1MinSize    = 100;
            this.splitMain.Panel2MinSize    = 100;

            this.splitMain.Panel1.Controls.Add(this.dgvRecommendations);
            this.splitMain.Panel1.BackColor  = AppTheme.White;
            this.dgvRecommendations.Dock     = System.Windows.Forms.DockStyle.Fill;
            UiHelper.StyleGrid(this.dgvRecommendations, readOnly: true);
            this.dgvRecommendations.SelectionChanged  += new System.EventHandler(this.dgvRecommendations_SelectionChanged);
            this.dgvRecommendations.CellFormatting    += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvRecommendations_CellFormatting);

            this.splitMain.Panel2.Controls.Add(this.pnlDetail);
            this.splitMain.Panel2.BackColor = AppTheme.Surface;

            // ── DETAIL PANEL ──────────────────────────────────────────
            this.pnlDetail.Dock       = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetail.BackColor  = AppTheme.Surface;
            this.pnlDetail.Padding    = new System.Windows.Forms.Padding(6);
            this.pnlDetail.AutoScroll = true;
            this.pnlDetail.Controls.Add(this.grpDetail);

            this.grpDetail.Dock      = System.Windows.Forms.DockStyle.Top;
            this.grpDetail.Height    = 560;
            this.grpDetail.Text      = "Detalji preporuke";
            this.grpDetail.Font      = AppTheme.FontBold;
            this.grpDetail.BackColor = AppTheme.White;

            // TableLayoutPanel inside grpDetail
            var tblDetail = new System.Windows.Forms.TableLayoutPanel
            {
                Dock        = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 2,
                Padding     = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblDetail.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 145f));
            tblDetail.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            for (int i = 0; i < 9; i++)
                tblDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Absolute, 34f));
            tblDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 100f)); // content
            tblDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 80f));  // notes

            DesignerLabelStyle(this.lblNameLbl,    "Ime preporučitelja:");
            DesignerLabelStyle(this.lblTitleLbl,   "Pozicija:");
            DesignerLabelStyle(this.lblCompanyLbl, "Kompanija:");
            DesignerLabelStyle(this.lblEmailLbl,   "Email:");
            DesignerLabelStyle(this.lblPhoneLbl,   "Telefon:");
            DesignerLabelStyle(this.lblTypeLbl,    "Vrsta preporuke:");
            DesignerLabelStyle(this.lblRatingLbl,  "Ocjena (1-5):");
            DesignerLabelStyle(this.lblStatusLbl,  "Status:");
            DesignerLabelStyle(this.lblDateLbl,    "Datum preporuke:");
            DesignerLabelStyle(this.lblContentLbl, "Tekst preporuke:");
            DesignerLabelStyle(this.lblNotesLbl,   "Napomena:");

            DesignerTextBoxStyle(this.tbxRecommenderName);
            DesignerTextBoxStyle(this.tbxRecommenderTitle);
            DesignerTextBoxStyle(this.tbxRecommenderCompany);
            DesignerTextBoxStyle(this.tbxRecommenderEmail);
            DesignerTextBoxStyle(this.tbxRecommenderPhone);

            this.cboType.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboType.Font          = AppTheme.FontBody;
            this.cboType.Items.AddRange(new object[] {
                "Pisana", "Usmena", "LinkedIn", "Email", "Telefon", "Ostalo" });
            this.cboType.SelectedIndex = 0;

            this.nudRating.Dock    = System.Windows.Forms.DockStyle.Fill;
            this.nudRating.Minimum = 1;
            this.nudRating.Maximum = 5;
            this.nudRating.Value   = 5;
            this.nudRating.Font    = AppTheme.FontBody;

            this.cboStatus.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Font          = AppTheme.FontBody;
            this.cboStatus.Items.AddRange(new object[] {
                "Primljeno", "Na čekanju", "Zatraženo" });
            this.cboStatus.SelectedIndex = 0;

            this.dtpDateReceived.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpDateReceived.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDateReceived.Font   = AppTheme.FontBody;

            this.tbxContent.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxContent.Multiline   = true;
            this.tbxContent.ScrollBars  = System.Windows.Forms.ScrollBars.Vertical;
            this.tbxContent.Font        = AppTheme.FontBody;
            this.tbxContent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.tbxNotes.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxNotes.Multiline   = true;
            this.tbxNotes.ScrollBars  = System.Windows.Forms.ScrollBars.Vertical;
            this.tbxNotes.Font        = AppTheme.FontBody;
            this.tbxNotes.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            tblDetail.Controls.Add(this.lblNameLbl,             0, 0);
            tblDetail.Controls.Add(this.tbxRecommenderName,     1, 0);
            tblDetail.Controls.Add(this.lblTitleLbl,            0, 1);
            tblDetail.Controls.Add(this.tbxRecommenderTitle,    1, 1);
            tblDetail.Controls.Add(this.lblCompanyLbl,          0, 2);
            tblDetail.Controls.Add(this.tbxRecommenderCompany,  1, 2);
            tblDetail.Controls.Add(this.lblEmailLbl,            0, 3);
            tblDetail.Controls.Add(this.tbxRecommenderEmail,    1, 3);
            tblDetail.Controls.Add(this.lblPhoneLbl,            0, 4);
            tblDetail.Controls.Add(this.tbxRecommenderPhone,    1, 4);
            tblDetail.Controls.Add(this.lblTypeLbl,             0, 5);
            tblDetail.Controls.Add(this.cboType,                1, 5);
            tblDetail.Controls.Add(this.lblRatingLbl,           0, 6);
            tblDetail.Controls.Add(this.nudRating,              1, 6);
            tblDetail.Controls.Add(this.lblStatusLbl,           0, 7);
            tblDetail.Controls.Add(this.cboStatus,              1, 7);
            tblDetail.Controls.Add(this.lblDateLbl,             0, 8);
            tblDetail.Controls.Add(this.dtpDateReceived,        1, 8);
            tblDetail.Controls.Add(this.lblContentLbl,          0, 9);
            tblDetail.Controls.Add(this.tbxContent,             1, 9);
            tblDetail.Controls.Add(this.lblNotesLbl,            0, 10);
            tblDetail.Controls.Add(this.tbxNotes,               1, 10);
            this.grpDetail.Controls.Add(tblDetail);

            // ── ACTION BUTTONS ────────────────────────────────────────
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(12, 10, 12, 10);

            this.btnNew.Text      = "+ Nova";
            this.btnNew.Location  = new System.Drawing.Point(12, 10);
            this.btnNew.Size      = new System.Drawing.Size(90, 32);
            this.btnNew.BackColor = AppTheme.Primary;
            this.btnNew.ForeColor = AppTheme.White;
            this.btnNew.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNew.Font      = AppTheme.FontBold;
            this.btnNew.FlatAppearance.BorderSize = 0;
            this.btnNew.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnNew.Click    += new System.EventHandler(this.btnNew_Click);

            this.btnSave.Text      = "💾 Spremi";
            this.btnSave.Location  = new System.Drawing.Point(112, 10);
            this.btnSave.Size      = new System.Drawing.Size(100, 32);
            this.btnSave.BackColor = AppTheme.Success;
            this.btnSave.ForeColor = AppTheme.White;
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Font      = AppTheme.FontBold;
            this.btnSave.FlatAppearance.BorderSize = 0;
            this.btnSave.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnSave.Click    += new System.EventHandler(this.btnSave_Click);

            this.btnDelete.Text      = "🗑 Obriši";
            this.btnDelete.Location  = new System.Drawing.Point(224, 10);
            this.btnDelete.Size      = new System.Drawing.Size(100, 32);
            this.btnDelete.BackColor = AppTheme.Danger;
            this.btnDelete.ForeColor = AppTheme.White;
            this.btnDelete.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDelete.Font      = AppTheme.FontBold;
            this.btnDelete.FlatAppearance.BorderSize = 0;
            this.btnDelete.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnDelete.Click    += new System.EventHandler(this.btnDelete_Click);

            this.pnlActions.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.btnNew, this.btnSave, this.btnDelete });
            this.pnlDetail.Controls.Add(this.pnlActions);

            // ── frmEmployerRecommendations ────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1100, 700);
            this.MinimumSize         = new System.Drawing.Size(900, 560);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlFilter);
            this.Controls.Add(this.pnlCards);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmEmployerRecommendations";
            this.Text        = "Preporuke poslodavaca";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load        += new System.EventHandler(this.frmEmployerRecommendations_Load);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmEmployerRecommendations_FormClosing);

            this.splitMain.SplitterDistance = 100;
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecommendations)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRating)).EndInit();
            this.pnlHeader.ResumeLayout(false);
            this.pnlCards.ResumeLayout(false);
            this.pnlFilter.ResumeLayout(false);
            this.pnlDetail.ResumeLayout(false);
            this.grpDetail.ResumeLayout(false);
            this.pnlActions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel BuildSummaryCard(
            string name, string value, string label, System.Drawing.Color accent)
        {
            var card = new System.Windows.Forms.Panel {
                Name = name, BackColor = AppTheme.White,
                Margin = new System.Windows.Forms.Padding(4),
                Dock = System.Windows.Forms.DockStyle.Fill
            };
            card.Paint += (s, e) => {
                using (var pen = new System.Drawing.Pen(accent, 3))
                    e.Graphics.DrawLine(pen, 0, card.Height - 3, card.Width, card.Height - 3);
                using (var pen = new System.Drawing.Pen(AppTheme.BorderLight, 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            card.Controls.Add(new System.Windows.Forms.Label {
                Name = "valLabel", Text = value, Font = AppTheme.FontNumber,
                ForeColor = accent, TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Dock = System.Windows.Forms.DockStyle.Fill, AutoSize = false });
            card.Controls.Add(new System.Windows.Forms.Label {
                Name = "lblLabel", Text = label, Font = AppTheme.FontSmall,
                ForeColor = AppTheme.TextMuted, TextAlign = System.Drawing.ContentAlignment.BottomCenter,
                Dock = System.Windows.Forms.DockStyle.Bottom, Height = 20, AutoSize = false });
            return card;
        }

        // ── Design-time helpers (must live outside InitializeComponent) ──
        private static void DesignerLabelStyle(System.Windows.Forms.Label l, string text)
        {
            l.Text      = text;
            l.AutoSize  = false;
            l.Dock      = System.Windows.Forms.DockStyle.Fill;
            l.Font      = AppTheme.FontLabel;
            l.ForeColor = AppTheme.TextMid;
            l.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        }

        private static void DesignerFilterLabel(System.Windows.Forms.Label l, string text)
        {
            l.Text      = text;
            l.AutoSize  = true;
            l.Font      = AppTheme.FontLabel;
            l.ForeColor = AppTheme.TextMid;
            l.Margin    = new System.Windows.Forms.Padding(2, 6, 4, 0);
        }

        private static void DesignerFilterCombo(System.Windows.Forms.ComboBox c, int width)
        {
            c.Width         = width;
            c.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            c.Font          = AppTheme.FontBody;
            c.Margin        = new System.Windows.Forms.Padding(0, 4, 14, 0);
        }

        private static void DesignerTextBoxStyle(System.Windows.Forms.TextBox t)
        {
            t.Dock        = System.Windows.Forms.DockStyle.Fill;
            t.Font        = AppTheme.FontBody;
            t.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        }

        private System.Windows.Forms.Panel            pnlHeader;
        private System.Windows.Forms.Label            lblEmployeeName;
        private System.Windows.Forms.Panel            pnlCards;
        private System.Windows.Forms.Panel            cardTotal;
        private System.Windows.Forms.Panel            cardAvg;
        private System.Windows.Forms.Panel            cardHigh;
        private System.Windows.Forms.Panel            cardReceived;
        private System.Windows.Forms.Panel            pnlFilter;
        private System.Windows.Forms.Label            lblFilterRating;
        private System.Windows.Forms.ComboBox         cboFilterRating;
        private System.Windows.Forms.Label            lblFilterStatus;
        private System.Windows.Forms.ComboBox         cboFilterStatus;
        private System.Windows.Forms.Label            lblFilterYear;
        private System.Windows.Forms.ComboBox         cboFilterYear;
        private System.Windows.Forms.Button           btnFilter;
        private System.Windows.Forms.Button           btnClearFilter;
        private System.Windows.Forms.SplitContainer   splitMain;
        private System.Windows.Forms.DataGridView     dgvRecommendations;
        private System.Windows.Forms.Panel            pnlDetail;
        private System.Windows.Forms.GroupBox         grpDetail;
        private System.Windows.Forms.Label            lblNameLbl;
        private System.Windows.Forms.TextBox          tbxRecommenderName;
        private System.Windows.Forms.Label            lblTitleLbl;
        private System.Windows.Forms.TextBox          tbxRecommenderTitle;
        private System.Windows.Forms.Label            lblCompanyLbl;
        private System.Windows.Forms.TextBox          tbxRecommenderCompany;
        private System.Windows.Forms.Label            lblEmailLbl;
        private System.Windows.Forms.TextBox          tbxRecommenderEmail;
        private System.Windows.Forms.Label            lblPhoneLbl;
        private System.Windows.Forms.TextBox          tbxRecommenderPhone;
        private System.Windows.Forms.Label            lblTypeLbl;
        private System.Windows.Forms.ComboBox         cboType;
        private System.Windows.Forms.Label            lblRatingLbl;
        private System.Windows.Forms.NumericUpDown    nudRating;
        private System.Windows.Forms.Label            lblStatusLbl;
        private System.Windows.Forms.ComboBox         cboStatus;
        private System.Windows.Forms.Label            lblDateLbl;
        private System.Windows.Forms.DateTimePicker   dtpDateReceived;
        private System.Windows.Forms.Label            lblContentLbl;
        private System.Windows.Forms.TextBox          tbxContent;
        private System.Windows.Forms.Label            lblNotesLbl;
        private System.Windows.Forms.TextBox          tbxNotes;
        private System.Windows.Forms.Panel            pnlActions;
        private System.Windows.Forms.Button           btnNew;
        private System.Windows.Forms.Button           btnSave;
        private System.Windows.Forms.Button           btnDelete;
}
}
