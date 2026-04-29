using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HRM
{
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmSalary : Form
    {
        // ── State ─────────────────────────────────────────────────────
        private DataTable     _salaryTable;
        private BindingSource _salaryBS     = new BindingSource();
        private bool          _isNewRecord  = false;
        private bool          _suppressSelection = false;
        private bool          _suppressCalc = false;
        private bool          _loaded       = false;

        public frmSalary() { InitializeComponent(); }

        // ══════════════════════════════════════════════════════════════
        //  LOAD
        // ══════════════════════════════════════════════════════════════
        private void frmSalary_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            splitMain.Panel1MinSize = 200;
            splitMain.Panel2MinSize = 360;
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
            if (splitMain.Width <= 570) return;
            int target = (int)(splitMain.Width * 0.58);
            splitMain.SplitterDistance = Math.Max(200, Math.Min(target, splitMain.Width - 364));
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
            lblEmployeeName.Text = $"Plate zaposlenika:  {fn} {ln}".Trim();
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
        private void LoadRecords()
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) return;
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                int filterYear = (int)nudFilterYear.Value;
                string statusFilter = cboFilterStatus.SelectedItem?.ToString() ?? "Svi";

                var conditions = new List<string> { "s.EmployeeId = @EmpId" };
                if (filterYear != 0)       conditions.Add("s.PeriodYear = @Year");
                if (statusFilter != "Svi") conditions.Add("s.Status = @Status");

                string where = string.Join(" AND ", conditions);
                string query = $@"
                    SELECT s.SalaryId, s.EmployeeId,
                           s.PeriodMonth, s.PeriodYear,
                           s.GrossSalary, s.MealAllowance, s.TransportAllowance,
                           s.Bonus, s.OtherAdditions,
                           s.PensionContribution, s.HealthContribution,
                           s.UnemploymentContribution, s.IncomeTax, s.Deductions,
                           s.NetSalary,
                           s.PaymentDate, s.PaymentMethod, s.Status, s.Notes,
                           s.CreatedDate, s.ModifiedDate
                    FROM dbo.Salary s
                    WHERE {where}
                    ORDER BY s.PeriodYear DESC, s.PeriodMonth DESC";

                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@EmpId", empId.Value);
                    if (filterYear != 0)       cmd.Parameters.AddWithValue("@Year",   filterYear);
                    if (statusFilter != "Svi") cmd.Parameters.AddWithValue("@Status", statusFilter);
                    conn.Open();
                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        _salaryTable = new DataTable();
                        adapter.Fill(_salaryTable);
                    }
                }

                _salaryBS.DataSource = _salaryTable;
                dgvSalary.DataSource = _salaryBS;
                ConfigureGridColumns();
                UpdateSummaryCards(empId.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri učitavanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureGridColumns()
        {
            if (dgvSalary.Columns.Count == 0) return;
            void Hide(string n) { if (dgvSalary.Columns[n] != null) dgvSalary.Columns[n].Visible = false; }
            void Col(string n, string h, int w)
            {
                if (dgvSalary.Columns[n] == null) return;
                dgvSalary.Columns[n].HeaderText = h;
                dgvSalary.Columns[n].FillWeight  = w;
            }
            void Fmt(string n, string f)
            {
                if (dgvSalary.Columns[n] == null) return;
                dgvSalary.Columns[n].DefaultCellStyle.Format = f;
                dgvSalary.Columns[n].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            Hide("SalaryId"); Hide("EmployeeId"); Hide("Notes");
            Hide("MealAllowance"); Hide("TransportAllowance"); Hide("Bonus"); Hide("OtherAdditions");
            Hide("PensionContribution"); Hide("HealthContribution"); Hide("UnemploymentContribution");
            Hide("IncomeTax"); Hide("Deductions"); Hide("CreatedDate"); Hide("ModifiedDate");

            Col("PeriodMonth",   "Mj.",        40);
            Col("PeriodYear",    "Godina",      60);
            Col("GrossSalary",   "Bruto",       90);
            Col("NetSalary",     "Neto",        90);
            Col("PaymentDate",   "Datum uplate",100);
            Col("PaymentMethod", "Metoda",      100);
            Col("Status",        "Status",      90);

            Fmt("GrossSalary", "N2");
            Fmt("NetSalary",   "N2");
            if (dgvSalary.Columns["PaymentDate"] != null)
                dgvSalary.Columns["PaymentDate"].DefaultCellStyle.Format = "dd.MM.yyyy";

            // Unsubscribe before subscribing to prevent handler accumulation
            // on repeated calls to LoadRecords() → ConfigureGridColumns().
            dgvSalary.CellFormatting -= dgvSalary_CellFormatting;
            dgvSalary.CellFormatting += dgvSalary_CellFormatting;
        }

        private void dgvSalary_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var col = dgvSalary.Columns[e.ColumnIndex];
            if (col?.Name == "Status" && e.Value != null)
            {
                var (_, fore) = UiHelper.GetStatusColors(e.Value.ToString());
                e.CellStyle.ForeColor          = fore;
                e.CellStyle.SelectionForeColor = fore;
                e.CellStyle.Font               = AppTheme.FontBold;
                e.FormattingApplied            = true;
            }
        }

        private void UpdateSummaryCards(int empId)
        {
            if (!(this.MdiParent is frmMain parent)) return;
            int year = (int)nudFilterYear.Value;
            string yearCond = year != 0 ? "AND PeriodYear = @Year" : "";
            string q = $@"
                SELECT
                    COUNT(*) AS Total,
                    COALESCE(SUM(GrossSalary), 0) AS TotalGross,
                    COALESCE(SUM(NetSalary),   0) AS TotalNet,
                    COALESCE(SUM(CASE WHEN Status = N'Isplaćeno' THEN NetSalary ELSE 0 END), 0) AS TotalPaid
                FROM dbo.Salary
                WHERE EmployeeId = @EmpId {yearCond}";
            try
            {
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand(q, conn))
                {
                    cmd.Parameters.AddWithValue("@EmpId", empId);
                    if (year != 0) cmd.Parameters.AddWithValue("@Year", year);
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                        if (rdr.Read())
                        {
                            SetCard(cardTotal,      rdr["Total"].ToString(),                    "Ukupno zapisa");
                            SetCard(cardTotalGross,  $"{rdr["TotalGross"]:N2} KM",              "Ukupno bruto");
                            SetCard(cardTotalNet,    $"{rdr["TotalNet"]:N2} KM",                "Ukupno neto");
                            SetCard(cardTotalPaid,   $"{rdr["TotalPaid"]:N2} KM",               "Isplaćeno");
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
            if (card.Controls["valLabel"] is Label vl) vl.Text = val;
            if (card.Controls["lblLabel"] is Label ll) ll.Text = lbl;
        }

        // ══════════════════════════════════════════════════════════════
        //  SELECTION
        // ══════════════════════════════════════════════════════════════
        private void dgvSalary_SelectionChanged(object sender, EventArgs e)
        {
            if (_suppressSelection) return;
            if (dgvSalary.CurrentRow == null) return;
            var row = dgvSalary.CurrentRow;

            try
            {
                _suppressCalc = true;

                nudMonth.Value = Clamp(Convert.ToDecimal(row.Cells["PeriodMonth"].Value), nudMonth.Minimum, nudMonth.Maximum);
                nudYear.Value  = Clamp(Convert.ToDecimal(row.Cells["PeriodYear"].Value),  nudYear.Minimum,  nudYear.Maximum);

                SetNud(nudGross,        row.Cells["GrossSalary"].Value);
                SetNud(nudMeal,         row.Cells["MealAllowance"].Value);
                SetNud(nudTransport,    row.Cells["TransportAllowance"].Value);
                SetNud(nudBonus,        row.Cells["Bonus"].Value);
                SetNud(nudOther,        row.Cells["OtherAdditions"].Value);
                SetNud(nudPension,      row.Cells["PensionContribution"].Value);
                SetNud(nudHealth,       row.Cells["HealthContribution"].Value);
                SetNud(nudUnemployment, row.Cells["UnemploymentContribution"].Value);
                SetNud(nudIncomeTax,    row.Cells["IncomeTax"].Value);
                SetNud(nudDeductions,   row.Cells["Deductions"].Value);
                SetNud(nudNet,          row.Cells["NetSalary"].Value);

                if (row.Cells["PaymentDate"].Value is DateTime pd)
                { dtpPaymentDate.Checked = true;  dtpPaymentDate.Value = pd; }
                else
                { dtpPaymentDate.Checked = false; }

                SelectCombo(cboPaymentMethod, row.Cells["PaymentMethod"]?.Value?.ToString() ?? "Bankovni transfer");
                SelectCombo(cboStatus,        row.Cells["Status"]?.Value?.ToString()        ?? "Na čekanju");

                tbxNotes.Text = row.Cells["Notes"]?.Value?.ToString() ?? "";

                _isNewRecord = false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"dgvSalary_SelectionChanged error: {ex.Message}");
            }
            finally { _suppressCalc = false; }
        }

        private void SetNud(NumericUpDown nud, object val)
        {
            if (val == null || val == DBNull.Value) { nud.Value = 0; return; }
            decimal v = Convert.ToDecimal(val);
            nud.Value = Clamp(v, nud.Minimum, nud.Maximum);
        }

        private static decimal Clamp(decimal v, decimal min, decimal max)
            => v < min ? min : v > max ? max : v;

        private void SelectCombo(ComboBox cbo, string value)
        {
            for (int i = 0; i < cbo.Items.Count; i++)
                if (cbo.Items[i].ToString() == value) { cbo.SelectedIndex = i; return; }
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        // ══════════════════════════════════════════════════════════════
        //  AUTO CALCULATION
        // ══════════════════════════════════════════════════════════════
        private void RecalcFromGross(object sender, EventArgs e)
        {
            if (_suppressCalc) return;
            _suppressCalc = true;
            try
            {
                decimal gross = nudGross.Value;
                // Federacija BiH contribution rates
                nudPension.Value      = Math.Round(gross * 0.17m,  2);
                nudHealth.Value       = Math.Round(gross * 0.125m, 2);
                nudUnemployment.Value = Math.Round(gross * 0.015m, 2);
                RecalcNet();
            }
            finally { _suppressCalc = false; }
        }

        private void RecalcNet(object s = null, EventArgs e = null)
        {
            if (_suppressCalc) return;
            decimal gross       = nudGross.Value;
            decimal pension     = nudPension.Value;
            decimal health      = nudHealth.Value;
            decimal unemploy    = nudUnemployment.Value;
            decimal tax         = nudIncomeTax.Value;
            decimal deductions  = nudDeductions.Value;
            decimal net         = gross - pension - health - unemploy - tax - deductions;
            _suppressCalc = true;
            nudNet.Value = Math.Max(0, Math.Round(net, 2));
            _suppressCalc = false;
        }

        // ══════════════════════════════════════════════════════════════
        //  CLEAR
        // ══════════════════════════════════════════════════════════════
        private void ClearDetail()
        {
            _suppressCalc = true;
            nudMonth.Value = DateTime.Today.Month;
            nudYear.Value  = DateTime.Today.Year;
            nudGross.Value = 0; nudMeal.Value = 0; nudTransport.Value = 0;
            nudBonus.Value = 0; nudOther.Value = 0;
            nudPension.Value = 0; nudHealth.Value = 0; nudUnemployment.Value = 0;
            nudIncomeTax.Value = 0; nudDeductions.Value = 0; nudNet.Value = 0;
            dtpPaymentDate.Checked = false;
            cboPaymentMethod.SelectedIndex = 0;
            cboStatus.SelectedIndex        = 0;
            tbxNotes.Text = "";
            _suppressCalc = false;
        }

        // ══════════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ══════════════════════════════════════════════════════════════
        private void btnNew_Click(object sender, EventArgs e)
        {
            _suppressSelection = true;
            dgvSalary.ClearSelection();
            _suppressSelection = false;
            ClearDetail();
            _isNewRecord = true;
            nudGross.Focus();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int? empId = CurrentEmployeeId();
            if (empId == null) { ShowWarn("Odaberite zaposlenika."); return; }
            if (!(this.MdiParent is frmMain parent)) return;

            try
            {
                object NullIfZero(decimal v) => v == 0 ? (object)DBNull.Value : v;

                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();
                    if (_isNewRecord || dgvSalary.CurrentRow == null)
                    {
                        string sql = @"
                            INSERT INTO dbo.Salary
                                (EmployeeId, PeriodMonth, PeriodYear,
                                 GrossSalary, MealAllowance, TransportAllowance,
                                 Bonus, OtherAdditions,
                                 PensionContribution, HealthContribution, UnemploymentContribution,
                                 IncomeTax, Deductions, NetSalary,
                                 PaymentDate, PaymentMethod, Status, Notes, CreatedDate)
                            VALUES
                                (@EmpId, @Month, @Year,
                                 @Gross, @Meal, @Transport,
                                 @Bonus, @Other,
                                 @Pension, @Health, @Unemploy,
                                 @Tax, @Deduct, @Net,
                                 @PayDate, @PayMethod, @Status, @Notes, GETDATE())";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int salId = Convert.ToInt32(dgvSalary.CurrentRow.Cells["SalaryId"].Value);
                        string sql = @"
                            UPDATE dbo.Salary SET
                                PeriodMonth             = @Month,
                                PeriodYear              = @Year,
                                GrossSalary             = @Gross,
                                MealAllowance           = @Meal,
                                TransportAllowance      = @Transport,
                                Bonus                   = @Bonus,
                                OtherAdditions          = @Other,
                                PensionContribution     = @Pension,
                                HealthContribution      = @Health,
                                UnemploymentContribution= @Unemploy,
                                IncomeTax               = @Tax,
                                Deductions              = @Deduct,
                                NetSalary               = @Net,
                                PaymentDate             = @PayDate,
                                PaymentMethod           = @PayMethod,
                                Status                  = @Status,
                                Notes                   = @Notes,
                                ModifiedDate            = GETDATE()
                            WHERE SalaryId = @SalId AND EmployeeId = @EmpId";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            BuildParams(cmd, empId.Value);
                            cmd.Parameters.AddWithValue("@SalId", salId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadRecords();
                _isNewRecord = false;
                ShowInfo("Plata je uspješno snimljena.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                MessageBox.Show(
                    "Zapis plate za odabrani period već postoji za ovog zaposlenika.\n" +
                    "Odaberite drugi period ili uredite postojeći zapis.",
                    "Duplikat perioda", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri snimanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildParams(SqlCommand cmd, int empId)
        {
            cmd.Parameters.AddWithValue("@EmpId",    empId);
            cmd.Parameters.AddWithValue("@Month",    (int)nudMonth.Value);
            cmd.Parameters.AddWithValue("@Year",     (int)nudYear.Value);
            cmd.Parameters.AddWithValue("@Gross",    nudGross.Value);
            cmd.Parameters.AddWithValue("@Meal",     nudMeal.Value);
            cmd.Parameters.AddWithValue("@Transport",nudTransport.Value);
            cmd.Parameters.AddWithValue("@Bonus",    nudBonus.Value);
            cmd.Parameters.AddWithValue("@Other",    nudOther.Value);
            cmd.Parameters.AddWithValue("@Pension",  nudPension.Value);
            cmd.Parameters.AddWithValue("@Health",   nudHealth.Value);
            cmd.Parameters.AddWithValue("@Unemploy", nudUnemployment.Value);
            cmd.Parameters.AddWithValue("@Tax",      nudIncomeTax.Value);
            cmd.Parameters.AddWithValue("@Deduct",   nudDeductions.Value);
            cmd.Parameters.AddWithValue("@Net",      nudNet.Value);
            cmd.Parameters.AddWithValue("@PayDate",  dtpPaymentDate.Checked
                ? (object)dtpPaymentDate.Value.Date : DBNull.Value);
            cmd.Parameters.AddWithValue("@PayMethod",cboPaymentMethod.SelectedItem?.ToString() ?? "Bankovni transfer");
            cmd.Parameters.AddWithValue("@Status",   cboStatus.SelectedItem?.ToString() ?? "Na čekanju");
            cmd.Parameters.AddWithValue("@Notes",    string.IsNullOrWhiteSpace(tbxNotes.Text)
                ? (object)DBNull.Value : tbxNotes.Text.Trim());
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvSalary.CurrentRow == null) { ShowWarn("Odaberite zapis plate."); return; }
            if (!(this.MdiParent is frmMain parent)) return;

            string period = $"{(int)nudMonth.Value:D2}/{(int)nudYear.Value}";
            if (MessageBox.Show($"Obrisati zapis plate za period {period}?", "Potvrda",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int salId = Convert.ToInt32(dgvSalary.CurrentRow.Cells["SalaryId"].Value);
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand("DELETE FROM dbo.Salary WHERE SalaryId = @Id", conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", salId);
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

        private void btnFilter_Click(object sender, EventArgs e)       => LoadRecords();
        private void btnClearFilter_Click(object sender, EventArgs e)
        {
            nudFilterYear.Value         = DateTime.Today.Year;
            cboFilterStatus.SelectedIndex = 0;
            LoadRecords();
        }

        private static void ShowWarn(string msg) =>
            MessageBox.Show(msg, "Validacija", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        private static void ShowInfo(string msg) =>
            MessageBox.Show(msg, "Uspješno",   MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void frmSalary_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }

        // ══════════════════════════════════════════════════════════════
        //  DESIGNER
        // ══════════════════════════════════════════════════════════════
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            // ── Controls ──────────────────────────────────────────────
            this.pnlHeader       = new System.Windows.Forms.Panel();
            this.lblEmployeeName = new System.Windows.Forms.Label();
            this.pnlCards        = new System.Windows.Forms.Panel();
            this.cardTotal       = BuildCard("cardTotal",     "0",    "Ukupno zapisa",  AppTheme.Primary);
            this.cardTotalGross  = BuildCard("cardTotalGross","0.00 KM","Ukupno bruto", AppTheme.Accent);
            this.cardTotalNet    = BuildCard("cardTotalNet",  "0.00 KM","Ukupno neto",  AppTheme.Success);
            this.cardTotalPaid   = BuildCard("cardTotalPaid", "0.00 KM","Isplaćeno",    AppTheme.Warning);

            this.pnlFilter       = new System.Windows.Forms.Panel();
            this.lblFilterYear   = new System.Windows.Forms.Label();
            this.nudFilterYear   = new System.Windows.Forms.NumericUpDown();
            this.lblFilterStatus = new System.Windows.Forms.Label();
            this.cboFilterStatus = new System.Windows.Forms.ComboBox();
            this.btnFilter       = new System.Windows.Forms.Button();
            this.btnClearFilter  = new System.Windows.Forms.Button();

            this.splitMain       = new System.Windows.Forms.SplitContainer();
            this.dgvSalary       = new System.Windows.Forms.DataGridView();

            this.pnlDetail       = new System.Windows.Forms.Panel();
            this.grpPeriod       = new System.Windows.Forms.GroupBox();
            this.grpGross        = new System.Windows.Forms.GroupBox();
            this.grpContrib      = new System.Windows.Forms.GroupBox();
            this.grpNet          = new System.Windows.Forms.GroupBox();
            this.grpPayment      = new System.Windows.Forms.GroupBox();

            // Period
            this.lblMonth  = new System.Windows.Forms.Label();
            this.nudMonth  = new System.Windows.Forms.NumericUpDown();
            this.lblYear   = new System.Windows.Forms.Label();
            this.nudYear   = new System.Windows.Forms.NumericUpDown();

            // Gross
            this.lblGross     = new System.Windows.Forms.Label();
            this.nudGross     = new System.Windows.Forms.NumericUpDown();
            this.lblMeal      = new System.Windows.Forms.Label();
            this.nudMeal      = new System.Windows.Forms.NumericUpDown();
            this.lblTransport = new System.Windows.Forms.Label();
            this.nudTransport = new System.Windows.Forms.NumericUpDown();
            this.lblBonus     = new System.Windows.Forms.Label();
            this.nudBonus     = new System.Windows.Forms.NumericUpDown();
            this.lblOther     = new System.Windows.Forms.Label();
            this.nudOther     = new System.Windows.Forms.NumericUpDown();

            // Contributions
            this.lblPension      = new System.Windows.Forms.Label();
            this.nudPension      = new System.Windows.Forms.NumericUpDown();
            this.lblHealth       = new System.Windows.Forms.Label();
            this.nudHealth       = new System.Windows.Forms.NumericUpDown();
            this.lblUnemployment = new System.Windows.Forms.Label();
            this.nudUnemployment = new System.Windows.Forms.NumericUpDown();
            this.lblIncomeTax    = new System.Windows.Forms.Label();
            this.nudIncomeTax    = new System.Windows.Forms.NumericUpDown();
            this.lblDeductions   = new System.Windows.Forms.Label();
            this.nudDeductions   = new System.Windows.Forms.NumericUpDown();

            // Net
            this.lblNet  = new System.Windows.Forms.Label();
            this.nudNet  = new System.Windows.Forms.NumericUpDown();

            // Payment
            this.lblPaymentDate   = new System.Windows.Forms.Label();
            this.dtpPaymentDate   = new System.Windows.Forms.DateTimePicker();
            this.lblPaymentMethod = new System.Windows.Forms.Label();
            this.cboPaymentMethod = new System.Windows.Forms.ComboBox();
            this.lblStatus        = new System.Windows.Forms.Label();
            this.cboStatus        = new System.Windows.Forms.ComboBox();
            this.lblNotes         = new System.Windows.Forms.Label();
            this.tbxNotes         = new System.Windows.Forms.TextBox();

            this.pnlActions = new System.Windows.Forms.Panel();
            this.btnNew     = new System.Windows.Forms.Button();
            this.btnSave    = new System.Windows.Forms.Button();
            this.btnDelete  = new System.Windows.Forms.Button();

            // BeginInit
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSalary)).BeginInit();
            foreach (var n in new System.Windows.Forms.NumericUpDown[] {
                nudFilterYear, nudMonth, nudYear, nudGross, nudMeal, nudTransport,
                nudBonus, nudOther, nudPension, nudHealth, nudUnemployment,
                nudIncomeTax, nudDeductions, nudNet })
                ((System.ComponentModel.ISupportInitialize)(n)).BeginInit();
            this.SuspendLayout();

            // ── Header ────────────────────────────────────────────────
            this.pnlHeader.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Height    = 52;
            this.pnlHeader.BackColor = AppTheme.Primary;
            this.pnlHeader.Controls.Add(this.lblEmployeeName);
            this.lblEmployeeName.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblEmployeeName.Font      = AppTheme.FontH2;
            this.lblEmployeeName.ForeColor = System.Drawing.Color.White;
            this.lblEmployeeName.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblEmployeeName.Padding   = new System.Windows.Forms.Padding(20, 0, 0, 0);
            this.lblEmployeeName.Text      = "Plate zaposlenika";

            // ── Summary cards ──────────────────────────────────────────
            this.pnlCards.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlCards.Height    = 80;
            this.pnlCards.BackColor = AppTheme.Surface;
            this.pnlCards.Padding   = new System.Windows.Forms.Padding(10, 6, 10, 6);
            this.pnlCards.AutoScroll = true;
            this.pnlCards.MinimumSize = new System.Drawing.Size(480, 80);
            var tblCards = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 4, RowCount = 1,
                BackColor = System.Drawing.Color.Transparent };
            for (int i = 0; i < 4; i++)
                tblCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                    System.Windows.Forms.SizeType.Percent, 25f));
            tblCards.Controls.Add(this.cardTotal,      0, 0);
            tblCards.Controls.Add(this.cardTotalGross, 1, 0);
            tblCards.Controls.Add(this.cardTotalNet,   2, 0);
            tblCards.Controls.Add(this.cardTotalPaid,  3, 0);
            this.pnlCards.Controls.Add(tblCards);

            // ── Filter bar ────────────────────────────────────────────
            this.pnlFilter.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlFilter.Height    = 48;
            this.pnlFilter.BackColor = AppTheme.White;
            var flowFilter = new System.Windows.Forms.FlowLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Fill,
                FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
                WrapContents  = false,
                Padding       = new System.Windows.Forms.Padding(8, 0, 4, 0) };

            FilterLabel(this.lblFilterYear, "Godina:");
            this.lblFilterYear.Margin   = new System.Windows.Forms.Padding(2, 13, 4, 0);
            this.nudFilterYear.Width    = 65;
            this.nudFilterYear.Height   = 24;
            this.nudFilterYear.Minimum  = 0; this.nudFilterYear.Maximum = 2100;
            this.nudFilterYear.Value    = DateTime.Today.Year;
            this.nudFilterYear.Font     = AppTheme.FontBody;
            this.nudFilterYear.Margin   = new System.Windows.Forms.Padding(0, 11, 14, 0);

            FilterLabel(this.lblFilterStatus, "Status:");
            this.lblFilterStatus.Margin  = new System.Windows.Forms.Padding(2, 13, 4, 0);
            this.cboFilterStatus.Width   = 130;
            this.cboFilterStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFilterStatus.Font    = AppTheme.FontBody;
            this.cboFilterStatus.Margin  = new System.Windows.Forms.Padding(0, 11, 14, 0);
            this.cboFilterStatus.Items.AddRange(new object[] { "Svi", "Na čekanju", "Isplaćeno", "Otkazano" });
            this.cboFilterStatus.SelectedIndex = 0;

            StyleBtn(this.btnFilter, "🔍 Filtriraj", AppTheme.Primary, AppTheme.White, 100);
            this.btnFilter.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.btnFilter.Click += new System.EventHandler(this.btnFilter_Click);

            StyleBtn(this.btnClearFilter, "✕ Poništi", AppTheme.White, AppTheme.TextMid, 90);
            this.btnClearFilter.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.btnClearFilter.FlatAppearance.BorderColor = AppTheme.Border;
            this.btnClearFilter.FlatAppearance.BorderSize  = 1;
            this.btnClearFilter.Click += new System.EventHandler(this.btnClearFilter_Click);

            flowFilter.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.lblFilterYear, this.nudFilterYear,
                this.lblFilterStatus, this.cboFilterStatus,
                this.btnFilter, this.btnClearFilter });
            this.pnlFilter.Controls.Add(flowFilter);

            // ── Split container ────────────────────────────────────────
            this.splitMain.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Orientation   = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterWidth = 4;
            this.splitMain.BackColor     = AppTheme.BorderLight;
            this.splitMain.Panel1MinSize = 100;
            this.splitMain.Panel2MinSize = 100;

            this.splitMain.Panel1.Controls.Add(this.dgvSalary);
            this.splitMain.Panel1.BackColor = AppTheme.White;
            this.dgvSalary.Dock = System.Windows.Forms.DockStyle.Fill;
            UiHelper.StyleGrid(this.dgvSalary, readOnly: true);
            this.dgvSalary.SelectionChanged += new System.EventHandler(this.dgvSalary_SelectionChanged);

            this.splitMain.Panel2.Controls.Add(this.pnlDetail);
            this.splitMain.Panel2.BackColor = AppTheme.Surface;

            // ── Detail panel ──────────────────────────────────────────
            this.pnlDetail.Dock       = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetail.BackColor  = AppTheme.Surface;
            this.pnlDetail.AutoScroll = true;
            this.pnlDetail.Padding    = new System.Windows.Forms.Padding(6);

            // Row heights: GroupBox title ~22px + rows×36px + padding 12px
            // Period:  22 + 2×36 + 12 = 106
            // Gross:   22 + 5×36 + 12 = 214
            // Contrib: 22 + 5×36 + 12 = 214
            // Net:     22 + 1×36 + 12 = 70
            // Payment: 22 + 4×36 + 12 = 178  (+ extra for notes multiline)
            var tblRight = new System.Windows.Forms.TableLayoutPanel {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 1, RowCount = 5,
                BackColor = System.Drawing.Color.Transparent,
                Height = 830 };
            tblRight.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 106f));  // Period
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 214f));  // Gross
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 214f));  // Contrib
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,  70f));  // Net
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 226f));  // Payment

            // ── Group: Period ─────────────────────────────────────────
            this.grpPeriod.Text = "Obračunski period"; StyleGrp(this.grpPeriod);
            var tblPer = MakeTbl(2, new[] { 120f }, 2);
            DetailLbl(this.lblMonth, "Mjesec:"); DetailLbl(this.lblYear, "Godina:");
            NudStyle(this.nudMonth, 1, 12, DateTime.Today.Month); this.nudMonth.DecimalPlaces = 0;
            NudStyle(this.nudYear, 2000, 2100, DateTime.Today.Year); this.nudYear.DecimalPlaces = 0;
            tblPer.Controls.Add(this.lblMonth, 0, 0); tblPer.Controls.Add(this.nudMonth, 1, 0);
            tblPer.Controls.Add(this.lblYear,  0, 1); tblPer.Controls.Add(this.nudYear,  1, 1);
            this.grpPeriod.Controls.Add(tblPer);

            // ── Group: Bruto i dodaci ─────────────────────────────────
            this.grpGross.Text = "Bruto plata i dodaci"; StyleGrp(this.grpGross);
            var tblG = MakeTbl(5, new[] { 160f }, 5);
            DetailLbl(this.lblGross,     "Bruto plata (KM):");
            DetailLbl(this.lblMeal,      "Topli obrok (KM):");
            DetailLbl(this.lblTransport, "Prevoz (KM):");
            DetailLbl(this.lblBonus,     "Bonus / Nagrada (KM):");
            DetailLbl(this.lblOther,     "Ostali dodaci (KM):");
            NudMoney(this.nudGross);     this.nudGross.ValueChanged     += new System.EventHandler(this.RecalcFromGross);
            NudMoney(this.nudMeal);
            NudMoney(this.nudTransport);
            NudMoney(this.nudBonus);
            NudMoney(this.nudOther);
            tblG.Controls.Add(this.lblGross,     0, 0); tblG.Controls.Add(this.nudGross,     1, 0);
            tblG.Controls.Add(this.lblMeal,      0, 1); tblG.Controls.Add(this.nudMeal,      1, 1);
            tblG.Controls.Add(this.lblTransport, 0, 2); tblG.Controls.Add(this.nudTransport, 1, 2);
            tblG.Controls.Add(this.lblBonus,     0, 3); tblG.Controls.Add(this.nudBonus,     1, 3);
            tblG.Controls.Add(this.lblOther,     0, 4); tblG.Controls.Add(this.nudOther,     1, 4);
            this.grpGross.Controls.Add(tblG);

            // ── Group: Doprinosi i porezi ─────────────────────────────
            this.grpContrib.Text = "Doprinosi i porezi (automatski po bruto)"; StyleGrp(this.grpContrib);
            var tblC = MakeTbl(5, new[] { 220f }, 5);
            DetailLbl(this.lblPension,      "PIO/MIO 17% (KM):");
            DetailLbl(this.lblHealth,       "Zdravstveno 12.5% (KM):");
            DetailLbl(this.lblUnemployment, "Nezaposlenost 1.5% (KM):");
            DetailLbl(this.lblIncomeTax,    "Porez na dohodak (KM):");
            DetailLbl(this.lblDeductions,   "Ostali odbitci (KM):");
            NudMoney(this.nudPension);      this.nudPension.ValueChanged      += new System.EventHandler(this.RecalcNet);
            NudMoney(this.nudHealth);       this.nudHealth.ValueChanged       += new System.EventHandler(this.RecalcNet);
            NudMoney(this.nudUnemployment); this.nudUnemployment.ValueChanged += new System.EventHandler(this.RecalcNet);
            NudMoney(this.nudIncomeTax);    this.nudIncomeTax.ValueChanged    += new System.EventHandler(this.RecalcNet);
            NudMoney(this.nudDeductions);   this.nudDeductions.ValueChanged   += new System.EventHandler(this.RecalcNet);
            tblC.Controls.Add(this.lblPension,      0, 0); tblC.Controls.Add(this.nudPension,      1, 0);
            tblC.Controls.Add(this.lblHealth,       0, 1); tblC.Controls.Add(this.nudHealth,       1, 1);
            tblC.Controls.Add(this.lblUnemployment, 0, 2); tblC.Controls.Add(this.nudUnemployment, 1, 2);
            tblC.Controls.Add(this.lblIncomeTax,    0, 3); tblC.Controls.Add(this.nudIncomeTax,    1, 3);
            tblC.Controls.Add(this.lblDeductions,   0, 4); tblC.Controls.Add(this.nudDeductions,   1, 4);
            this.grpContrib.Controls.Add(tblC);

            // ── Group: Neto ───────────────────────────────────────────
            this.grpNet.Text = "Neto plata"; StyleGrp(this.grpNet);
            this.grpNet.BackColor = AppTheme.PrimaryLight;
            var tblN = MakeTbl(1, new[] { 160f }, 1);
            DetailLbl(this.lblNet, "Neto plata (KM):");
            this.lblNet.Font = AppTheme.FontBold;
            NudMoney(this.nudNet);
            this.nudNet.Font      = AppTheme.FontBold;
            this.nudNet.ForeColor = AppTheme.Primary;
            this.nudNet.ReadOnly  = true;
            this.nudNet.BackColor = System.Drawing.Color.White;
            tblN.Controls.Add(this.lblNet, 0, 0);
            tblN.Controls.Add(this.nudNet, 1, 0);
            this.grpNet.Controls.Add(tblN);

            // ── Group: Isplata ────────────────────────────────────────
            this.grpPayment.Text = "Podaci o isplati"; StyleGrp(this.grpPayment);
            var tblP = MakeTbl(4, new[] { 160f }, 4);
            DetailLbl(this.lblPaymentDate,   "Datum uplate:");
            DetailLbl(this.lblPaymentMethod, "Metoda isplate:");
            DetailLbl(this.lblStatus,        "Status:");
            DetailLbl(this.lblNotes,         "Napomena:");
            this.dtpPaymentDate.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.dtpPaymentDate.Format      = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpPaymentDate.Font        = AppTheme.FontBody;
            this.dtpPaymentDate.ShowCheckBox = true;
            this.dtpPaymentDate.Checked     = false;
            this.dtpPaymentDate.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.cboPaymentMethod.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.cboPaymentMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPaymentMethod.Font      = AppTheme.FontBody;
            this.cboPaymentMethod.Margin    = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.cboPaymentMethod.Items.AddRange(new object[] {
                "Bankovni transfer", "Gotovina", "Ček", "Ostalo" });
            this.cboPaymentMethod.SelectedIndex = 0;
            this.cboStatus.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Font      = AppTheme.FontBody;
            this.cboStatus.Margin    = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.cboStatus.Items.AddRange(new object[] { "Na čekanju", "Isplaćeno", "Otkazano" });
            this.cboStatus.SelectedIndex = 0;
            this.tbxNotes.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxNotes.Font        = AppTheme.FontBody;
            this.tbxNotes.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbxNotes.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            tblP.Controls.Add(this.lblPaymentDate,   0, 0); tblP.Controls.Add(this.dtpPaymentDate,   1, 0);
            tblP.Controls.Add(this.lblPaymentMethod, 0, 1); tblP.Controls.Add(this.cboPaymentMethod, 1, 1);
            tblP.Controls.Add(this.lblStatus,        0, 2); tblP.Controls.Add(this.cboStatus,        1, 2);
            tblP.Controls.Add(this.lblNotes,         0, 3); tblP.Controls.Add(this.tbxNotes,         1, 3);
            this.grpPayment.Controls.Add(tblP);

            // Assemble tblRight
            tblRight.Controls.Add(this.grpPeriod,  0, 0);
            tblRight.Controls.Add(this.grpGross,   0, 1);
            tblRight.Controls.Add(this.grpContrib, 0, 2);
            tblRight.Controls.Add(this.grpNet,     0, 3);
            tblRight.Controls.Add(this.grpPayment, 0, 4);
            this.pnlDetail.Controls.Add(tblRight);

            // ── Action buttons inside pnlDetail ───────────────────────
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(6, 10, 6, 10);

            StyleBtn(this.btnNew,    "+ Nova plata",  AppTheme.Primary,  AppTheme.White, 120);
            StyleBtn(this.btnSave,   "💾 Spremi",     AppTheme.Success,  AppTheme.White, 100);
            StyleBtn(this.btnDelete, "🗑 Obriši",     AppTheme.Danger,   AppTheme.White, 100);
            this.btnNew.Location    = new System.Drawing.Point(6,   10);
            this.btnSave.Location   = new System.Drawing.Point(134, 10);
            this.btnDelete.Location = new System.Drawing.Point(242, 10);
            this.btnNew.Click    += new System.EventHandler(this.btnNew_Click);
            this.btnSave.Click   += new System.EventHandler(this.btnSave_Click);
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click);
            this.pnlActions.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.btnNew, this.btnSave, this.btnDelete });
            this.pnlDetail.Controls.Add(this.pnlActions);

            // ── frmSalary ─────────────────────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1100, 700);
            this.MinimumSize         = new System.Drawing.Size(900, 560);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlFilter);
            this.Controls.Add(this.pnlCards);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmSalary";
            this.Text        = "Evidencija plata";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load        += new System.EventHandler(this.frmSalary_Load);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmSalary_FormClosing);

            this.splitMain.SplitterDistance = 100;
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSalary)).EndInit();
            foreach (var n in new System.Windows.Forms.NumericUpDown[] {
                nudFilterYear, nudMonth, nudYear, nudGross, nudMeal, nudTransport,
                nudBonus, nudOther, nudPension, nudHealth, nudUnemployment,
                nudIncomeTax, nudDeductions, nudNet })
                ((System.ComponentModel.ISupportInitialize)(n)).EndInit();
            this.ResumeLayout(false);
        }

        // ── Design helpers ─────────────────────────────────────────────
        private static void StyleGrp(System.Windows.Forms.GroupBox g)
        {
            g.Dock      = System.Windows.Forms.DockStyle.Fill;
            g.Font      = AppTheme.FontBold;
            g.BackColor = AppTheme.White;
            g.Margin    = new System.Windows.Forms.Padding(0, 0, 0, 4);
        }

        private static System.Windows.Forms.TableLayoutPanel MakeTbl(int rows, float[] labelWidths, int rowCount)
        {
            var tbl = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 2,
                AutoSize    = true,
                Padding     = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tbl.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, labelWidths[0]));
            tbl.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            for (int i = 0; i < rowCount; i++)
                tbl.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Absolute, 36f));
            return tbl;
        }

        private static void DetailLbl(System.Windows.Forms.Label l, string text)
        {
            l.Text      = text;
            l.AutoSize  = false;
            l.Dock      = System.Windows.Forms.DockStyle.Fill;
            l.Margin    = System.Windows.Forms.Padding.Empty;
            l.Font      = AppTheme.FontLabel;
            l.ForeColor = AppTheme.TextMid;
            l.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        }

        private static void NudMoney(System.Windows.Forms.NumericUpDown n)
        {
            n.Dock          = System.Windows.Forms.DockStyle.Fill;
            n.Margin        = new System.Windows.Forms.Padding(0, 7, 0, 7);
            n.DecimalPlaces = 2;
            n.Minimum       = 0;
            n.Maximum       = 999999;
            n.Font          = AppTheme.FontBody;
            n.TextAlign     = System.Windows.Forms.HorizontalAlignment.Right;
        }

        private static void NudStyle(System.Windows.Forms.NumericUpDown n, int min, int max, int val)
        {
            n.Dock          = System.Windows.Forms.DockStyle.Fill;
            n.Margin        = new System.Windows.Forms.Padding(0, 7, 0, 7);
            n.DecimalPlaces = 0;
            n.Minimum       = min;
            n.Maximum       = max;
            n.Value         = val;
            n.Font          = AppTheme.FontBody;
        }

        private static void FilterLabel(System.Windows.Forms.Label l, string text)
        {
            l.Text      = text;
            l.AutoSize  = true;
            l.Font      = AppTheme.FontLabel;
            l.ForeColor = AppTheme.TextMid;
            l.Margin    = new System.Windows.Forms.Padding(2, 6, 4, 0);
        }

        private static void StyleBtn(System.Windows.Forms.Button b, string text,
            System.Drawing.Color back, System.Drawing.Color fore, int width)
        {
            b.Text      = text;
            b.Size      = new System.Drawing.Size(width, 32);
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            b.Font      = AppTheme.FontBold;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor    = System.Windows.Forms.Cursors.Hand;
            b.Margin    = new System.Windows.Forms.Padding(0, 4, 8, 0);
        }

        private static System.Windows.Forms.Panel BuildCard(
            string name, string value, string label, System.Drawing.Color accent)
        {
            var card = new System.Windows.Forms.Panel
            {
                Name      = name,
                BackColor = System.Drawing.Color.White,
                Dock      = System.Windows.Forms.DockStyle.Fill,
                Margin    = new System.Windows.Forms.Padding(4, 0, 4, 0)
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

        // ── Fields ─────────────────────────────────────────────────────
        private System.Windows.Forms.Panel            pnlHeader;
        private System.Windows.Forms.Label            lblEmployeeName;
        private System.Windows.Forms.Panel            pnlCards;
        private System.Windows.Forms.Panel            cardTotal;
        private System.Windows.Forms.Panel            cardTotalGross;
        private System.Windows.Forms.Panel            cardTotalNet;
        private System.Windows.Forms.Panel            cardTotalPaid;
        private System.Windows.Forms.Panel            pnlFilter;
        private System.Windows.Forms.Label            lblFilterYear;
        private System.Windows.Forms.NumericUpDown    nudFilterYear;
        private System.Windows.Forms.Label            lblFilterStatus;
        private System.Windows.Forms.ComboBox         cboFilterStatus;
        private System.Windows.Forms.Button           btnFilter;
        private System.Windows.Forms.Button           btnClearFilter;
        private System.Windows.Forms.SplitContainer   splitMain;
        private System.Windows.Forms.DataGridView     dgvSalary;
        private System.Windows.Forms.Panel            pnlDetail;
        private System.Windows.Forms.GroupBox         grpPeriod;
        private System.Windows.Forms.GroupBox         grpGross;
        private System.Windows.Forms.GroupBox         grpContrib;
        private System.Windows.Forms.GroupBox         grpNet;
        private System.Windows.Forms.GroupBox         grpPayment;
        private System.Windows.Forms.Label            lblMonth;
        private System.Windows.Forms.NumericUpDown    nudMonth;
        private System.Windows.Forms.Label            lblYear;
        private System.Windows.Forms.NumericUpDown    nudYear;
        private System.Windows.Forms.Label            lblGross;
        private System.Windows.Forms.NumericUpDown    nudGross;
        private System.Windows.Forms.Label            lblMeal;
        private System.Windows.Forms.NumericUpDown    nudMeal;
        private System.Windows.Forms.Label            lblTransport;
        private System.Windows.Forms.NumericUpDown    nudTransport;
        private System.Windows.Forms.Label            lblBonus;
        private System.Windows.Forms.NumericUpDown    nudBonus;
        private System.Windows.Forms.Label            lblOther;
        private System.Windows.Forms.NumericUpDown    nudOther;
        private System.Windows.Forms.Label            lblPension;
        private System.Windows.Forms.NumericUpDown    nudPension;
        private System.Windows.Forms.Label            lblHealth;
        private System.Windows.Forms.NumericUpDown    nudHealth;
        private System.Windows.Forms.Label            lblUnemployment;
        private System.Windows.Forms.NumericUpDown    nudUnemployment;
        private System.Windows.Forms.Label            lblIncomeTax;
        private System.Windows.Forms.NumericUpDown    nudIncomeTax;
        private System.Windows.Forms.Label            lblDeductions;
        private System.Windows.Forms.NumericUpDown    nudDeductions;
        private System.Windows.Forms.Label            lblNet;
        private System.Windows.Forms.NumericUpDown    nudNet;
        private System.Windows.Forms.Label            lblPaymentDate;
        private System.Windows.Forms.DateTimePicker   dtpPaymentDate;
        private System.Windows.Forms.Label            lblPaymentMethod;
        private System.Windows.Forms.ComboBox         cboPaymentMethod;
        private System.Windows.Forms.Label            lblStatus;
        private System.Windows.Forms.ComboBox         cboStatus;
        private System.Windows.Forms.Label            lblNotes;
        private System.Windows.Forms.TextBox          tbxNotes;
        private System.Windows.Forms.Panel            pnlActions;
        private System.Windows.Forms.Button           btnNew;
        private System.Windows.Forms.Button           btnSave;
        private System.Windows.Forms.Button           btnDelete;
    }
}
