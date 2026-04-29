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
    /// Time Management form — tracks daily working hours, breaks and overtime
    /// per employee. Uses dbo.TimeManagement.
    /// </summary>
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmTimeManagement : Form
    {

        // ── State ─────────────────────────────────────────────────────
        private DataTable     _tmTable;
        private BindingSource _tmBS        = new BindingSource();
        private bool          _isNewRecord = false;
        private bool          _suppressSelection = false;
        private bool          _suppressCalc = false;
        private bool          _loaded = false;   // prevents re-entrance in time calcs

        public frmTimeManagement()
        {
            InitializeComponent();
        }

        private void frmTimeManagement_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            splitMain.Panel1MinSize = 200;
            splitMain.Panel2MinSize = 300;
            SyncEmployee();
            LoadRecords();

            if (!_loaded)
            {
                splitMain.SizeChanged += (s, ev) => UpdateSplitter();
                if (this.MdiParent is frmMain parent)
                    parent.BindingSource.CurrentChanged += (s, ev) =>
                    {
                        SyncEmployee();
                        LoadRecords();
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
            if (!(this.MdiParent is frmMain p)) return;
            if (!(p.BindingSource.Current is DataRowView row)) return;

            string fn = row["FirstName"]?.ToString() ?? "";
            string ln = row["LastName"]?.ToString()  ?? "";
            lblEmployeeName.Text = $"Evidencija radnog vremena:  {fn} {ln}".Trim();
        }

        private int? CurrentEmployeeId()
        {
            if (!(this.MdiParent is frmMain p)) return null;
            if (!(p.BindingSource.Current is DataRowView row)) return null;
            return int.TryParse(row["EmployeeId"]?.ToString(), out int id) ? (int?)id : null;
        }

        // ══════════════════════════════════════════════════════════════
        //  DATA LOADING
        // ══════════════════════════════════════════════════════════════
        private void LoadRecords()
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) return;
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                var conditions = new List<string> { "tm.EmployeeId = @EmpId" };

                // Month/Year filter
                int filterMonth = (int)nudFilterMonth.Value;
                int filterYear  = (int)nudFilterYear.Value;
                conditions.Add("MONTH(tm.WorkDate) = @Month");
                conditions.Add("YEAR(tm.WorkDate)  = @Year");

                // Work type filter
                string typeFilter = cboFilterType.SelectedItem?.ToString() ?? "Sve";
                if (typeFilter != "Sve") conditions.Add("tm.WorkType = @WorkType");

                // Status filter
                string statusFilter = cboFilterStatus.SelectedItem?.ToString() ?? "Svi";
                if (statusFilter != "Svi") conditions.Add("tm.Status = @Status");

                // Overtime filter
                string otFilter = cboFilterOvertime.SelectedItem?.ToString() ?? "Svi";
                if (otFilter == "Samo prekovremeni") conditions.Add("tm.OvertimeHours > 0");
                else if (otFilter == "Odobreni prekovremeni") conditions.Add("tm.OvertimeStatus = N'Odobreno'");
                else if (otFilter == "Na čekanju") conditions.Add("tm.OvertimeStatus = N'Na čekanju'");

                string where = string.Join(" AND ", conditions);

                string query = $@"
                    SELECT tm.TimeManagementId,
                           tm.EmployeeId,
                           tm.WorkDate,
                           tm.CheckIn,
                           tm.CheckOut,
                           tm.BreakMinutes,
                           tm.RegularHours,
                           tm.OvertimeHours,
                           tm.TotalHours,
                           tm.WorkType,
                           tm.OvertimeType,
                           tm.OvertimeStatus,
                           tm.Status,
                           tm.Notes,
                           tm.CreatedDate
                    FROM dbo.TimeManagement tm
                    WHERE {where}
                    ORDER BY tm.WorkDate DESC";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@EmpId", empId.Value);
                    cmd.Parameters.AddWithValue("@Month", filterMonth);
                    cmd.Parameters.AddWithValue("@Year",  filterYear);
                    if (typeFilter   != "Sve") cmd.Parameters.AddWithValue("@WorkType", typeFilter);
                    if (statusFilter != "Svi") cmd.Parameters.AddWithValue("@Status",   statusFilter);

                    conn.Open();
                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        _tmTable = new DataTable();
                        adapter.Fill(_tmTable);
                    }
                }

                _tmBS.DataSource     = _tmTable;
                dgvTime.DataSource   = _tmBS;

                ConfigureGridColumns();
                UpdateSummaryCards(empId.Value, filterMonth, filterYear);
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
            if (dgvTime.Columns.Count == 0) return;

            void Hide(string n) { if (dgvTime.Columns[n] != null) dgvTime.Columns[n].Visible = false; }
            void Col(string n, string h, int w)
            {
                if (dgvTime.Columns[n] == null) return;
                dgvTime.Columns[n].HeaderText = h;
                dgvTime.Columns[n].FillWeight  = w;
            }

            Hide("TimeManagementId"); Hide("EmployeeId"); Hide("Notes"); Hide("CreatedDate");

            Col("WorkDate",      "Datum",          80);
            Col("CheckIn",       "Dolazak",        70);
            Col("CheckOut",      "Odlazak",        70);
            Col("BreakMinutes",  "Pauza (min)",    70);
            Col("RegularHours",  "Redovni (h)",    75);
            Col("OvertimeHours", "Prekovremeni(h)",85);
            Col("TotalHours",    "Ukupno (h)",     75);
            Col("WorkType",      "Vrsta dana",     80);
            Col("Status",        "Status",         90);
            Col("OvertimeType",  "Tip prekovr.",   90);
            Col("OvertimeStatus","Status prekovr.",90);

            if (dgvTime.Columns["WorkDate"] != null)
                dgvTime.Columns["WorkDate"].DefaultCellStyle.Format = "dd.MM.yyyy";

            // Format time columns to HH:mm
            foreach (string col in new[] { "CheckIn", "CheckOut" })
            {
                if (dgvTime.Columns[col] != null)
                    dgvTime.Columns[col].DefaultCellStyle.Format = @"hh\:mm";
            }

            // Number formatting
            foreach (string col in new[] { "RegularHours", "OvertimeHours", "TotalHours" })
            {
                if (dgvTime.Columns[col] != null)
                    dgvTime.Columns[col].DefaultCellStyle.Format = "0.00";
            }
        }

        // ══════════════════════════════════════════════════════════════
        //  SUMMARY CARDS
        // ══════════════════════════════════════════════════════════════
        private void UpdateSummaryCards(int empId, int month, int year)
        {
            if (!(this.MdiParent is frmMain parent)) return;
            try
            {
                string q = @"
                    SELECT
                        COUNT(*)                                                   AS DaysPresent,
                        ISNULL(SUM(TotalHours),    0)                             AS TotalHours,
                        ISNULL(SUM(RegularHours),  0)                             AS RegularHours,
                        ISNULL(SUM(OvertimeHours), 0)                             AS OvertimeHours
                    FROM dbo.TimeManagement
                    WHERE EmployeeId = @EmpId
                      AND MONTH(WorkDate) = @Month
                      AND YEAR(WorkDate)  = @Year
                      AND Status NOT IN (N'Odsutan')";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(q, conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@EmpId", empId);
                    cmd.Parameters.AddWithValue("@Month", month);
                    cmd.Parameters.AddWithValue("@Year",  year);
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            SetCard(cardDays,     rdr["DaysPresent"].ToString(),            "Radnih dana");
                            SetCard(cardTotal,    $"{rdr["TotalHours"]:0.00}",              "Ukupno sati");
                            SetCard(cardRegular,  $"{rdr["RegularHours"]:0.00}",            "Redovni sati");
                            SetCard(cardOvertime, $"{rdr["OvertimeHours"]:0.00}",           "Prekovremeni");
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
        private void dgvTime_SelectionChanged(object sender, EventArgs e)
        {
            if (_suppressSelection) return;
            if (dgvTime.CurrentRow == null) return;
            var row = dgvTime.CurrentRow;

            _suppressCalc = true;
            try
            {
                if (row.Cells["WorkDate"]?.Value is DateTime wd)
                    dtpWorkDate.Value = wd;

                // CheckIn / CheckOut stored as TimeSpan in DataTable
                SetTimePicker(dtpCheckIn,  row.Cells["CheckIn"]?.Value);
                SetTimePicker(dtpCheckOut, row.Cells["CheckOut"]?.Value);

                if (row.Cells["BreakMinutes"]?.Value != null &&
                    row.Cells["BreakMinutes"].Value != DBNull.Value)
                    nudBreak.Value = Convert.ToDecimal(row.Cells["BreakMinutes"].Value);
                else
                    nudBreak.Value = 0;

                SelectCombo(cboWorkType,      row.Cells["WorkType"]?.Value?.ToString()      ?? "Radno");
                SelectCombo(cboStatus,        row.Cells["Status"]?.Value?.ToString()        ?? "Prisutan");
                SelectCombo(cboOvertimeType,  row.Cells["OvertimeType"]?.Value?.ToString()  ?? "");
                SelectCombo(cboOvertimeStatus,row.Cells["OvertimeStatus"]?.Value?.ToString() ?? "");

                tbxNotes.Text = row.Cells["Notes"]?.Value?.ToString() ?? "";

                // Show computed hours
                decimal reg = row.Cells["RegularHours"]?.Value  != null && row.Cells["RegularHours"].Value  != DBNull.Value
                    ? Convert.ToDecimal(row.Cells["RegularHours"].Value)  : 0;
                decimal ot  = row.Cells["OvertimeHours"]?.Value != null && row.Cells["OvertimeHours"].Value != DBNull.Value
                    ? Convert.ToDecimal(row.Cells["OvertimeHours"].Value) : 0;
                decimal tot = row.Cells["TotalHours"]?.Value    != null && row.Cells["TotalHours"].Value    != DBNull.Value
                    ? Convert.ToDecimal(row.Cells["TotalHours"].Value)    : 0;

                lblRegularVal.Text  = $"{reg:0.00} h";
                lblOvertimeVal.Text = $"{ot:0.00} h";
                lblTotalVal.Text    = $"{tot:0.00} h";
                lblOvertimeVal.ForeColor = ot > 0 ? AppTheme.Warning : AppTheme.TextMid;

                // Show / hide overtime group
                grpOvertime.Visible = ot > 0;
            }
            finally
            {
                _suppressCalc = false;
            }

            _isNewRecord = false;
        }

        private void SetTimePicker(DateTimePicker dtp, object val)
        {
            // SQL TIME columns come back as TimeSpan
            if (val is TimeSpan ts)
            {
                dtp.Checked = true;
                dtp.Value   = DateTime.Today.Add(ts);
            }
            else
            {
                dtp.Checked = false;
                dtp.Value   = DateTime.Today.AddHours(8);
            }
        }

        private void SelectCombo(ComboBox cbo, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
                return;
            }
            for (int i = 0; i < cbo.Items.Count; i++)
                if (cbo.Items[i].ToString() == value) { cbo.SelectedIndex = i; return; }
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        private void ClearDetail()
        {
            _suppressCalc = true;
            try
            {
                dtpWorkDate.Value   = DateTime.Today;
                dtpCheckIn.Checked  = false;
                dtpCheckIn.Value    = DateTime.Today.AddHours(8);
                dtpCheckOut.Checked = false;
                dtpCheckOut.Value   = DateTime.Today.AddHours(16);
                nudBreak.Value      = 30;
                SelectCombo(cboWorkType,      "Radno");
                SelectCombo(cboStatus,        "Prisutan");
                SelectCombo(cboOvertimeType,  "");
                SelectCombo(cboOvertimeStatus,"");
                tbxNotes.Text = "";
                lblRegularVal.Text  = "0.00 h";
                lblOvertimeVal.Text = "0.00 h";
                lblTotalVal.Text    = "0.00 h";
                lblOvertimeVal.ForeColor = AppTheme.TextMid;
                grpOvertime.Visible = false;
            }
            finally { _suppressCalc = false; }
        }

        // ══════════════════════════════════════════════════════════════
        //  HOUR CALCULATION (runs live as user changes times)
        // ══════════════════════════════════════════════════════════════
        private void RecalcHours()
        {
            if (_suppressCalc) return;
            if (!dtpCheckIn.Checked || !dtpCheckOut.Checked) return;

            TimeSpan checkin  = dtpCheckIn.Value.TimeOfDay;
            TimeSpan checkout = dtpCheckOut.Value.TimeOfDay;

            if (checkout <= checkin) { ResetHoursDisplay(); return; }

            // Use decimal arithmetic (same as ComputeHours) to avoid floating-point
            // rounding discrepancies between the live display and the saved values.
            decimal totalMins    = (decimal)(checkout - checkin).TotalMinutes - nudBreak.Value;
            if (totalMins < 0) totalMins = 0;

            decimal totalHours   = Math.Round(totalMins / 60m, 2);
            decimal regularHours = Math.Min(totalHours, 8.00m);
            decimal overtimeHours= Math.Max(0, totalHours - 8.00m);

            lblRegularVal.Text  = $"{regularHours:0.00} h";
            lblOvertimeVal.Text = $"{overtimeHours:0.00} h";
            lblTotalVal.Text    = $"{totalHours:0.00} h";
            lblOvertimeVal.ForeColor = overtimeHours > 0 ? AppTheme.Warning : AppTheme.TextMid;
            grpOvertime.Visible      = overtimeHours > 0;
        }

        private void ResetHoursDisplay()
        {
            lblRegularVal.Text  = "— h";
            lblOvertimeVal.Text = "— h";
            lblTotalVal.Text    = "— h";
            grpOvertime.Visible = false;
        }

        private (decimal total, decimal regular, decimal overtime) ComputeHours()
        {
            if (!dtpCheckIn.Checked || !dtpCheckOut.Checked) return (0, 0, 0);

            TimeSpan ci = dtpCheckIn.Value.TimeOfDay;
            TimeSpan co = dtpCheckOut.Value.TimeOfDay;
            if (co <= ci) return (0, 0, 0);

            // Pure decimal arithmetic to avoid floating-point rounding discrepancies.
            decimal totalMins = (decimal)(co - ci).TotalMinutes - nudBreak.Value;
            if (totalMins < 0) totalMins = 0;

            decimal total    = Math.Round(totalMins / 60m, 2);
            decimal regular  = Math.Min(total, 8.00m);
            decimal overtime = Math.Max(0, total - 8.00m);
            return (total, regular, overtime);
        }

        // ══════════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ══════════════════════════════════════════════════════════════
        private void btnNew_Click(object sender, EventArgs e)
        {
            _suppressSelection = true;
            dgvTime.ClearSelection();
            _suppressSelection = false;

            ClearDetail();
            _isNewRecord = true;
            dtpWorkDate.Focus();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) { ShowWarn("Odaberite zaposlenika."); return; }

            if (!(this.MdiParent is frmMain parent)) return;

            var (total, regular, overtime) = ComputeHours();

            // Overtime fields required only when overtime exists
            if (overtime > 0)
            {
                if (cboOvertimeType.SelectedIndex == 0)
                { ShowWarn("Odaberite tip prekovremenih sati."); return; }
                if (cboOvertimeStatus.SelectedIndex == 0)
                { ShowWarn("Odaberite status prekovremenih sati."); return; }
            }

            try
            {
                object NullIfEmpty(string s) =>
                    string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();
                object TimeOrNull(DateTimePicker dtp) =>
                    dtp.Checked ? (object)dtp.Value.TimeOfDay : DBNull.Value;
                object OtField(ComboBox cbo) =>
                    overtime > 0 && cbo.SelectedIndex > 0
                        ? (object)cbo.SelectedItem.ToString()
                        : DBNull.Value;

                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();

                    if (_isNewRecord || dgvTime.CurrentRow == null)
                    {
                        string sql = @"
                            INSERT INTO dbo.TimeManagement
                                (EmployeeId, WorkDate, CheckIn, CheckOut,
                                 BreakMinutes, RegularHours, OvertimeHours, TotalHours,
                                 WorkType, OvertimeType, OvertimeStatus,
                                 Status, Notes, CreatedDate)
                            VALUES
                                (@EmpId, @WorkDate, @CheckIn, @CheckOut,
                                 @Break, @Regular, @Overtime, @Total,
                                 @WorkType, @OtType, @OtStatus,
                                 @Status, @Notes, GETDATE())";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value, total, regular, overtime,
                                TimeOrNull, NullIfEmpty, OtField);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int tmId = Convert.ToInt32(
                            dgvTime.CurrentRow.Cells["TimeManagementId"].Value);
                        string sql = @"
                            UPDATE dbo.TimeManagement SET
                                WorkDate      = @WorkDate,
                                CheckIn       = @CheckIn,
                                CheckOut      = @CheckOut,
                                BreakMinutes  = @Break,
                                RegularHours  = @Regular,
                                OvertimeHours = @Overtime,
                                TotalHours    = @Total,
                                WorkType      = @WorkType,
                                OvertimeType  = @OtType,
                                OvertimeStatus= @OtStatus,
                                Status        = @Status,
                                Notes         = @Notes
                            WHERE TimeManagementId = @TmId AND EmployeeId = @EmpId";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value, total, regular, overtime,
                                TimeOrNull, NullIfEmpty, OtField);
                            cmd.Parameters.AddWithValue("@TmId", tmId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadRecords();
                _isNewRecord = false;
                ShowInfo("Zapis je uspješno snimljen.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Unique constraint violation — duplicate date
                MessageBox.Show(
                    "Zapis za odabrani datum već postoji za ovog zaposlenika.\n" +
                    "Odaberite drugi datum ili uredite postojeći zapis.",
                    "Duplikat datuma", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri snimanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildParams(SqlCommand cmd, int empId,
            decimal total, decimal regular, decimal overtime,
            Func<DateTimePicker, object> timeOrNull,
            Func<string, object> nullIfEmpty,
            Func<ComboBox, object> otField)
        {
            cmd.Parameters.AddWithValue("@EmpId",    empId);
            cmd.Parameters.AddWithValue("@WorkDate", dtpWorkDate.Value.Date);
            cmd.Parameters.AddWithValue("@CheckIn",  timeOrNull(dtpCheckIn));
            cmd.Parameters.AddWithValue("@CheckOut", timeOrNull(dtpCheckOut));
            cmd.Parameters.AddWithValue("@Break",    (int)nudBreak.Value);
            cmd.Parameters.AddWithValue("@Regular",  regular);
            cmd.Parameters.AddWithValue("@Overtime", overtime);
            cmd.Parameters.AddWithValue("@Total",    total);
            cmd.Parameters.AddWithValue("@WorkType", cboWorkType.SelectedItem?.ToString() ?? "Radno");
            cmd.Parameters.AddWithValue("@OtType",   otField(cboOvertimeType));
            cmd.Parameters.AddWithValue("@OtStatus", otField(cboOvertimeStatus));
            cmd.Parameters.AddWithValue("@Status",   cboStatus.SelectedItem?.ToString() ?? "Prisutan");
            cmd.Parameters.AddWithValue("@Notes",    nullIfEmpty(tbxNotes.Text));
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvTime.CurrentRow == null) { ShowWarn("Odaberite zapis."); return; }
            if (!(this.MdiParent is frmMain parent)) return;

            string date = dgvTime.CurrentRow.Cells["WorkDate"]?.Value is DateTime d
                ? d.ToString("dd.MM.yyyy") : "";

            if (MessageBox.Show($"Obrisati zapis za datum {date}?", "Potvrda",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int tmId = Convert.ToInt32(dgvTime.CurrentRow.Cells["TimeManagementId"].Value);
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(
                    "DELETE FROM dbo.TimeManagement WHERE TimeManagementId = @Id", conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", tmId);
                    cmd.ExecuteNonQuery();
                }
                LoadRecords();
                ClearDetail();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri brisanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnApproveOvertime_Click(object sender, EventArgs e)
            => SetOvertimeStatus("Odobreno");

        private void btnRejectOvertime_Click(object sender, EventArgs e)
            => SetOvertimeStatus("Odbijeno");

        private void SetOvertimeStatus(string status)
        {
            if (dgvTime.CurrentRow == null || _isNewRecord)
            { ShowWarn("Odaberite postojeći zapis iz liste."); return; }
            SelectCombo(cboOvertimeStatus, status);
            btnSave_Click(this, EventArgs.Empty);
        }

        private void btnFilter_Click(object sender, EventArgs e)      => LoadRecords();
        private void btnClearFilter_Click(object sender, EventArgs e)
        {
            nudFilterMonth.Value        = DateTime.Today.Month;
            nudFilterYear.Value         = DateTime.Today.Year;
            cboFilterType.SelectedIndex = 0;
            cboFilterStatus.SelectedIndex  = 0;
            cboFilterOvertime.SelectedIndex = 0;
            LoadRecords();
        }

        // ── Live recalculation events ─────────────────────────────────
        private void TimeInput_Changed(object sender, EventArgs e)     => RecalcHours();

        // ── Grid formatting ───────────────────────────────────────────
        private void dgvTime_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            var col = dgvTime.Columns[e.ColumnIndex];
            if (col == null) return;

            if (col.Name == "Status")
            {
                var (_, fore) = UiHelper.GetStatusColors(e.Value?.ToString());
                e.CellStyle.ForeColor          = fore;
                e.CellStyle.SelectionForeColor = fore;
                e.CellStyle.Font               = AppTheme.FontBold;
                e.FormattingApplied            = true;
            }
            else if (col.Name == "OvertimeStatus")
            {
                if (e.Value == null || e.Value == DBNull.Value) return;
                var (_, fore) = UiHelper.GetStatusColors(e.Value.ToString());
                e.CellStyle.ForeColor          = fore;
                e.CellStyle.SelectionForeColor = fore;
                e.CellStyle.Font               = AppTheme.FontBold;
                e.FormattingApplied            = true;
            }
            else if (col.Name == "OvertimeHours" && e.Value != null && e.Value != DBNull.Value)
            {
                decimal ot = Convert.ToDecimal(e.Value);
                if (ot > 0)
                {
                    e.CellStyle.ForeColor = AppTheme.Warning;
                    e.CellStyle.Font      = AppTheme.FontBold;
                    e.FormattingApplied   = true;
                }
            }
        }

        // ── Helpers ───────────────────────────────────────────────────
        private static void ShowWarn(string msg) =>
            MessageBox.Show(msg, "Validacija", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        private static void ShowInfo(string msg) =>
            MessageBox.Show(msg, "Uspješno",   MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void frmTimeManagement_FormClosing(object sender, FormClosingEventArgs e)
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
            this.cardDays        = BuildSummaryCard("cardDays",    "0",    "Radnih dana",  AppTheme.Primary);
            this.cardTotal       = BuildSummaryCard("cardTotal",   "0.00", "Ukupno sati",  AppTheme.Accent);
            this.cardRegular     = BuildSummaryCard("cardRegular", "0.00", "Redovni sati", AppTheme.Success);
            this.cardOvertime    = BuildSummaryCard("cardOvertime","0.00", "Prekovremeni", AppTheme.Warning);

            this.pnlFilter           = new System.Windows.Forms.Panel();
            this.lblFilterMonth      = new System.Windows.Forms.Label();
            this.nudFilterMonth      = new System.Windows.Forms.NumericUpDown();
            this.lblFilterYear       = new System.Windows.Forms.Label();
            this.nudFilterYear       = new System.Windows.Forms.NumericUpDown();
            this.lblFilterType       = new System.Windows.Forms.Label();
            this.cboFilterType       = new System.Windows.Forms.ComboBox();
            this.lblFilterStatus     = new System.Windows.Forms.Label();
            this.cboFilterStatus     = new System.Windows.Forms.ComboBox();
            this.lblFilterOvertime   = new System.Windows.Forms.Label();
            this.cboFilterOvertime   = new System.Windows.Forms.ComboBox();
            this.btnFilter           = new System.Windows.Forms.Button();
            this.btnClearFilter      = new System.Windows.Forms.Button();

            this.splitMain       = new System.Windows.Forms.SplitContainer();
            this.dgvTime         = new System.Windows.Forms.DataGridView();
            this.pnlDetail       = new System.Windows.Forms.Panel();
            this.grpEntry        = new System.Windows.Forms.GroupBox();
            this.lblWorkDate     = new System.Windows.Forms.Label();
            this.dtpWorkDate     = new System.Windows.Forms.DateTimePicker();
            this.lblCheckIn      = new System.Windows.Forms.Label();
            this.dtpCheckIn      = new System.Windows.Forms.DateTimePicker();
            this.lblCheckOut     = new System.Windows.Forms.Label();
            this.dtpCheckOut     = new System.Windows.Forms.DateTimePicker();
            this.lblBreak        = new System.Windows.Forms.Label();
            this.nudBreak        = new System.Windows.Forms.NumericUpDown();
            this.lblWorkType     = new System.Windows.Forms.Label();
            this.cboWorkType     = new System.Windows.Forms.ComboBox();
            this.lblStatus       = new System.Windows.Forms.Label();
            this.cboStatus       = new System.Windows.Forms.ComboBox();
            this.lblNotesLbl     = new System.Windows.Forms.Label();
            this.tbxNotes        = new System.Windows.Forms.TextBox();
            this.grpHours        = new System.Windows.Forms.GroupBox();
            this.lblRegularLbl   = new System.Windows.Forms.Label();
            this.lblRegularVal   = new System.Windows.Forms.Label();
            this.lblOvertimeLbl  = new System.Windows.Forms.Label();
            this.lblOvertimeVal  = new System.Windows.Forms.Label();
            this.lblTotalLbl     = new System.Windows.Forms.Label();
            this.lblTotalVal     = new System.Windows.Forms.Label();
            this.grpOvertime         = new System.Windows.Forms.GroupBox();
            this.lblOtTypeLbl        = new System.Windows.Forms.Label();
            this.cboOvertimeType     = new System.Windows.Forms.ComboBox();
            this.lblOtStatusLbl      = new System.Windows.Forms.Label();
            this.cboOvertimeStatus   = new System.Windows.Forms.ComboBox();
            this.btnApproveOvertime  = new System.Windows.Forms.Button();
            this.btnRejectOvertime   = new System.Windows.Forms.Button();
            this.pnlActions      = new System.Windows.Forms.Panel();
            this.btnNew          = new System.Windows.Forms.Button();
            this.btnSave         = new System.Windows.Forms.Button();
            this.btnDelete       = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTime)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudFilterMonth)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudFilterYear)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBreak)).BeginInit();
            this.pnlHeader.SuspendLayout();
            this.pnlCards.SuspendLayout();
            this.pnlFilter.SuspendLayout();
            this.pnlDetail.SuspendLayout();
            this.grpEntry.SuspendLayout();
            this.grpHours.SuspendLayout();
            this.grpOvertime.SuspendLayout();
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
            this.lblEmployeeName.Text      = "Evidencija radnog vremena";

            // ── SUMMARY CARDS ─────────────────────────────────────────
            this.pnlCards.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlCards.Height    = 80;
            this.pnlCards.BackColor = AppTheme.Surface;
            this.pnlCards.Padding   = new System.Windows.Forms.Padding(10, 6, 10, 6);
            this.pnlCards.AutoScroll = true;
            this.pnlCards.MinimumSize = new System.Drawing.Size(480, 80);
            var tblCards = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 4, RowCount = 1,
                BackColor = System.Drawing.Color.Transparent
            };
            for (int i = 0; i < 4; i++)
                tblCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                    System.Windows.Forms.SizeType.Percent, 25f));
            tblCards.Controls.Add(this.cardDays,     0, 0);
            tblCards.Controls.Add(this.cardTotal,    1, 0);
            tblCards.Controls.Add(this.cardRegular,  2, 0);
            tblCards.Controls.Add(this.cardOvertime, 3, 0);
            this.pnlCards.Controls.Add(tblCards);

            // ── FILTER BAR (FlowLayoutPanel) ──────────────────────────
            this.pnlFilter.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlFilter.Height    = 44;
            this.pnlFilter.BackColor = AppTheme.White;

            var flowFilter = new System.Windows.Forms.FlowLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new System.Windows.Forms.Padding(8, 8, 4, 4)
            };

            DesignerFilterLabel(this.lblFilterMonth, "Mjesec:");
            this.nudFilterMonth.Width   = 50;
            this.nudFilterMonth.Minimum = 1; this.nudFilterMonth.Maximum = 12;
            this.nudFilterMonth.Value   = System.DateTime.Today.Month;
            this.nudFilterMonth.Font    = AppTheme.FontBody;
            this.nudFilterMonth.Margin  = new System.Windows.Forms.Padding(0, 4, 10, 0);

            DesignerFilterLabel(this.lblFilterYear, "Godina:");
            this.nudFilterYear.Width   = 65;
            this.nudFilterYear.Minimum = 2000; this.nudFilterYear.Maximum = 2100;
            this.nudFilterYear.Value   = System.DateTime.Today.Year;
            this.nudFilterYear.Font    = AppTheme.FontBody;
            this.nudFilterYear.Margin  = new System.Windows.Forms.Padding(0, 4, 10, 0);

            DesignerFilterLabel(this.lblFilterType, "Vrsta:");
            this.cboFilterType.Width = 100;
            this.cboFilterType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterType.Font = AppTheme.FontBody;
            this.cboFilterType.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboFilterType.Items.AddRange(new object[] {
                "Sve", "Radno", "Vikend", "Praznik", "Slobodan dan" });
            this.cboFilterType.SelectedIndex = 0;

            DesignerFilterLabel(this.lblFilterStatus, "Status:");
            this.cboFilterStatus.Width = 130;
            this.cboFilterStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterStatus.Font = AppTheme.FontBody;
            this.cboFilterStatus.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboFilterStatus.Items.AddRange(new object[] {
                "Svi", "Prisutan", "Odsutan", "Rad od kuće", "Poslovno putovanje", "Prekovremeni" });
            this.cboFilterStatus.SelectedIndex = 0;

            DesignerFilterLabel(this.lblFilterOvertime, "Prekovr.:");
            this.cboFilterOvertime.Width = 145;
            this.cboFilterOvertime.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterOvertime.Font = AppTheme.FontBody;
            this.cboFilterOvertime.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboFilterOvertime.Items.AddRange(new object[] {
                "Svi", "Samo prekovremeni", "Odobreni prekovremeni", "Na čekanju" });
            this.cboFilterOvertime.SelectedIndex = 0;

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
                this.lblFilterMonth, this.nudFilterMonth,
                this.lblFilterYear,  this.nudFilterYear,
                this.lblFilterType,  this.cboFilterType,
                this.lblFilterStatus, this.cboFilterStatus,
                this.lblFilterOvertime, this.cboFilterOvertime,
                this.btnFilter, this.btnClearFilter });
            this.pnlFilter.Controls.Add(flowFilter);

            // ── SPLIT CONTAINER ───────────────────────────────────────
            this.splitMain.Dock             = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Orientation      = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterWidth    = 4;
            this.splitMain.BackColor        = AppTheme.BorderLight;
            this.splitMain.Panel1MinSize    = 100;
            this.splitMain.Panel2MinSize    = 100;

            this.splitMain.Panel1.Controls.Add(this.dgvTime);
            this.splitMain.Panel1.BackColor = AppTheme.White;
            this.dgvTime.Dock = System.Windows.Forms.DockStyle.Fill;
            UiHelper.StyleGrid(this.dgvTime, readOnly: true);
            this.dgvTime.SelectionChanged  += new System.EventHandler(this.dgvTime_SelectionChanged);
            this.dgvTime.CellFormatting    += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvTime_CellFormatting);

            this.splitMain.Panel2.Controls.Add(this.pnlDetail);
            this.splitMain.Panel2.BackColor = AppTheme.Surface;

            // ── DETAIL PANEL ──────────────────────────────────────────
            this.pnlDetail.Dock       = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetail.BackColor  = AppTheme.Surface;
            this.pnlDetail.AutoScroll = true;
            this.pnlDetail.Padding    = new System.Windows.Forms.Padding(6);

            // The right panel uses a vertical TableLayoutPanel with 3 rows:
            // Row 0: grpEntry, Row 1: grpHours, Row 2: grpOvertime
            var tblRight = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = System.Drawing.Color.Transparent,
                Height = 590
            };
            tblRight.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 300f)); // entry fields
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 120f)); // hours
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 170f)); // overtime

            // ── GROUP: Entry ──────────────────────────────────────────
            this.grpEntry.Text      = "Unos / Uređivanje zapisa";
            this.grpEntry.Font      = AppTheme.FontBold;
            this.grpEntry.BackColor = AppTheme.White;
            this.grpEntry.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpEntry.Margin    = new System.Windows.Forms.Padding(0, 0, 0, 4);

            var tblEntry = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 2,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 130f));
            tblEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            for (int i = 0; i < 6; i++)
                tblEntry.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Absolute, 34f));
            tblEntry.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 100f)); // notes

            DesignerLabelStyle(this.lblWorkDate, "Datum rada:");
            DesignerLabelStyle(this.lblCheckIn,  "Dolazak:");
            DesignerLabelStyle(this.lblCheckOut, "Odlazak:");
            DesignerLabelStyle(this.lblBreak,    "Pauza (min):");
            DesignerLabelStyle(this.lblWorkType, "Vrsta dana:");
            DesignerLabelStyle(this.lblStatus,   "Status prisustva:");
            DesignerLabelStyle(this.lblNotesLbl, "Napomena:");

            this.dtpWorkDate.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpWorkDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpWorkDate.Font   = AppTheme.FontBody;

            this.dtpCheckIn.Dock         = System.Windows.Forms.DockStyle.Fill;
            this.dtpCheckIn.Format       = System.Windows.Forms.DateTimePickerFormat.Time;
            this.dtpCheckIn.ShowUpDown   = true;
            this.dtpCheckIn.ShowCheckBox = true;
            this.dtpCheckIn.Checked      = false;
            this.dtpCheckIn.Font         = AppTheme.FontBody;
            this.dtpCheckIn.ValueChanged += new System.EventHandler(this.TimeInput_Changed);

            this.dtpCheckOut.Dock         = System.Windows.Forms.DockStyle.Fill;
            this.dtpCheckOut.Format       = System.Windows.Forms.DateTimePickerFormat.Time;
            this.dtpCheckOut.ShowUpDown   = true;
            this.dtpCheckOut.ShowCheckBox = true;
            this.dtpCheckOut.Checked      = false;
            this.dtpCheckOut.Font         = AppTheme.FontBody;
            this.dtpCheckOut.ValueChanged += new System.EventHandler(this.TimeInput_Changed);

            this.nudBreak.Dock    = System.Windows.Forms.DockStyle.Fill;
            this.nudBreak.Minimum = 0; this.nudBreak.Maximum = 480;
            this.nudBreak.Value   = 30; this.nudBreak.Font = AppTheme.FontBody;
            this.nudBreak.ValueChanged += new System.EventHandler(this.TimeInput_Changed);

            this.cboWorkType.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboWorkType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboWorkType.Font          = AppTheme.FontBody;
            this.cboWorkType.Items.AddRange(new object[] {
                "Radno", "Vikend", "Praznik", "Slobodan dan" });
            this.cboWorkType.SelectedIndex = 0;

            this.cboStatus.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Font          = AppTheme.FontBody;
            this.cboStatus.Items.AddRange(new object[] {
                "Prisutan", "Odsutan", "Rad od kuće", "Poslovno putovanje", "Prekovremeni" });
            this.cboStatus.SelectedIndex = 0;

            this.tbxNotes.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxNotes.Multiline   = true;
            this.tbxNotes.Font        = AppTheme.FontBody;
            this.tbxNotes.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            tblEntry.Controls.Add(this.lblWorkDate,  0, 0); tblEntry.Controls.Add(this.dtpWorkDate, 1, 0);
            tblEntry.Controls.Add(this.lblCheckIn,   0, 1); tblEntry.Controls.Add(this.dtpCheckIn,  1, 1);
            tblEntry.Controls.Add(this.lblCheckOut,  0, 2); tblEntry.Controls.Add(this.dtpCheckOut, 1, 2);
            tblEntry.Controls.Add(this.lblBreak,     0, 3); tblEntry.Controls.Add(this.nudBreak,    1, 3);
            tblEntry.Controls.Add(this.lblWorkType,  0, 4); tblEntry.Controls.Add(this.cboWorkType, 1, 4);
            tblEntry.Controls.Add(this.lblStatus,    0, 5); tblEntry.Controls.Add(this.cboStatus,   1, 5);
            tblEntry.Controls.Add(this.lblNotesLbl,  0, 6); tblEntry.Controls.Add(this.tbxNotes,    1, 6);
            this.grpEntry.Controls.Add(tblEntry);

            // ── GROUP: Hours Summary ──────────────────────────────────
            this.grpHours.Text      = "Obračun sati";
            this.grpHours.Font      = AppTheme.FontBold;
            this.grpHours.BackColor = AppTheme.PrimaryLight;
            this.grpHours.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpHours.Margin    = new System.Windows.Forms.Padding(0, 0, 0, 4);

            var tblHours = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 2, RowCount = 3,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblHours.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 50f));
            tblHours.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 50f));
            for (int i = 0; i < 3; i++)
                tblHours.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Percent, 33.33f));

            DesignerHourLabel(this.lblRegularLbl,  "Redovni sati:",  true);
            DesignerHourLabel(this.lblOvertimeLbl, "Prekovremeni:",  true);
            DesignerHourLabel(this.lblTotalLbl,    "Ukupno:",        true);

            this.lblRegularVal.Text      = "0.00 h"; this.lblRegularVal.AutoSize  = false;
            this.lblRegularVal.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblRegularVal.Font      = AppTheme.FontBold;
            this.lblRegularVal.ForeColor = AppTheme.Success;
            this.lblRegularVal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.lblOvertimeVal.Text      = "0.00 h"; this.lblOvertimeVal.AutoSize  = false;
            this.lblOvertimeVal.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblOvertimeVal.Font      = AppTheme.FontBold;
            this.lblOvertimeVal.ForeColor = AppTheme.TextMid;
            this.lblOvertimeVal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.lblTotalVal.Text      = "0.00 h"; this.lblTotalVal.AutoSize  = false;
            this.lblTotalVal.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblTotalVal.Font      = AppTheme.FontH3;
            this.lblTotalVal.ForeColor = AppTheme.Primary;
            this.lblTotalVal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            tblHours.Controls.Add(this.lblRegularLbl,  0, 0); tblHours.Controls.Add(this.lblRegularVal,  1, 0);
            tblHours.Controls.Add(this.lblOvertimeLbl, 0, 1); tblHours.Controls.Add(this.lblOvertimeVal, 1, 1);
            tblHours.Controls.Add(this.lblTotalLbl,    0, 2); tblHours.Controls.Add(this.lblTotalVal,    1, 2);
            this.grpHours.Controls.Add(tblHours);

            // ── GROUP: Overtime ───────────────────────────────────────
            this.grpOvertime.Text      = "⏱ Prekovremeni rad";
            this.grpOvertime.Font      = AppTheme.FontBold;
            this.grpOvertime.BackColor = AppTheme.WarningLight;
            this.grpOvertime.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpOvertime.Visible   = false;
            this.grpOvertime.Margin    = new System.Windows.Forms.Padding(0);

            var tblOt = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 2, RowCount = 3,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblOt.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 130f));
            tblOt.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblOt.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 34f));
            tblOt.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 34f));
            tblOt.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 100f));

            DesignerLabelStyle(this.lblOtTypeLbl,   "Vrsta prekovr.:");
            DesignerLabelStyle(this.lblOtStatusLbl, "Status odobrenja:");

            this.cboOvertimeType.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboOvertimeType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboOvertimeType.Font          = AppTheme.FontBody;
            this.cboOvertimeType.Items.AddRange(new object[] {
                "— Odaberi —", "Plaćeni prekovremeni", "Slobodni dani", "Kompenzacija" });
            this.cboOvertimeType.SelectedIndex = 0;

            this.cboOvertimeStatus.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboOvertimeStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboOvertimeStatus.Font          = AppTheme.FontBody;
            this.cboOvertimeStatus.Items.AddRange(new object[] {
                "— Odaberi —", "Na čekanju", "Odobreno", "Odbijeno", "Iskorišteno" });
            this.cboOvertimeStatus.SelectedIndex = 0;

            // Approval buttons in a FlowPanel
            var flowOtBtns = new System.Windows.Forms.FlowLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                Padding = new System.Windows.Forms.Padding(0, 4, 0, 0)
            };

            this.btnApproveOvertime.Text      = "✓ Odobri";
            this.btnApproveOvertime.Size      = new System.Drawing.Size(100, 30);
            this.btnApproveOvertime.BackColor = AppTheme.Success;
            this.btnApproveOvertime.ForeColor = AppTheme.White;
            this.btnApproveOvertime.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnApproveOvertime.Font      = AppTheme.FontBold;
            this.btnApproveOvertime.FlatAppearance.BorderSize = 0;
            this.btnApproveOvertime.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnApproveOvertime.Margin    = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnApproveOvertime.Click    += new System.EventHandler(this.btnApproveOvertime_Click);

            this.btnRejectOvertime.Text      = "✗ Odbij";
            this.btnRejectOvertime.Size      = new System.Drawing.Size(100, 30);
            this.btnRejectOvertime.BackColor = AppTheme.Danger;
            this.btnRejectOvertime.ForeColor = AppTheme.White;
            this.btnRejectOvertime.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRejectOvertime.Font      = AppTheme.FontBold;
            this.btnRejectOvertime.FlatAppearance.BorderSize = 0;
            this.btnRejectOvertime.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnRejectOvertime.Click    += new System.EventHandler(this.btnRejectOvertime_Click);

            flowOtBtns.Controls.Add(this.btnApproveOvertime);
            flowOtBtns.Controls.Add(this.btnRejectOvertime);

            tblOt.Controls.Add(this.lblOtTypeLbl,      0, 0); tblOt.Controls.Add(this.cboOvertimeType,   1, 0);
            tblOt.Controls.Add(this.lblOtStatusLbl,    0, 1); tblOt.Controls.Add(this.cboOvertimeStatus, 1, 1);
            tblOt.SetColumnSpan(flowOtBtns, 2);
            tblOt.Controls.Add(flowOtBtns, 0, 2);
            this.grpOvertime.Controls.Add(tblOt);

            tblRight.Controls.Add(this.grpEntry,    0, 0);
            tblRight.Controls.Add(this.grpHours,    0, 1);
            tblRight.Controls.Add(this.grpOvertime, 0, 2);
            this.pnlDetail.Controls.Add(tblRight);

            // ── ACTION BUTTONS ────────────────────────────────────────
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(12, 10, 12, 10);

            this.btnNew.Text      = "+ Novi unos";
            this.btnNew.Location  = new System.Drawing.Point(12, 10);
            this.btnNew.Size      = new System.Drawing.Size(100, 32);
            this.btnNew.BackColor = AppTheme.Primary;
            this.btnNew.ForeColor = AppTheme.White;
            this.btnNew.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNew.Font      = AppTheme.FontBold;
            this.btnNew.FlatAppearance.BorderSize = 0;
            this.btnNew.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnNew.Click    += new System.EventHandler(this.btnNew_Click);

            this.btnSave.Text      = "💾 Spremi";
            this.btnSave.Location  = new System.Drawing.Point(122, 10);
            this.btnSave.Size      = new System.Drawing.Size(100, 32);
            this.btnSave.BackColor = AppTheme.Success;
            this.btnSave.ForeColor = AppTheme.White;
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Font      = AppTheme.FontBold;
            this.btnSave.FlatAppearance.BorderSize = 0;
            this.btnSave.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnSave.Click    += new System.EventHandler(this.btnSave_Click);

            this.btnDelete.Text      = "🗑 Obriši";
            this.btnDelete.Location  = new System.Drawing.Point(234, 10);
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

            // ── frmTimeManagement ─────────────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1200, 700);
            this.MinimumSize         = new System.Drawing.Size(960, 560);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlFilter);
            this.Controls.Add(this.pnlCards);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmTimeManagement";
            this.Text        = "Evidencija radnog vremena";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load        += new System.EventHandler(this.frmTimeManagement_Load);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmTimeManagement_FormClosing);

            this.splitMain.SplitterDistance = 100;
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvTime)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudFilterMonth)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudFilterYear)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBreak)).EndInit();
            this.pnlHeader.ResumeLayout(false);
            this.pnlCards.ResumeLayout(false);
            this.pnlFilter.ResumeLayout(false);
            this.pnlDetail.ResumeLayout(false);
            this.grpEntry.ResumeLayout(false);
            this.grpHours.ResumeLayout(false);
            this.grpOvertime.ResumeLayout(false);
            this.pnlActions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel BuildSummaryCard(
            string name, string value, string label, System.Drawing.Color accent)
        {
            var card = new System.Windows.Forms.Panel {
                Name = name, BackColor = AppTheme.White,
                Margin = new System.Windows.Forms.Padding(4),
                Dock   = System.Windows.Forms.DockStyle.Fill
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

        private static void DesignerHourLabel(System.Windows.Forms.Label l, string text, bool isKey)
        {
            l.Text      = text;
            l.AutoSize  = false;
            l.Dock      = System.Windows.Forms.DockStyle.Fill;
            l.Font      = isKey ? AppTheme.FontLabel : AppTheme.FontBold;
            l.ForeColor = isKey ? AppTheme.TextMid   : AppTheme.TextDark;
            l.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        }

        private System.Windows.Forms.Panel            pnlHeader;
        private System.Windows.Forms.Label            lblEmployeeName;
        private System.Windows.Forms.Panel            pnlCards;
        private System.Windows.Forms.Panel            cardDays;
        private System.Windows.Forms.Panel            cardTotal;
        private System.Windows.Forms.Panel            cardRegular;
        private System.Windows.Forms.Panel            cardOvertime;
        private System.Windows.Forms.Panel            pnlFilter;
        private System.Windows.Forms.Label            lblFilterMonth;
        private System.Windows.Forms.NumericUpDown    nudFilterMonth;
        private System.Windows.Forms.Label            lblFilterYear;
        private System.Windows.Forms.NumericUpDown    nudFilterYear;
        private System.Windows.Forms.Label            lblFilterType;
        private System.Windows.Forms.ComboBox         cboFilterType;
        private System.Windows.Forms.Label            lblFilterStatus;
        private System.Windows.Forms.ComboBox         cboFilterStatus;
        private System.Windows.Forms.Label            lblFilterOvertime;
        private System.Windows.Forms.ComboBox         cboFilterOvertime;
        private System.Windows.Forms.Button           btnFilter;
        private System.Windows.Forms.Button           btnClearFilter;
        private System.Windows.Forms.SplitContainer   splitMain;
        private System.Windows.Forms.DataGridView     dgvTime;
        private System.Windows.Forms.Panel            pnlDetail;
        private System.Windows.Forms.GroupBox         grpEntry;
        private System.Windows.Forms.Label            lblWorkDate;
        private System.Windows.Forms.DateTimePicker   dtpWorkDate;
        private System.Windows.Forms.Label            lblCheckIn;
        private System.Windows.Forms.DateTimePicker   dtpCheckIn;
        private System.Windows.Forms.Label            lblCheckOut;
        private System.Windows.Forms.DateTimePicker   dtpCheckOut;
        private System.Windows.Forms.Label            lblBreak;
        private System.Windows.Forms.NumericUpDown    nudBreak;
        private System.Windows.Forms.Label            lblWorkType;
        private System.Windows.Forms.ComboBox         cboWorkType;
        private System.Windows.Forms.Label            lblStatus;
        private System.Windows.Forms.ComboBox         cboStatus;
        private System.Windows.Forms.Label            lblNotesLbl;
        private System.Windows.Forms.TextBox          tbxNotes;
        private System.Windows.Forms.GroupBox         grpHours;
        private System.Windows.Forms.Label            lblRegularLbl;
        private System.Windows.Forms.Label            lblRegularVal;
        private System.Windows.Forms.Label            lblOvertimeLbl;
        private System.Windows.Forms.Label            lblOvertimeVal;
        private System.Windows.Forms.Label            lblTotalLbl;
        private System.Windows.Forms.Label            lblTotalVal;
        private System.Windows.Forms.GroupBox         grpOvertime;
        private System.Windows.Forms.Label            lblOtTypeLbl;
        private System.Windows.Forms.ComboBox         cboOvertimeType;
        private System.Windows.Forms.Label            lblOtStatusLbl;
        private System.Windows.Forms.ComboBox         cboOvertimeStatus;
        private System.Windows.Forms.Button           btnApproveOvertime;
        private System.Windows.Forms.Button           btnRejectOvertime;
        private System.Windows.Forms.Panel            pnlActions;
        private System.Windows.Forms.Button           btnNew;
        private System.Windows.Forms.Button           btnSave;
        private System.Windows.Forms.Button           btnDelete;
}
}
