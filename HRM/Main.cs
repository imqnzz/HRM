using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HRM
{
    public partial class frmMain : Form
    {
        // ── Child forms (lazy-singleton pattern) ──────────────────────
        private frmEmployee                 _frmEmployee;
        private frmEmployeeDetails          _frmEmployeeDetails;
        private frmNotes                    _frmNotes;
        private frmAbsence                  _frmAbsence;
        private frmEmployerRecommendations  _frmRecommendations;
        private frmTimeManagement           _frmTimeManagement;
        private frmSalary                   _frmSalary;

        // ── Data layer ────────────────────────────────────────────────
        public readonly string ConnStr =
            ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

        public DataSet       DataSet       { get; private set; }
        public BindingSource BindingSource { get; private set; }

        private SqlDataAdapter _employeeAdapter;
        private SqlCommandBuilder _commandBuilder;

        // ── State ─────────────────────────────────────────────────────
        private bool _isDirty = false;

        // ── Status bar labels (public so child forms can update them) ─
        public frmMain()
        {
            InitializeComponent();
            ApplyTheme();
            LoadData();
            UpdateStatusBar();
        }

        // ══════════════════════════════════════════════════════════════
        //  THEME
        // ══════════════════════════════════════════════════════════════
        private void ApplyTheme()
        {
            this.BackColor = AppTheme.Surface;
            this.Font      = AppTheme.FontBody;

            // Toolbar background
            toolStrip1.BackColor = AppTheme.Primary;
            toolStrip1.ForeColor = AppTheme.White;
            toolStrip1.Renderer  = new PrimaryToolStripRenderer();

            // Navigation bar
            bindingNavigator1.BackColor = AppTheme.SurfaceAlt;
            bindingNavigator1.Font      = AppTheme.FontBody;

            // Status bar
            statusStrip1.BackColor = AppTheme.Primary;
            statusStrip1.Font      = AppTheme.FontSmall;

            // Search box styling
            txtSearch.BackColor = Color.FromArgb(255, 255, 255, 200);
            txtSearch.ForeColor = AppTheme.TextDark;

            // Menu bar
            menuStrip1.BackColor = AppTheme.PrimaryHover;
            menuStrip1.ForeColor = AppTheme.White;
            menuStrip1.Renderer  = new PrimaryMenuRenderer();
        }

        // ══════════════════════════════════════════════════════════════
        //  DATA
        // ══════════════════════════════════════════════════════════════
        private void LoadData()
        {
            try
            {
                BindingSource = new BindingSource();
                DataSet       = new DataSet();

                // ── Employee ──
                string empQuery = "SELECT * FROM dbo.Employee ORDER BY LastName, FirstName";
                _employeeAdapter  = new SqlDataAdapter(empQuery, ConnStr);
                _commandBuilder   = new SqlCommandBuilder(_employeeAdapter);
                _employeeAdapter.Fill(DataSet, "Employee");

                DataTable empTable = DataSet.Tables["Employee"];
                empTable.PrimaryKey = new[] { empTable.Columns["EmployeeId"] };

                // EmployeeId is a SQL Server IDENTITY column.
                // Tell the DataTable to auto-generate temporary negative IDs for
                // new rows so AddNew() never tries to commit a null PK value.
                // The real server-side ID is assigned on INSERT by SQL Server.
                var idCol = empTable.Columns["EmployeeId"];
                idCol.AutoIncrement     = true;
                idCol.AutoIncrementSeed = -1;   // start at -1
                idCol.AutoIncrementStep = -1;   // count down (-1, -2, -3 …)
                idCol.ReadOnly          = false; // must be writable for AddNew

                empTable.RowChanged += (s, e) => { _isDirty = true; UpdateStatusBar(); };

                // ── Note ──
                string noteQuery = "SELECT * FROM dbo.Note ORDER BY CreatedDate DESC";
                var noteAdapter  = new SqlDataAdapter(noteQuery, ConnStr);
                new SqlCommandBuilder(noteAdapter);
                noteAdapter.Fill(DataSet, "Note");
                DataTable noteTable = DataSet.Tables["Note"];
                noteTable.PrimaryKey = new[] { noteTable.Columns["NoteId"] };

                // NoteId is a SQL Server IDENTITY column — same as EmployeeId.
                // Without AutoIncrement, AddNew() leaves NoteId = DBNull and the
                // DataTable throws "does not allow nulls" when EndEdit() is called.
                var noteIdCol = noteTable.Columns["NoteId"];
                noteIdCol.AutoIncrement     = true;
                noteIdCol.AutoIncrementSeed = -1;
                noteIdCol.AutoIncrementStep = -1;
                noteIdCol.ReadOnly          = false;

                noteTable.RowChanged += (s, e) => { _isDirty = true; UpdateStatusBar(); };

                // ── Absence / AbsenceType ──
                string absTypeQuery  = "SELECT * FROM dbo.AbsenceType ORDER BY Title";
                var absTypeAdapter   = new SqlDataAdapter(absTypeQuery, ConnStr);
                absTypeAdapter.Fill(DataSet, "AbsenceType");

                string absQuery = "SELECT * FROM dbo.Absence ORDER BY AbsenceId";
                var absAdapter  = new SqlDataAdapter(absQuery, ConnStr);
                absAdapter.Fill(DataSet, "Absence");

                // ── Relations ──
                DataSet.Relations.Add(new DataRelation(
                    "Employee_Notes",
                    empTable.Columns["EmployeeId"],
                    noteTable.Columns["EmployeeId"]));

                // ── Bind navigator ──
                BindingSource.DataSource = DataSet;
                BindingSource.DataMember = "Employee";
                bindingNavigator1.BindingSource = BindingSource;
                BindingSource.CurrentChanged += (s, e) => UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading data:\n{ex.Message}", "Load Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void RefreshAllData()
        {
            int pos = BindingSource.Position;
            DataSet.Clear();
            _employeeAdapter.Fill(DataSet, "Employee");

            string noteQuery = "SELECT * FROM dbo.Note ORDER BY CreatedDate DESC";
            new SqlDataAdapter(noteQuery, ConnStr).Fill(DataSet, "Note");

            string absQuery = "SELECT * FROM dbo.Absence ORDER BY AbsenceId";
            new SqlDataAdapter(absQuery, ConnStr).Fill(DataSet, "Absence");

            // DataSet.Clear() wipes PrimaryKey, AutoIncrement settings and Relations.
            // They must be restored after every refill or AddNew/Notes will break.
            DataTable empTable  = DataSet.Tables["Employee"];
            DataTable noteTable = DataSet.Tables["Note"];

            empTable.PrimaryKey = new[] { empTable.Columns["EmployeeId"] };
            var empIdCol = empTable.Columns["EmployeeId"];
            empIdCol.AutoIncrement     = true;
            empIdCol.AutoIncrementSeed = -1;
            empIdCol.AutoIncrementStep = -1;
            empIdCol.ReadOnly          = false;

            noteTable.PrimaryKey = new[] { noteTable.Columns["NoteId"] };
            var noteIdCol = noteTable.Columns["NoteId"];
            noteIdCol.AutoIncrement     = true;
            noteIdCol.AutoIncrementSeed = -1;
            noteIdCol.AutoIncrementStep = -1;
            noteIdCol.ReadOnly          = false;

            // Re-add the relation (was wiped by Clear())
            if (DataSet.Relations["Employee_Notes"] == null)
            {
                DataSet.Relations.Add(new DataRelation(
                    "Employee_Notes",
                    empTable.Columns["EmployeeId"],
                    noteTable.Columns["EmployeeId"]));
            }

            BindingSource.ResetBindings(false);
            if (pos < BindingSource.Count) BindingSource.Position = pos;
            _isDirty = false;
            UpdateStatusBar();
        }

        public void SaveData()
        {
            try
            {
                if (this.ActiveMdiChild != null)
                    this.ActiveMdiChild.Validate();

                BindingSource.EndEdit();
                _employeeAdapter.Update(DataSet, "Employee");

                // Save notes via direct SQL (managed by frmNotes)
                _isDirty = false;
                UpdateStatusBar();
                ShowStatus("All changes saved successfully.", AppTheme.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving data:\n{ex.Message}", "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateStatusBar()
        {
            if (BindingSource == null) return;
            int total = BindingSource.Count;

            if (total == 0 || BindingSource.Position < 0)
            {
                statusRecord.Text    = "No records";
                statusInfo.Text      = "● Saved";
                statusInfo.ForeColor = Color.FromArgb(134, 239, 172);
                return;
            }

            int pos     = BindingSource.Position + 1;
            var row     = BindingSource.Current as DataRowView;
            string name = row != null
                ? $"{row["FirstName"]} {row["LastName"]}"
                : "";

            statusRecord.Text = $"Record {pos} of {total}  |  {name}";
            statusInfo.Text   = _isDirty ? "⬤ Unsaved changes" : "● Saved";
            statusInfo.ForeColor = _isDirty
                ? Color.FromArgb(253, 186, 116)
                : Color.FromArgb(134, 239, 172);
        }

        private void ShowStatus(string msg, Color color)
        {
            statusInfo.Text      = msg;
            statusInfo.ForeColor = color;
        }

        // ══════════════════════════════════════════════════════════════
        //  NAVIGATION — show/hide child forms
        // ══════════════════════════════════════════════════════════════
        private void ShowForm(Form form)
        {
            try
            {
                form.MdiParent = this;
                form.Show();
                form.Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Navigation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private frmEmployee GetEmployee()
        {
            if (_frmEmployee == null || _frmEmployee.IsDisposed)
                _frmEmployee = new frmEmployee();
            return _frmEmployee;
        }

        private frmEmployeeDetails GetEmployeeDetails()
        {
            if (_frmEmployeeDetails == null || _frmEmployeeDetails.IsDisposed)
                _frmEmployeeDetails = new frmEmployeeDetails();
            return _frmEmployeeDetails;
        }

        // Called by frmEmployee so it uses the same singleton as the toolbar
        public void ShowEmployeeDetails() => ShowForm(GetEmployeeDetails());

        public void ReleasePositionLock()
        {
            if (_positionGuard != null)
            {
                BindingSource.PositionChanged -= _positionGuard;
                _positionGuard = null;
            }
        }

        private frmNotes GetNotes()
        {
            if (_frmNotes == null || _frmNotes.IsDisposed)
                _frmNotes = new frmNotes();
            return _frmNotes;
        }

        private frmAbsence GetAbsence()
        {
            if (_frmAbsence == null || _frmAbsence.IsDisposed)
                _frmAbsence = new frmAbsence();
            return _frmAbsence;
        }

        private frmEmployerRecommendations GetRecommendations()
        {
            if (_frmRecommendations == null || _frmRecommendations.IsDisposed)
                _frmRecommendations = new frmEmployerRecommendations();
            return _frmRecommendations;
        }

        private frmTimeManagement GetTimeManagement()
        {
            if (_frmTimeManagement == null || _frmTimeManagement.IsDisposed)
                _frmTimeManagement = new frmTimeManagement();
            return _frmTimeManagement;
        }

        private frmSalary GetSalary()
        {
            if (_frmSalary == null || _frmSalary.IsDisposed)
                _frmSalary = new frmSalary();
            return _frmSalary;
        }

        // ══════════════════════════════════════════════════════════════
        //  SEARCH / FILTER
        // ══════════════════════════════════════════════════════════════
        private void ApplySearch()
        {
            // BindingSource.Filter uses DataTable row-filter expression syntax, NOT SQL.
            // The only special character that needs escaping in a DataTable string literal
            // is the single quote, which is escaped by doubling it — same as in T-SQL,
            // but the mechanism is entirely local (no database involved).
            string text = txtSearch.Text.Trim().Replace("'", "''");

            // Also escape square brackets which DataTable expressions interpret as
            // column-name delimiters; users may type them in names / job titles.
            text = text.Replace("[", "[[]");

            if (string.IsNullOrEmpty(text))
            {
                BindingSource.RemoveFilter();
            }
            else
            {
                BindingSource.Filter =
                    $"FirstName LIKE '%{text}%' OR " +
                    $"LastName  LIKE '%{text}%' OR " +
                    $"JobTitle  LIKE '%{text}%' OR " +
                    $"Email     LIKE '%{text}%'";
            }
            UpdateStatusBar();
        }

        private void ClearSearch()
        {
            txtSearch.Text = string.Empty;
            BindingSource.RemoveFilter();
            UpdateStatusBar();
        }

        // ══════════════════════════════════════════════════════════════
        //  EVENT HANDLERS
        // ══════════════════════════════════════════════════════════════
        private void frmMain_Load(object sender, EventArgs e)
        {
            // Load company name from App.config — change the CompanyName key there
            // to rebrand this application for any client without recompiling.
            string company = ConfigurationManager.AppSettings["CompanyName"];
            if (!string.IsNullOrWhiteSpace(company))
                lblCompanyName.Text = company;
        }

        private void frmMain_Shown(object sender, EventArgs e)
        {
            ShowForm(GetEmployee());
        }

        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isDirty)
            {
                var result = MessageBox.Show(
                    "You have unsaved changes. Save before closing?",
                    "Unsaved Changes",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)      SaveData();
                else if (result == DialogResult.Cancel) { e.Cancel = true; return; }
            }

            foreach (Form child in this.MdiChildren)
                child.Close();
        }

        // Toolbar buttons
        private void btnEmployee_Click(object sender, EventArgs e)               => ShowForm(GetEmployee());
        private void btnEmployeeDetails_Click(object sender, EventArgs e)        => ShowForm(GetEmployeeDetails());
        private void btnNotes_Click(object sender, EventArgs e)                  => ShowForm(GetNotes());
        private void btnAbsence_Click(object sender, EventArgs e)                => ShowForm(GetAbsence());
        private void btnRecommendations_Click(object sender, EventArgs e)        => ShowForm(GetRecommendations());
        private void btnTimeManagement_Click(object sender, EventArgs e)         => ShowForm(GetTimeManagement());
        private void btnSalary_Click(object sender, EventArgs e)                 => ShowForm(GetSalary());
        private void miPreporuke_Click(object sender, EventArgs e)               => ShowForm(GetRecommendations());
        private void miTimeManagement_Click(object sender, EventArgs e)          => ShowForm(GetTimeManagement());
        private void miSalary_Click(object sender, EventArgs e)                  => ShowForm(GetSalary());
        private void btnSave_Click(object sender, EventArgs e)                   => SaveData();
        private void btnRefresh_Click(object sender, EventArgs e)                => RefreshAllData();
        private void btnSearch_Click(object sender, EventArgs e)                 => ApplySearch();
        private void btnClearSearch_Click(object sender, EventArgs e)            => ClearSearch();

        private void btnNewEmployee_Click(object sender, EventArgs e)
        {
            StartNewEmployee();
        }

        // Central entry point for "new employee" — used by the toolbar button and
        // by frmEmployee's own new-employee button (via parent.StartNewEmployee()).
        // Prevents DataGridView selection sync from overriding BindingSource.Position
        // while a new-employee add is in progress.
        private EventHandler _positionGuard;

        public void StartNewEmployee()
        {
            // ── Step 1: Release any previous position lock ────────────────────
            ReleasePositionLock();

            // ── Step 2: Remove ALL leftover unsaved Added rows ────────────────
            // Go through the DataTable directly (not via BindingSource) so we
            // catch orphaned rows regardless of where BindingSource.Position is.
            DataTable empTable = DataSet.Tables["Employee"];
            for (int i = empTable.Rows.Count - 1; i >= 0; i--)
                if (empTable.Rows[i].RowState == DataRowState.Added)
                    empTable.Rows.Remove(empTable.Rows[i]);

            // ── Step 3: Create and add the new row via DataTable directly ─────
            // We intentionally bypass BindingSource.AddNew() / DataView.AddNew().
            // Those methods put the DataView into a "pending add" mode that can
            // interact badly with direct DataTable removals in step 2, sometimes
            // leaving the DataView in an inconsistent state where the new row
            // appears in the grid but BindingSource.Count or Position doesn't
            // reflect it, causing our search in step 4 to return -1 and the
            // details form to never open.
            //
            // Adding the row via DataTable.Rows.Add() commits it immediately as
            // DataRowState.Added and keeps a direct reference we can match by
            // identity in step 4 — unambiguous regardless of selection sync.
            DataRow newDataRow = empTable.NewRow();
            try { newDataRow["HireDate"] = DateTime.Today; } catch { }
            try { newDataRow["IsActive"] = true;           } catch { }
            try { newDataRow["Gender"]   = true;           } catch { }
            empTable.Rows.Add(newDataRow); // fires ListChanged → DataGridView refreshes

            // ── Step 4: Find the new row's index in BindingSource by identity ─
            // Matching drv.Row == newDataRow (object reference) is unambiguous:
            // it finds exactly the row we just added, nothing else.
            int newRowIdx = -1;
            for (int i = BindingSource.Count - 1; i >= 0; i--)
            {
                if (BindingSource[i] is DataRowView drv && drv.Row == newDataRow)
                {
                    newRowIdx = i;
                    break;
                }
            }
            if (newRowIdx < 0) return; // defensive — should never happen

            // ── Step 5: Install position guard BEFORE forcing position ─────────
            // The guard is active from this point on; any attempt by the
            // DataGridView's SelectionChanged sync to move the position away from
            // the new row is immediately reverted.
            int lockedPos = newRowIdx;
            _positionGuard = (s, e) =>
            {
                if (BindingSource.Position != lockedPos)
                    BindingSource.Position = lockedPos;
            };
            BindingSource.PositionChanged += _positionGuard;
            BindingSource.Position = lockedPos; // force — guard prevents any reversion

            // ── Step 6: Show details form prepared for a new employee ─────────
            var details = GetEmployeeDetails();
            details.PrepareForNewEmployee();
            ShowForm(details);
        }

        // Menu items
        private void miZaposleni_Click(object sender, EventArgs e)        => ShowForm(GetEmployee());
        private void miIzostanci_Click(object sender, EventArgs e)        => ShowForm(GetAbsence());
        private void saveAllToolStripMenuItem_Click(object sender, EventArgs e) => SaveData();

        // Live search on Enter key
        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { ApplySearch(); e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.Escape) { ClearSearch(); e.SuppressKeyPress = true; }
        }
    }

    // ── Custom renderers to colour the toolbar/menu ────────────────
    internal class PrimaryToolStripRenderer : ToolStripProfessionalRenderer
    {
        public PrimaryToolStripRenderer()
            : base(new PrimaryColorTable()) { }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
            {
                // Dispose the brush after use to prevent a GDI+ handle leak.
                using (var brush = new System.Drawing.SolidBrush(AppTheme.PrimaryHover))
                    e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
            }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new System.Drawing.SolidBrush(AppTheme.Primary))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = AppTheme.White;
            base.OnRenderItemText(e);
        }
    }

    internal class PrimaryMenuRenderer : ToolStripProfessionalRenderer
    {
        public PrimaryMenuRenderer()
            : base(new PrimaryColorTable()) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var color = e.Item.Selected
                ? AppTheme.PrimaryHover
                : AppTheme.Primary;
            using (var brush = new System.Drawing.SolidBrush(color))
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new System.Drawing.SolidBrush(AppTheme.PrimaryHover))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = AppTheme.White;
            base.OnRenderItemText(e);
        }
    }

    internal class PrimaryColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder                      => AppTheme.Primary;
        public override Color MenuItemBorder                  => AppTheme.PrimaryHover;
        public override Color MenuItemSelected               => AppTheme.PrimaryHover;
        public override Color MenuItemSelectedGradientBegin  => AppTheme.PrimaryHover;
        public override Color MenuItemSelectedGradientEnd    => AppTheme.PrimaryHover;
        public override Color MenuStripGradientBegin         => AppTheme.PrimaryHover;
        public override Color MenuStripGradientEnd           => AppTheme.PrimaryHover;
        public override Color ToolStripDropDownBackground    => AppTheme.PrimaryHover;
        public override Color ImageMarginGradientBegin       => AppTheme.PrimaryHover;
        public override Color ImageMarginGradientMiddle      => AppTheme.PrimaryHover;
        public override Color ImageMarginGradientEnd         => AppTheme.PrimaryHover;
    }
}
