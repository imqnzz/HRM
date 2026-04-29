using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HRM
{
    /// <summary>
    /// Full Absence / PTO management form.
    /// Replaces frmIzostanci. Uses dbo.Absence and dbo.AbsenceType tables.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmAbsence : Form
    {

        // ── State ─────────────────────────────────────────────────────
        private DataTable _absenceTable;
        private BindingSource _absenceBS = new BindingSource();
        private bool _isNewRecord = false;
        private bool _suppressSelection = false;
        private bool _loaded = false;

        public frmAbsence()
        {
            InitializeComponent();
        }

        private void frmAbsence_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            splitMain.Panel1MinSize = 200;
            splitMain.Panel2MinSize = 300;
            LoadAbsenceTypes();
            SyncEmployee();
            LoadAbsences();

            if (!_loaded)
            {
                splitMain.SizeChanged += (s, ev) => UpdateSplitter();
                if (this.MdiParent is frmMain parent)
                    parent.BindingSource.CurrentChanged += (s, ev) =>
                    {
                        SyncEmployee();
                        LoadAbsences();
                    };
                _loaded = true;
            }

            UpdateSplitter();
        }

        private void UpdateSplitter()
        {
            if (splitMain.Width <= 510) return;
            int target = (int)(splitMain.Width * 0.60);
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
            lblEmployeeName.Text = $"Izostanci:  {fn} {ln}".Trim();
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
        private void LoadAbsenceTypes()
        {
            if (!(this.MdiParent is frmMain parent)) return;

            cboAbsenceType.Items.Clear();
            cboAbsenceType.Items.Add(new ComboItem(0, "— Odaberi vrstu —"));
            cboFilterType.Items.Clear();
            cboFilterType.Items.Add(new ComboItem(0, "Sve vrste"));

            try
            {
                string q = "SELECT AbsenceTypeId, Title FROM dbo.AbsenceType ORDER BY Title";
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(q, conn))
                {
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            int    id    = rdr.GetInt32(0);
                            string title = rdr.GetString(1);
                            cboAbsenceType.Items.Add(new ComboItem(id, title));
                            cboFilterType.Items.Add(new ComboItem(id, title));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadAbsenceTypes error: {ex.Message}");
                // Non-critical: combo boxes will show only the default "all" item
            }

            cboAbsenceType.SelectedIndex = 0;
            cboFilterType.SelectedIndex  = 0;
        }

        private void LoadAbsences()
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) return;
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                // Build WHERE
                var conditions = new List<string> { "a.EmployeeId = @EmpId" };
                var filterType = (cboFilterType.SelectedItem as ComboItem)?.Id ?? 0;
                if (filterType > 0) conditions.Add("a.AbsenceTypeId = @TypeId");

                string yearFilter = cboFilterYear.SelectedItem?.ToString() ?? "Sve";
                if (yearFilter != "Sve") conditions.Add("YEAR(a.StartDate) = @Year");

                string statusFilter = cboFilterStatus.SelectedItem?.ToString() ?? "Svi";
                if (statusFilter != "Svi") conditions.Add("a.Status = @Status");

                string where = string.Join(" AND ", conditions);

                string query = $@"
                    SELECT a.AbsenceId,
                           a.EmployeeId,
                           a.AbsenceTypeId,
                           t.Title          AS AbsenceTypeName,
                           a.Title          AS AbsenceTitle,
                           a.StartDate,
                           a.EndDate,
                           a.NumberOfDays,
                           a.Status,
                           a.Note,
                           a.CreatedDate
                    FROM dbo.Absence a
                    JOIN dbo.AbsenceType t ON t.AbsenceTypeId = a.AbsenceTypeId
                    WHERE {where}
                    ORDER BY a.StartDate DESC";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@EmpId", empId.Value);
                    if (filterType > 0)        cmd.Parameters.AddWithValue("@TypeId", filterType);
                    if (yearFilter != "Sve")   cmd.Parameters.AddWithValue("@Year",   int.Parse(yearFilter));
                    if (statusFilter != "Svi") cmd.Parameters.AddWithValue("@Status", statusFilter);

                    conn.Open();
                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        _absenceTable = new DataTable();
                        adapter.Fill(_absenceTable);
                    }
                }

                _absenceBS.DataSource = _absenceTable;
                dgvAbsence.DataSource = _absenceBS;

                ConfigureGridColumns();
                UpdateSummaryCards(empId.Value);
                // Do NOT call ClearDetail() here — SelectionChanged already populated
                // the detail for the auto-selected row. Calling ClearDetail() wipes it,
                // and clicking row 0 again won't re-fire SelectionChanged.
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri učitavanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureGridColumns()
        {
            if (dgvAbsence.Columns.Count == 0) return;

            void Hide(string n) { if (dgvAbsence.Columns[n] != null) dgvAbsence.Columns[n].Visible = false; }
            void SetHdr(string n, string h, int w)
            {
                if (dgvAbsence.Columns[n] == null) return;
                dgvAbsence.Columns[n].HeaderText = h;
                dgvAbsence.Columns[n].FillWeight  = w;
            }

            Hide("AbsenceId"); Hide("EmployeeId"); Hide("AbsenceTypeId"); Hide("Note");

            SetHdr("AbsenceTypeName", "Vrsta",        100);
            SetHdr("AbsenceTitle",    "Naziv",         140);
            SetHdr("StartDate",       "Od",             80);
            SetHdr("EndDate",         "Do",             80);
            SetHdr("NumberOfDays",    "Dana",           55);
            SetHdr("Status",          "Status",         90);
            SetHdr("CreatedDate",     "Kreirano",       100);

            // Date format
            foreach (DataGridViewColumn col in dgvAbsence.Columns)
            {
                if (col.Name == "StartDate" || col.Name == "EndDate" || col.Name == "CreatedDate")
                    col.DefaultCellStyle.Format = "dd.MM.yyyy";
            }
        }

        private void UpdateSummaryCards(int employeeId)
        {
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                string year = cboFilterYear.SelectedItem?.ToString() ?? "Sve";
                string yearCond = year != "Sve" ? "AND YEAR(a.StartDate) = @Year" : "";

                string q = $@"
                    SELECT
                        COUNT(*)                                         AS Total,
                        ISNULL(SUM(a.NumberOfDays), 0)                  AS TotalDays,
                        ISNULL(SUM(CASE WHEN t.Title LIKE '%odmor%' OR t.Title LIKE '%annual%'
                                        THEN a.NumberOfDays END), 0)    AS VacationDays,
                        ISNULL(SUM(CASE WHEN t.Title LIKE '%bolovanje%' OR t.Title LIKE '%sick%'
                                        THEN a.NumberOfDays END), 0)    AS SickDays
                    FROM dbo.Absence a
                    JOIN dbo.AbsenceType t ON t.AbsenceTypeId = a.AbsenceTypeId
                    WHERE a.EmployeeId = @EmpId {yearCond}";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(q, conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@EmpId", employeeId);
                    if (year != "Sve") cmd.Parameters.AddWithValue("@Year", int.Parse(year));

                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            SetCard(cardTotal,    rdr["Total"].ToString(),    "Ukupno");
                            SetCard(cardTotalDays,rdr["TotalDays"].ToString(), "Dana");
                            SetCard(cardVacation, rdr["VacationDays"].ToString(), "Odmor");
                            SetCard(cardSick,     rdr["SickDays"].ToString(), "Bolovanje");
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
        //  DETAIL PANEL
        // ══════════════════════════════════════════════════════════════
        private void dgvAbsence_SelectionChanged(object sender, EventArgs e)
        {
            if (_suppressSelection) return;
            if (dgvAbsence.CurrentRow == null) return;
            var row = dgvAbsence.CurrentRow;

            try
            {
            // Find matching type in combo
            int typeId = 0;
            if (row.Cells["AbsenceTypeId"] != null && row.Cells["AbsenceTypeId"].Value != DBNull.Value)
                typeId = Convert.ToInt32(row.Cells["AbsenceTypeId"].Value);

            for (int i = 0; i < cboAbsenceType.Items.Count; i++)
            {
                if ((cboAbsenceType.Items[i] as ComboItem)?.Id == typeId)
                { cboAbsenceType.SelectedIndex = i; break; }
            }

            tbxTitle.Text = row.Cells["AbsenceTitle"]?.Value?.ToString() ?? "";

            if (row.Cells["StartDate"]?.Value is DateTime sd)
                dtpStartDate.Value = sd;
            if (row.Cells["EndDate"]?.Value is DateTime ed)
                dtpEndDate.Value = ed;

            if (row.Cells["NumberOfDays"]?.Value != null &&
                row.Cells["NumberOfDays"].Value != DBNull.Value)
            {
                // Clamp to nudDays range to prevent ArgumentOutOfRangeException
                decimal days = Convert.ToDecimal(row.Cells["NumberOfDays"].Value);
                nudDays.Value = Math.Max(nudDays.Minimum, Math.Min(nudDays.Maximum, days));
            }

            tbxNote.Text = row.Cells["Note"]?.Value?.ToString() ?? "";

            // Status
            string status = row.Cells["Status"]?.Value?.ToString() ?? "Na čekanju";
            for (int i = 0; i < cboStatus.Items.Count; i++)
                if (cboStatus.Items[i].ToString() == status)
                { cboStatus.SelectedIndex = i; break; }

            _isNewRecord = false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SelectionChanged error: {ex.Message}");
            }
        }

        private void ClearDetail()
        {
            cboAbsenceType.SelectedIndex = 0;
            tbxTitle.Text      = "";
            dtpStartDate.Value = DateTime.Today;
            dtpEndDate.Value   = DateTime.Today;
            nudDays.Value      = 1;
            tbxNote.Text       = "";
            cboStatus.SelectedIndex = 0;
        }

        // ══════════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ══════════════════════════════════════════════════════════════
        private void btnNew_Click(object sender, EventArgs e)
        {
            _suppressSelection = true;
            dgvAbsence.ClearSelection();
            _suppressSelection = false;

            ClearDetail();
            _isNewRecord = true;
            tbxTitle.Focus();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) { ShowWarn("Odaberite zaposlenika."); return; }

            var selectedType = cboAbsenceType.SelectedItem as ComboItem;
            if (selectedType == null || selectedType.Id == 0)
            { ShowWarn("Odaberite vrstu izostanka."); return; }

            if (string.IsNullOrWhiteSpace(tbxTitle.Text))
            { ShowWarn("Naziv izostanka je obavezan."); return; }

            if (dtpEndDate.Value < dtpStartDate.Value)
            { ShowWarn("Krajnji datum ne može biti prije početnog."); return; }

            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();

                    if (_isNewRecord || dgvAbsence.CurrentRow == null)
                    {
                        // INSERT
                        string sql = @"
                            INSERT INTO dbo.Absence
                                (EmployeeId, AbsenceTypeId, Title, StartDate, EndDate,
                                 NumberOfDays, Status, Note, CreatedDate)
                            VALUES
                                (@EmpId, @TypeId, @Title, @Start, @End,
                                 @Days, @Status, @Note, GETDATE())";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value, selectedType.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // UPDATE
                        int absId = Convert.ToInt32(
                            dgvAbsence.CurrentRow.Cells["AbsenceId"].Value);
                        string sql = @"
                            UPDATE dbo.Absence
                            SET AbsenceTypeId = @TypeId,
                                Title         = @Title,
                                StartDate     = @Start,
                                EndDate       = @End,
                                NumberOfDays  = @Days,
                                Status        = @Status,
                                Note          = @Note
                            WHERE AbsenceId = @AbsId AND EmployeeId = @EmpId";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value, selectedType.Id);
                            cmd.Parameters.AddWithValue("@AbsId", absId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadAbsences();
                _isNewRecord = false;
                ShowInfo("Izostanak je uspješno snimljen.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri snimanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildParams(SqlCommand cmd, int empId, int typeId)
        {
            cmd.Parameters.AddWithValue("@EmpId",  empId);
            cmd.Parameters.AddWithValue("@TypeId", typeId);
            cmd.Parameters.AddWithValue("@Title",  tbxTitle.Text.Trim());
            cmd.Parameters.AddWithValue("@Start",  dtpStartDate.Value.Date);
            cmd.Parameters.AddWithValue("@End",    dtpEndDate.Value.Date);
            cmd.Parameters.AddWithValue("@Days",   nudDays.Value);
            cmd.Parameters.AddWithValue("@Status", cboStatus.SelectedItem?.ToString() ?? "Na čekanju");
            cmd.Parameters.AddWithValue("@Note",
                (object)(string.IsNullOrEmpty(tbxNote.Text) ? null : tbxNote.Text.Trim())
                ?? DBNull.Value);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvAbsence.CurrentRow == null) { ShowWarn("Odaberite izostanak."); return; }
            if (!(this.MdiParent is frmMain parent)) return;

            if (MessageBox.Show("Obrisati ovaj izostanak?", "Potvrda",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int absId = Convert.ToInt32(dgvAbsence.CurrentRow.Cells["AbsenceId"].Value);
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(
                    "DELETE FROM dbo.Absence WHERE AbsenceId = @Id", conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", absId);
                    cmd.ExecuteNonQuery();
                }
                LoadAbsences();
                ClearDetail();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri brisanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnFilter_Click(object sender, EventArgs e) => LoadAbsences();

        private void btnClearFilter_Click(object sender, EventArgs e)
        {
            cboFilterType.SelectedIndex   = 0;
            cboFilterStatus.SelectedIndex = 0;
            cboFilterYear.SelectedIndex   = 0;
            LoadAbsences();
        }

        // ── Auto-calculate days (excludes weekends) ───────────────────
        private void dtpDates_ValueChanged(object sender, EventArgs e)
        {
            if (dtpEndDate.Value < dtpStartDate.Value)
            {
                dtpEndDate.Value = dtpStartDate.Value;
                return;
            }
            int days = CountWorkingDays(dtpStartDate.Value.Date, dtpEndDate.Value.Date);
            nudDays.Value = Math.Max(1, days);
        }

        private static int CountWorkingDays(DateTime start, DateTime end)
        {
            int count = 0;
            for (DateTime d = start; d <= end; d = d.AddDays(1))
                if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                    count++;
            return count;
        }

        // ── Status colour in grid ─────────────────────────────────────
        private void dgvAbsence_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            if (dgvAbsence.Columns[e.ColumnIndex]?.Name != "Status") return;
            var (back, fore) = UiHelper.GetStatusColors(e.Value?.ToString());
            e.CellStyle.ForeColor          = fore;
            e.CellStyle.SelectionForeColor = fore;
            e.CellStyle.Font               = AppTheme.FontBold;
            e.FormattingApplied            = true;
        }

        // ── Helpers ───────────────────────────────────────────────────
        private static void ShowWarn(string msg) =>
            MessageBox.Show(msg, "Validacija", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        private static void ShowInfo(string msg) =>
            MessageBox.Show(msg, "Uspješno",   MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void frmAbsence_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }

        // ── Small DTO for combo items ────────────────────────────────
        private class ComboItem
        {
            public int    Id    { get; }
            public string Label { get; }
            public ComboItem(int id, string label) { Id = id; Label = label; }
            public override string ToString() => Label;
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
            this.cardTotal       = BuildSummaryCard("cardTotal",    "0", "Ukupno",    AppTheme.Primary);
            this.cardTotalDays   = BuildSummaryCard("cardTotalDays","0", "Dana",      AppTheme.Accent);
            this.cardVacation    = BuildSummaryCard("cardVacation", "0", "Odmor",     AppTheme.Success);
            this.cardSick        = BuildSummaryCard("cardSick",     "0", "Bolovanje", AppTheme.Warning);

            this.pnlFilter       = new System.Windows.Forms.Panel();
            this.lblFilterType   = new System.Windows.Forms.Label();
            this.cboFilterType   = new System.Windows.Forms.ComboBox();
            this.lblFilterStatus = new System.Windows.Forms.Label();
            this.cboFilterStatus = new System.Windows.Forms.ComboBox();
            this.lblFilterYear   = new System.Windows.Forms.Label();
            this.cboFilterYear   = new System.Windows.Forms.ComboBox();
            this.btnFilter       = new System.Windows.Forms.Button();
            this.btnClearFilter  = new System.Windows.Forms.Button();

            this.splitMain       = new System.Windows.Forms.SplitContainer();
            this.dgvAbsence      = new System.Windows.Forms.DataGridView();
            this.pnlDetail       = new System.Windows.Forms.Panel();
            this.grpDetail       = new System.Windows.Forms.GroupBox();
            this.lblTypeLbl      = new System.Windows.Forms.Label();
            this.cboAbsenceType  = new System.Windows.Forms.ComboBox();
            this.lblTitleLbl     = new System.Windows.Forms.Label();
            this.tbxTitle        = new System.Windows.Forms.TextBox();
            this.lblStartLbl     = new System.Windows.Forms.Label();
            this.dtpStartDate    = new System.Windows.Forms.DateTimePicker();
            this.lblEndLbl       = new System.Windows.Forms.Label();
            this.dtpEndDate      = new System.Windows.Forms.DateTimePicker();
            this.lblDaysLbl      = new System.Windows.Forms.Label();
            this.nudDays         = new System.Windows.Forms.NumericUpDown();
            this.lblStatusLbl    = new System.Windows.Forms.Label();
            this.cboStatus       = new System.Windows.Forms.ComboBox();
            this.lblNoteLbl      = new System.Windows.Forms.Label();
            this.tbxNote         = new System.Windows.Forms.TextBox();
            this.pnlActions      = new System.Windows.Forms.Panel();
            this.btnNew          = new System.Windows.Forms.Button();
            this.btnSave         = new System.Windows.Forms.Button();
            this.btnDelete       = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAbsence)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDays)).BeginInit();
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
            this.lblEmployeeName.Text      = "Izostanci";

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
            tblCards.Controls.Add(this.cardTotal,     0, 0);
            tblCards.Controls.Add(this.cardTotalDays, 1, 0);
            tblCards.Controls.Add(this.cardVacation,  2, 0);
            tblCards.Controls.Add(this.cardSick,      3, 0);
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

            this.lblFilterType.Text      = "Vrsta:";
            this.lblFilterType.AutoSize  = true;
            this.lblFilterType.Font      = AppTheme.FontLabel;
            this.lblFilterType.ForeColor = AppTheme.TextMid;
            this.lblFilterType.Margin    = new System.Windows.Forms.Padding(2, 6, 4, 0);

            this.cboFilterType.Width         = 150;
            this.cboFilterType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterType.Font          = AppTheme.FontBody;
            this.cboFilterType.Margin        = new System.Windows.Forms.Padding(0, 4, 14, 0);

            this.lblFilterStatus.Text      = "Status:";
            this.lblFilterStatus.AutoSize  = true;
            this.lblFilterStatus.Font      = AppTheme.FontLabel;
            this.lblFilterStatus.ForeColor = AppTheme.TextMid;
            this.lblFilterStatus.Margin    = new System.Windows.Forms.Padding(2, 6, 4, 0);

            this.cboFilterStatus.Width         = 130;
            this.cboFilterStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterStatus.Font          = AppTheme.FontBody;
            this.cboFilterStatus.Margin        = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.cboFilterStatus.Items.AddRange(new object[] {
                "Svi", "Na čekanju", "Odobreno", "Odbijeno", "Otkazano" });
            this.cboFilterStatus.SelectedIndex = 0;

            this.lblFilterYear.Text      = "Godina:";
            this.lblFilterYear.AutoSize  = true;
            this.lblFilterYear.Font      = AppTheme.FontLabel;
            this.lblFilterYear.ForeColor = AppTheme.TextMid;
            this.lblFilterYear.Margin    = new System.Windows.Forms.Padding(2, 6, 4, 0);

            this.cboFilterYear.Width         = 85;
            this.cboFilterYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterYear.Font          = AppTheme.FontBody;
            this.cboFilterYear.Margin        = new System.Windows.Forms.Padding(0, 4, 14, 0);
            int curYear = System.DateTime.Today.Year;
            this.cboFilterYear.Items.Add("Sve");
            for (int y = curYear + 1; y >= curYear - 5; y--)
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
                this.lblFilterType, this.cboFilterType,
                this.lblFilterStatus, this.cboFilterStatus,
                this.lblFilterYear, this.cboFilterYear,
                this.btnFilter, this.btnClearFilter });
            this.pnlFilter.Controls.Add(flowFilter);

            // ── SPLIT CONTAINER ───────────────────────────────────────
            this.splitMain.Dock             = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Orientation      = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterWidth    = 4;
            this.splitMain.BackColor        = AppTheme.BorderLight;
            this.splitMain.Panel1MinSize    = 100;
            this.splitMain.Panel2MinSize    = 100;
            this.splitMain.Panel1.Controls.Add(this.dgvAbsence);
            this.splitMain.Panel1.BackColor = AppTheme.White;
            this.dgvAbsence.Dock            = System.Windows.Forms.DockStyle.Fill;
            UiHelper.StyleGrid(this.dgvAbsence, readOnly: true);
            this.dgvAbsence.SelectionChanged  += new System.EventHandler(this.dgvAbsence_SelectionChanged);
            this.dgvAbsence.CellFormatting    += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvAbsence_CellFormatting);

            this.splitMain.Panel2.Controls.Add(this.pnlDetail);
            this.splitMain.Panel2.BackColor = AppTheme.Surface;

            // ── DETAIL PANEL ──────────────────────────────────────────
            this.pnlDetail.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetail.BackColor = AppTheme.Surface;
            this.pnlDetail.Padding   = new System.Windows.Forms.Padding(6);
            this.pnlDetail.AutoScroll = true;
            this.pnlDetail.Controls.Add(this.grpDetail);

            this.grpDetail.Dock      = System.Windows.Forms.DockStyle.Top;
            this.grpDetail.Height    = 340;
            this.grpDetail.Text      = "Detalji izostanka";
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
                System.Windows.Forms.SizeType.Absolute, 130f));
            tblDetail.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            // fixed-height rows for single-line controls
            for (int i = 0; i < 6; i++)
                tblDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Absolute, 34f));
            // last row fixed minimum height (multiline note)
            tblDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 80f));

            DesignerLabelStyle(this.lblTypeLbl,   "Vrsta izostanka:");
            DesignerLabelStyle(this.lblTitleLbl,  "Naziv:");
            DesignerLabelStyle(this.lblStartLbl,  "Od datuma:");
            DesignerLabelStyle(this.lblEndLbl,    "Do datuma:");
            DesignerLabelStyle(this.lblDaysLbl,   "Broj dana:");
            DesignerLabelStyle(this.lblStatusLbl, "Status:");
            DesignerLabelStyle(this.lblNoteLbl,   "Napomena:");

            this.cboAbsenceType.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.cboAbsenceType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAbsenceType.Font        = AppTheme.FontBody;

            this.tbxTitle.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxTitle.Font        = AppTheme.FontBody;
            this.tbxTitle.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.dtpStartDate.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpStartDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpStartDate.Font   = AppTheme.FontBody;
            this.dtpStartDate.ValueChanged += new System.EventHandler(this.dtpDates_ValueChanged);

            this.dtpEndDate.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpEndDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpEndDate.Font   = AppTheme.FontBody;
            this.dtpEndDate.ValueChanged += new System.EventHandler(this.dtpDates_ValueChanged);

            this.nudDays.Dock    = System.Windows.Forms.DockStyle.Fill;
            this.nudDays.Minimum = 1;
            this.nudDays.Maximum = 365;
            this.nudDays.Font    = AppTheme.FontBody;

            this.cboStatus.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Font          = AppTheme.FontBody;
            this.cboStatus.Items.AddRange(new object[] {
                "Na čekanju", "Odobreno", "Odbijeno", "Otkazano" });
            this.cboStatus.SelectedIndex = 0;

            this.tbxNote.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxNote.Multiline   = true;
            this.tbxNote.ScrollBars  = System.Windows.Forms.ScrollBars.Vertical;
            this.tbxNote.Font        = AppTheme.FontBody;
            this.tbxNote.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            // Add label+control pairs to TableLayoutPanel
            tblDetail.Controls.Add(this.lblTypeLbl,     0, 0);
            tblDetail.Controls.Add(this.cboAbsenceType, 1, 0);
            tblDetail.Controls.Add(this.lblTitleLbl,    0, 1);
            tblDetail.Controls.Add(this.tbxTitle,       1, 1);
            tblDetail.Controls.Add(this.lblStartLbl,    0, 2);
            tblDetail.Controls.Add(this.dtpStartDate,   1, 2);
            tblDetail.Controls.Add(this.lblEndLbl,      0, 3);
            tblDetail.Controls.Add(this.dtpEndDate,     1, 3);
            tblDetail.Controls.Add(this.lblDaysLbl,     0, 4);
            tblDetail.Controls.Add(this.nudDays,        1, 4);
            tblDetail.Controls.Add(this.lblStatusLbl,   0, 5);
            tblDetail.Controls.Add(this.cboStatus,      1, 5);
            tblDetail.Controls.Add(this.lblNoteLbl,     0, 6);
            tblDetail.Controls.Add(this.tbxNote,        1, 6);
            this.grpDetail.Controls.Add(tblDetail);

            // ── ACTION BUTTONS ────────────────────────────────────────
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(12, 10, 12, 10);

            this.btnNew.Text      = "+ Novi";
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

            // ── frmAbsence ────────────────────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1100, 700);
            this.MinimumSize         = new System.Drawing.Size(900, 560);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlFilter);
            this.Controls.Add(this.pnlCards);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmAbsence";
            this.Text        = "Izostanci / Odsustva";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load        += new System.EventHandler(this.frmAbsence_Load);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmAbsence_FormClosing);

            this.splitMain.SplitterDistance = 100;
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvAbsence)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDays)).EndInit();
            this.pnlHeader.ResumeLayout(false);
            this.pnlCards.ResumeLayout(false);
            this.pnlFilter.ResumeLayout(false);
            this.pnlDetail.ResumeLayout(false);
            this.grpDetail.ResumeLayout(false);
            this.pnlActions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        // ── Summary card factory ──────────────────────────────────────
        private System.Windows.Forms.Panel BuildSummaryCard(
            string name, string value, string label, System.Drawing.Color accent)
        {
            var card = new System.Windows.Forms.Panel
            {
                Name = name, BackColor = AppTheme.White,
                Margin = new System.Windows.Forms.Padding(4),
                Dock   = System.Windows.Forms.DockStyle.Fill
            };
            card.Paint += (s, e) =>
            {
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

        private System.Windows.Forms.Panel        pnlHeader;
        private System.Windows.Forms.Label        lblEmployeeName;
        private System.Windows.Forms.Panel        pnlCards;
        private System.Windows.Forms.Panel        cardTotal;
        private System.Windows.Forms.Panel        cardTotalDays;
        private System.Windows.Forms.Panel        cardVacation;
        private System.Windows.Forms.Panel        cardSick;
        private System.Windows.Forms.Panel        pnlFilter;
        private System.Windows.Forms.Label        lblFilterType;
        private System.Windows.Forms.ComboBox     cboFilterType;
        private System.Windows.Forms.Label        lblFilterStatus;
        private System.Windows.Forms.ComboBox     cboFilterStatus;
        private System.Windows.Forms.Label        lblFilterYear;
        private System.Windows.Forms.ComboBox     cboFilterYear;
        private System.Windows.Forms.Button       btnFilter;
        private System.Windows.Forms.Button       btnClearFilter;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.DataGridView dgvAbsence;
        private System.Windows.Forms.Panel        pnlDetail;
        private System.Windows.Forms.GroupBox     grpDetail;
        private System.Windows.Forms.Label        lblTypeLbl;
        private System.Windows.Forms.ComboBox     cboAbsenceType;
        private System.Windows.Forms.Label        lblTitleLbl;
        private System.Windows.Forms.TextBox      tbxTitle;
        private System.Windows.Forms.Label        lblStartLbl;
        private System.Windows.Forms.DateTimePicker dtpStartDate;
        private System.Windows.Forms.Label        lblEndLbl;
        private System.Windows.Forms.DateTimePicker dtpEndDate;
        private System.Windows.Forms.Label        lblDaysLbl;
        private System.Windows.Forms.NumericUpDown nudDays;
        private System.Windows.Forms.Label        lblStatusLbl;
        private System.Windows.Forms.ComboBox     cboStatus;
        private System.Windows.Forms.Label        lblNoteLbl;
        private System.Windows.Forms.TextBox      tbxNote;
        private System.Windows.Forms.Panel        pnlActions;
        private System.Windows.Forms.Button       btnNew;
        private System.Windows.Forms.Button       btnSave;
        private System.Windows.Forms.Button       btnDelete;
}
}
