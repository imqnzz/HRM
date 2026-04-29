using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HRM
{
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmEmployeeDetails : Form
    {

        // Track whether this form was opened for a brand-new (unsaved) employee
        private bool _isNewEmployee = false;
        // Hold handler references so we can unsubscribe them when the form hides
        private EventHandler _pictureChangedHandler;
        private EventHandler _headerChangedHandler;

        public frmEmployeeDetails()
        {
            InitializeComponent();
        }

        private void frmEmployeeDetails_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            BindControls();
            CheckIfNewEmployee();
        }

        // OnVisibleChanged fires every time the form transitions from hidden → visible,
        // including after Hide() calls.  OnShown fires only once (on the very first Show()),
        // so it cannot be used to re-subscribe handlers that were removed on a previous hide.
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!this.Visible) return; // Only act when the form is becoming visible

            if (!(this.MdiParent is frmMain parent)) return;

            // Re-subscribe CurrentChanged handlers that were removed when the form was
            // last hidden (frmEmployeeDetails_FormClosing unsubscribes them to prevent
            // ghost callbacks while the form is invisible).
            if (_pictureChangedHandler == null)
            {
                _pictureChangedHandler = (s, ev) => LoadCurrentPicture();
                parent.BindingSource.CurrentChanged += _pictureChangedHandler;
            }
            if (_headerChangedHandler == null)
            {
                _headerChangedHandler = (s, ev) => RefreshProfileHeader();
                parent.BindingSource.CurrentChanged += _headerChangedHandler;
            }

            // Refresh immediately so the form reflects the current BindingSource row
            // (or new-employee mode) rather than whatever it last displayed.
            LoadCurrentPicture();
            RefreshProfileHeader();
            CheckIfNewEmployee();
        }

        // Called by frmMain when this form is being opened for a brand-new employee.
        // Sets new-employee mode DIRECTLY without querying BindingSource.Current —
        // querying Current is unreliable because the background DataGridView in
        // frmEmployee continuously re-syncs its selection back onto BindingSource,
        // and can reposition it away from the new Added row at any time.
        public void PrepareForNewEmployee()
        {
            _isNewEmployee        = true;
            pnlActions.Visible    = true;
            btnCancel.Visible     = true;
            btnSave.Text          = "💾  Spremi novog zaposlenika";
            lblProfileName.Text   = "New Employee";
            lblProfileTitle.Text  = "Fill in the details below and click Save";
            lblProfileStatus.Text = "○ New";
            lblProfileStatus.ForeColor = AppTheme.TextMuted;

            // Explicitly clear the picture box so a previously-displayed employee's
            // photo is not shown for the new (blank) employee record.
            // LoadCurrentPicture() returns early when _isNewEmployee is true, so it
            // cannot do this clearing — we must do it here directly.
            var old = pictureBoxPicture.Image;
            pictureBoxPicture.Image = null;
            old?.Dispose();
            pictureBoxPicture.Invalidate();
        }

        // ── Detect if the current row is a brand-new unsaved record ───
        // Called on Load and OnVisibleChanged (every time the form appears), but never
        // to drive the new-employee flow — use PrepareForNewEmployee() for that instead.
        private void CheckIfNewEmployee()
        {
            if (!(this.MdiParent is frmMain parent)) return;
            if (!(parent.BindingSource.Current is DataRowView row)) return;

            bool isNew = row.Row.RowState == DataRowState.Added;

            // Only activate new-employee mode here; never deactivate it.
            // Deactivation happens only on a successful save or explicit cancel.
            if (isNew) PrepareForNewEmployee();
        }

        // ── Data binding ──────────────────────────────────────────────
        private void BindControls()
        {
            if (!(this.MdiParent is frmMain parent)) return;

            var bs = parent.BindingSource;

            // Personal
            tbxFirstName.DataBindings.Add("Text", bs, "FirstName");
            tbxLastName.DataBindings.Add("Text",  bs, "LastName");
            tbxMiddleName.DataBindings.Add("Text", bs, "MiddleName");

            // DOB with null guard
            AddDateBinding(dtpDateOfBirth, bs, "DateOfBirth");

            // Gender
            var genderList = new[]
            {
                new { Text = "Male (Muško)",  Value = (object)true  },
                new { Text = "Female (Žensko)", Value = (object)false }
            };
            cboGender.DataSource    = genderList;
            cboGender.DisplayMember = "Text";
            cboGender.ValueMember   = "Value";
            cboGender.DataBindings.Add("SelectedValue", bs, "Gender");

            // Employment
            tbxJobTitle.DataBindings.Add("Text", bs, "JobTitle");
            AddDateBinding(dtpHireDate, bs, "HireDate");
            chkIsActive.DataBindings.Add("Checked", bs, "IsActive");

            // Contact
            tbxEmail.DataBindings.Add("Text",       bs, "Email");
            tbxPhoneNumber.DataBindings.Add("Text",  bs, "PhoneNumber");

            // Picture
            pictureBoxPicture.SizeMode = PictureBoxSizeMode.Zoom;
            _pictureChangedHandler = (s, ev) => LoadCurrentPicture();
            _headerChangedHandler  = (s, ev) => RefreshProfileHeader();
            bs.CurrentChanged += _pictureChangedHandler;
            LoadCurrentPicture();

            // Profile header updates
            bs.CurrentChanged += _headerChangedHandler;
            RefreshProfileHeader();
        }

        private static void AddDateBinding(DateTimePicker dtp,
            BindingSource bs, string field)
        {
            var b = new Binding("Value", bs, field, true);
            b.Format += (s, e) =>
            {
                if (e.Value == null || e.Value == DBNull.Value)
                    e.Value = new DateTime(2000, 1, 1);
            };
            b.Parse  += (s, e) =>
            {
                if (e.Value is DateTime dt && dt.Year > 9990)
                    e.Value = DBNull.Value;
            };
            dtp.DataBindings.Add(b);
        }

        // ── Profile header: photo + name + title ──────────────────────
        private void RefreshProfileHeader()
        {
            // When in new-employee mode the header is managed by PrepareForNewEmployee().
            // Returning here prevents CurrentChanged / OnVisibleChanged from overwriting it
            // with the previously selected employee's name — guarding the new-employee state.
            if (_isNewEmployee) return;

            if (!(this.MdiParent is frmMain parent)) return;
            if (!(parent.BindingSource.Current is DataRowView row)) return;

            string fn = row["FirstName"]?.ToString() ?? "";
            string ln = row["LastName"]?.ToString()  ?? "";
            string jt = row["JobTitle"]?.ToString()  ?? "";
            bool active = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

            string fullName = $"{fn} {ln}".Trim();
            lblProfileName.Text   = string.IsNullOrEmpty(fullName) ? "New Employee" : fullName;
            lblProfileTitle.Text  = string.IsNullOrEmpty(jt) ? "Fill in details below" : jt;
            lblProfileStatus.Text = active ? "● Active" : "○ Inactive";
            lblProfileStatus.ForeColor = active ? AppTheme.Success : AppTheme.TextMuted;
        }

        // ── Picture ───────────────────────────────────────────────────
        private void LoadCurrentPicture()
        {
            // No picture to load for a new unsaved employee.
            if (_isNewEmployee) return;

            if (!(this.MdiParent is frmMain parent)) return;
            if (!(parent.BindingSource.Current is DataRowView row)) return;

            // Dispose old image before replacing — prevents GDI+ handle leak
            var old = pictureBoxPicture.Image;
            pictureBoxPicture.Image = null;
            old?.Dispose();

            string fileName = row["Picture"]?.ToString();
            if (string.IsNullOrEmpty(fileName))
            {
                pictureBoxPicture.Invalidate();
                return;
            }

            string path = Path.Combine(Application.StartupPath, "EmployeePictures", fileName);
            if (!File.Exists(path))
            {
                pictureBoxPicture.Invalidate();
                return;
            }

            try
            {
                // Use new Bitmap(MemoryStream) — fully decodes all pixel data immediately
                // and keeps NO reference to the stream after construction.
                // Image.FromStream() with a disposed stream causes GDI+ to fall back to
                // the last valid render, which is why the previous employee's photo "stuck".
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new System.IO.MemoryStream(bytes))
                    pictureBoxPicture.Image = new Bitmap(ms);

                pictureBoxPicture.Invalidate();
            }
            catch { pictureBoxPicture.Invalidate(); }
        }

        private void btnSelectPicture_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;
            if (!(parent.BindingSource.Current is DataRowView row)) return;

            using (var dlg = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
                Title  = "Select Employee Photo"
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string folder = Path.Combine(Application.StartupPath, "EmployeePictures");
                    Directory.CreateDirectory(folder);

                    // Include EmployeeId in filename to prevent collisions between
                    // employees with the same name
                    string ext     = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                    int    empId   = Convert.ToInt32(row["EmployeeId"]);
                    string newName = $"emp_{empId}{ext}";
                    string dest    = Path.Combine(folder, newName);

                    File.Copy(dlg.FileName, dest, overwrite: true);

                    // Load the new image fully into memory BEFORE disposing the old one.
                    // This way, if Bitmap construction fails (corrupt file, OOM, etc.)
                    // the old image is preserved and the pictureBox is never left blank.
                    byte[] bytes = File.ReadAllBytes(dest);
                    Bitmap newBitmap;
                    using (var ms = new System.IO.MemoryStream(bytes))
                        newBitmap = new Bitmap(ms);

                    // Only now that we have the new image is it safe to replace the old one.
                    var old = pictureBoxPicture.Image;
                    pictureBoxPicture.Image = newBitmap;
                    old?.Dispose();

                    pictureBoxPicture.Invalidate();

                    // Persist the filename and auto-save so the picture is never lost
                    row["Picture"] = newName;
                    parent.BindingSource.EndEdit();
                    parent.SaveData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uploading picture:\n{ex.Message}", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ── Email validation ──────────────────────────────────────────
        /// <summary>
        /// Returns true when <paramref name="email"/> matches a basic but robust
        /// RFC 5322-style pattern: local-part @ domain.tld
        /// </summary>
        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email.Trim(),
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                RegexOptions.IgnoreCase);
        }

        // ── Validation ────────────────────────────────────────────────
        private bool ValidateEmployee()
        {
            errorProvider.Clear();
            bool valid = true;

            if (string.IsNullOrWhiteSpace(tbxFirstName.Text))
            {
                errorProvider.SetError(tbxFirstName, "First name is required");
                valid = false;
            }
            if (string.IsNullOrWhiteSpace(tbxLastName.Text))
            {
                errorProvider.SetError(tbxLastName, "Last name is required");
                valid = false;
            }
            if (!string.IsNullOrEmpty(tbxEmail.Text) && !IsValidEmail(tbxEmail.Text))
            {
                errorProvider.SetError(tbxEmail, "Invalid email address");
                valid = false;
            }

            return valid;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateEmployee()) return;

            if (this.MdiParent is frmMain parent)
            {
                parent.SaveData();

                // SaveData() catches its own exceptions and shows an error dialog,
                // then returns normally — so we must check whether the save actually
                // succeeded by inspecting the row state.  If the row is still Added,
                // the INSERT failed (e.g. NOT NULL constraint) and we must stay in
                // new-employee mode so the user can correct the data and retry.
                bool saveSucceeded =
                    !(parent.BindingSource.Current is DataRowView rv &&
                      rv.Row.RowState == DataRowState.Added);

                if (!saveSucceeded) return;   // keep form in new-employee mode

                _isNewEmployee    = false;
                pnlActions.Visible = false;
                btnCancel.Visible  = false;
                btnSave.Text       = "💾  Spremi promjene";
                parent.ReleasePositionLock();
                RefreshProfileHeader();

                MessageBox.Show(
                    $"Employee '{tbxFirstName.Text} {tbxLastName.Text}' saved successfully.",
                    "Employee Saved",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        // ── Cancel new employee ────────────────────────────────────────
        private void btnCancel_Click(object sender, EventArgs e)
        {
            var confirm = MessageBox.Show(
                "Discard this new employee and go back to the list?",
                "Discard New Employee",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            if (this.MdiParent is frmMain parent)
            {
                // Release the lock first so PositionChanged doesn't fire during removal.
                parent.ReleasePositionLock();

                // Remove ALL Added rows via the DataTable directly.
                // BindingSource.RemoveCurrent() only removes the CURRENT row, and after
                // ReleasePositionLock() the current row may already have shifted to a
                // real employee (DataGridView reasserting its selection).  Scanning the
                // DataTable by RowState is reliable regardless of position.
                DiscardAllAddedEmployeeRows(parent);

                _isNewEmployee = false;
                this.Hide();
            }
        }

        private void frmEmployeeDetails_FormClosing(object sender, FormClosingEventArgs e)
        {
            // If it's a new unsaved employee, prompt before hiding
            if (_isNewEmployee)
            {
                var result = MessageBox.Show(
                    "This new employee has not been saved. Discard changes?",
                    "Unsaved New Employee",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }

                // Discard the new row — release lock first (same reason as btnCancel).
                if (this.MdiParent is frmMain parent)
                {
                    parent.ReleasePositionLock();
                    DiscardAllAddedEmployeeRows(parent);
                }
                _isNewEmployee = false;
            }

            e.Cancel = true;
            // Unsubscribe CurrentChanged handlers so this form doesn't execute callbacks
            // when hidden — prevents ghost updates to invisible UI from other open forms
            if (this.MdiParent is frmMain p2)
            {
                if (_pictureChangedHandler != null) p2.BindingSource.CurrentChanged -= _pictureChangedHandler;
                if (_headerChangedHandler  != null) p2.BindingSource.CurrentChanged -= _headerChangedHandler;
                _pictureChangedHandler = null;
                _headerChangedHandler  = null;
            }
            this.Hide();
        }

        // ── Designer-generated members ──

        // ── Shared discard helper ─────────────────────────────────────────
        /// <summary>
        /// Removes every unsaved (DataRowState.Added) row from the Employee
        /// DataTable.  Called by both the Cancel button and FormClosing so the
        /// clean-up logic lives in exactly one place.
        ///
        /// We scan the DataTable directly instead of using
        /// BindingSource.RemoveCurrent() because after ReleasePositionLock()
        /// the BindingSource.Position may have already shifted to a real employee
        /// (DataGridView reasserting its selection), making RemoveCurrent()
        /// delete the wrong row or do nothing at all.
        /// </summary>
        private static void DiscardAllAddedEmployeeRows(frmMain parent)
        {
            var empTable = parent.DataSet.Tables["Employee"];
            for (int i = empTable.Rows.Count - 1; i >= 0; i--)
                if (empTable.Rows[i].RowState == DataRowState.Added)
                    empTable.Rows.Remove(empTable.Rows[i]);
        }

        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.errorProvider = new System.Windows.Forms.ErrorProvider(this.components);

            this.pnlProfileHeader   = new System.Windows.Forms.Panel();
            this.picProfilePhoto    = new System.Windows.Forms.PictureBox();
            this.lblProfileName     = new System.Windows.Forms.Label();
            this.lblProfileTitle    = new System.Windows.Forms.Label();
            this.lblProfileStatus   = new System.Windows.Forms.Label();

            this.pnlContent         = new System.Windows.Forms.Panel();

            this.grpPicture         = new System.Windows.Forms.GroupBox();
            this.pictureBoxPicture  = new System.Windows.Forms.PictureBox();
            this.btnSelectPicture   = new System.Windows.Forms.Button();

            this.grpPersonal        = new System.Windows.Forms.GroupBox();
            this.lblFirstName       = new System.Windows.Forms.Label();
            this.tbxFirstName       = new System.Windows.Forms.TextBox();
            this.lblLastName        = new System.Windows.Forms.Label();
            this.tbxLastName        = new System.Windows.Forms.TextBox();
            this.lblMiddleName      = new System.Windows.Forms.Label();
            this.tbxMiddleName      = new System.Windows.Forms.TextBox();
            this.lblDOB             = new System.Windows.Forms.Label();
            this.dtpDateOfBirth     = new System.Windows.Forms.DateTimePicker();
            this.lblGender          = new System.Windows.Forms.Label();
            this.cboGender          = new System.Windows.Forms.ComboBox();

            this.grpEmployment      = new System.Windows.Forms.GroupBox();
            this.lblJobTitle        = new System.Windows.Forms.Label();
            this.tbxJobTitle        = new System.Windows.Forms.TextBox();
            this.lblHireDate        = new System.Windows.Forms.Label();
            this.dtpHireDate        = new System.Windows.Forms.DateTimePicker();
            this.chkIsActive        = new System.Windows.Forms.CheckBox();

            this.grpContact         = new System.Windows.Forms.GroupBox();
            this.lblEmail           = new System.Windows.Forms.Label();
            this.tbxEmail           = new System.Windows.Forms.TextBox();
            this.lblPhone           = new System.Windows.Forms.Label();
            this.tbxPhoneNumber     = new System.Windows.Forms.TextBox();

            this.pnlActions         = new System.Windows.Forms.Panel();
            this.btnSave            = new System.Windows.Forms.Button();
            this.btnCancel          = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.picProfilePhoto)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPicture)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
            this.pnlProfileHeader.SuspendLayout();
            this.pnlContent.SuspendLayout();
            this.grpPicture.SuspendLayout();
            this.grpPersonal.SuspendLayout();
            this.grpEmployment.SuspendLayout();
            this.grpContact.SuspendLayout();
            this.pnlActions.SuspendLayout();
            this.SuspendLayout();

            // ── PROFILE HEADER ────────────────────────────────────────
            this.pnlProfileHeader.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlProfileHeader.Height    = 80;
            this.pnlProfileHeader.BackColor = AppTheme.Primary;
            this.pnlProfileHeader.Padding   = new System.Windows.Forms.Padding(16, 8, 16, 8);
            this.pnlProfileHeader.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.picProfilePhoto, this.lblProfileName,
                this.lblProfileTitle, this.lblProfileStatus });

            this.picProfilePhoto.Size        = new System.Drawing.Size(56, 56);
            this.picProfilePhoto.Location    = new System.Drawing.Point(16, 12);
            this.picProfilePhoto.SizeMode    = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picProfilePhoto.BackColor   = System.Drawing.Color.FromArgb(60, 100, 180);
            this.picProfilePhoto.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.picProfilePhoto.Anchor      = System.Windows.Forms.AnchorStyles.Left |
                                               System.Windows.Forms.AnchorStyles.Top;

            this.lblProfileName.AutoSize  = true;
            this.lblProfileName.Font      = AppTheme.FontH2;
            this.lblProfileName.ForeColor = System.Drawing.Color.White;
            this.lblProfileName.Location  = new System.Drawing.Point(84, 10);
            this.lblProfileName.Text      = "";
            this.lblProfileName.Anchor    = System.Windows.Forms.AnchorStyles.Left |
                                            System.Windows.Forms.AnchorStyles.Top;

            this.lblProfileTitle.AutoSize  = true;
            this.lblProfileTitle.Font      = AppTheme.FontBody;
            this.lblProfileTitle.ForeColor = System.Drawing.Color.FromArgb(186, 207, 255);
            this.lblProfileTitle.Location  = new System.Drawing.Point(86, 36);
            this.lblProfileTitle.Text      = "";
            this.lblProfileTitle.Anchor    = System.Windows.Forms.AnchorStyles.Left |
                                             System.Windows.Forms.AnchorStyles.Top;

            this.lblProfileStatus.AutoSize  = true;
            this.lblProfileStatus.Font      = AppTheme.FontBold;
            this.lblProfileStatus.ForeColor = AppTheme.Success;
            this.lblProfileStatus.Location  = new System.Drawing.Point(86, 56);
            this.lblProfileStatus.Text      = "";
            this.lblProfileStatus.Anchor    = System.Windows.Forms.AnchorStyles.Left |
                                              System.Windows.Forms.AnchorStyles.Top;

            // Hint label — tells user to use toolbar Save for changes
            var lblHint = new System.Windows.Forms.Label
            {
                Text      = "💡 Use the toolbar  Spremi  button to save changes",
                AutoSize  = true,
                Font      = AppTheme.FontSmall,
                ForeColor = System.Drawing.Color.FromArgb(186, 207, 255),
                Anchor    = System.Windows.Forms.AnchorStyles.Right | System.Windows.Forms.AnchorStyles.Top,
                Location  = new System.Drawing.Point(0, 0)
            };
            lblHint.Anchor = System.Windows.Forms.AnchorStyles.Right | System.Windows.Forms.AnchorStyles.Bottom;
            // Position it to the right — will be placed by Anchor at runtime
            this.pnlProfileHeader.Controls.Add(lblHint);
            lblHint.Location = new System.Drawing.Point(this.pnlProfileHeader.Width - 400, 54);

            // ── CONTENT PANEL ─────────────────────────────────────────
            this.pnlContent.Dock       = System.Windows.Forms.DockStyle.Fill;
            this.pnlContent.BackColor  = AppTheme.Surface;
            this.pnlContent.AutoScroll = true;
            this.pnlContent.Padding    = new System.Windows.Forms.Padding(10);

            // Outer responsive table: 3 columns
            // Col 0 (22%): Picture
            // Col 1 (39%): Personal
            // Col 2 (39%): right column (Employment top, Contact bottom)
            var tblOuter = new System.Windows.Forms.TableLayoutPanel
            {
                Dock        = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 3,
                RowCount    = 1,
                BackColor   = System.Drawing.Color.Transparent
            };
            tblOuter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 220f));
            tblOuter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 39f));
            tblOuter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 39f));
            tblOuter.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 100f));

            // Right column: Employment + Contact stacked
            var tblRight = new System.Windows.Forms.TableLayoutPanel
            {
                Dock        = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 1,
                RowCount    = 2,
                BackColor   = System.Drawing.Color.Transparent
            };
            tblRight.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 65f));
            tblRight.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 35f));

            // ── GroupBox: Picture ─────────────────────────────────────
            this.grpPicture.Text      = "Slika zaposlenika";
            this.grpPicture.Font      = AppTheme.FontBold;
            this.grpPicture.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpPicture.BackColor = AppTheme.White;
            this.grpPicture.Margin    = new System.Windows.Forms.Padding(0, 0, 6, 0);

            var tblPic = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 8),
                BackColor = AppTheme.White
            };
            tblPic.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblPic.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblPic.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));

            this.pictureBoxPicture.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.pictureBoxPicture.SizeMode    = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBoxPicture.BackColor   = System.Drawing.Color.FromArgb(224, 231, 255);
            this.pictureBoxPicture.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.pictureBoxPicture.Paint += (s, ev) =>
            {
                if (this.pictureBoxPicture.Image != null) return;
                // Draw a simple person silhouette as placeholder
                var g  = ev.Graphics;
                var rc = this.pictureBoxPicture.ClientRectangle;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var headColor = System.Drawing.Color.FromArgb(148, 163, 210);
                using (var br = new System.Drawing.SolidBrush(headColor))
                {
                    int cx = rc.Width / 2;
                    int r  = rc.Width / 6;
                    // Head circle
                    g.FillEllipse(br, cx - r, rc.Height / 4 - r, r * 2, r * 2);
                    // Body arc
                    int bw = (int)(r * 2.8f);
                    int bh = (int)(r * 1.6f);
                    g.FillEllipse(br, cx - bw / 2, rc.Height / 2 + r / 2, bw, bh);
                }
            };

            this.btnSelectPicture.Text      = "Odaberi sliku...";
            this.btnSelectPicture.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.btnSelectPicture.Height    = 32;
            this.btnSelectPicture.BackColor = AppTheme.Primary;
            this.btnSelectPicture.ForeColor = AppTheme.White;
            this.btnSelectPicture.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSelectPicture.Font      = AppTheme.FontBody;
            this.btnSelectPicture.FlatAppearance.BorderSize = 0;
            this.btnSelectPicture.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnSelectPicture.Click    += new System.EventHandler(this.btnSelectPicture_Click);

            tblPic.Controls.Add(this.pictureBoxPicture, 0, 0);
            tblPic.Controls.Add(this.btnSelectPicture,  0, 1);
            this.grpPicture.Controls.Add(tblPic);

            // ── GroupBox: Personal ────────────────────────────────────
            this.grpPersonal.Text      = "Personalni podaci";
            this.grpPersonal.Font      = AppTheme.FontBold;
            this.grpPersonal.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpPersonal.BackColor = AppTheme.White;
            this.grpPersonal.Margin    = new System.Windows.Forms.Padding(3, 0, 3, 0);

            var tblPersonal = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 2,
                AutoSize = true,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblPersonal.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 120f));
            tblPersonal.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            for (int i = 0; i < 5; i++)
                tblPersonal.RowStyles.Add(new System.Windows.Forms.RowStyle(
                    System.Windows.Forms.SizeType.Absolute, 36f));

            DesignerLabelStyle(this.lblFirstName,  "Ime:");
            DesignerLabelStyle(this.lblLastName,   "Prezime:");
            DesignerLabelStyle(this.lblMiddleName, "Srednje ime:");
            DesignerLabelStyle(this.lblDOB,        "Datum roj.:");
            DesignerLabelStyle(this.lblGender,     "Spol:");

            this.tbxFirstName.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxFirstName.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxFirstName.Font        = AppTheme.FontBody;
            this.tbxFirstName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.tbxLastName.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxLastName.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxLastName.Font        = AppTheme.FontBody;
            this.tbxLastName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.tbxMiddleName.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxMiddleName.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxMiddleName.Font        = AppTheme.FontBody;
            this.tbxMiddleName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.dtpDateOfBirth.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpDateOfBirth.Margin = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.dtpDateOfBirth.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDateOfBirth.Font   = AppTheme.FontBody;

            // ComboBox has a fixed intrinsic height — use Fill with Margin to centre it
            this.cboGender.Dock          = System.Windows.Forms.DockStyle.Fill;
            this.cboGender.Margin        = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.cboGender.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboGender.Font          = AppTheme.FontBody;
            this.cboGender.FlatStyle     = System.Windows.Forms.FlatStyle.Flat;

            tblPersonal.Controls.Add(this.lblFirstName,  0, 0); tblPersonal.Controls.Add(this.tbxFirstName,  1, 0);
            tblPersonal.Controls.Add(this.lblLastName,   0, 1); tblPersonal.Controls.Add(this.tbxLastName,   1, 1);
            tblPersonal.Controls.Add(this.lblMiddleName, 0, 2); tblPersonal.Controls.Add(this.tbxMiddleName, 1, 2);
            tblPersonal.Controls.Add(this.lblDOB,        0, 3); tblPersonal.Controls.Add(this.dtpDateOfBirth,1, 3);
            tblPersonal.Controls.Add(this.lblGender,     0, 4); tblPersonal.Controls.Add(this.cboGender,     1, 4);
            this.grpPersonal.Controls.Add(tblPersonal);

            // ── GroupBox: Employment ──────────────────────────────────
            this.grpEmployment.Text      = "Podaci o zaposlenju";
            this.grpEmployment.Font      = AppTheme.FontBold;
            this.grpEmployment.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpEmployment.BackColor = AppTheme.White;
            this.grpEmployment.Margin    = new System.Windows.Forms.Padding(3, 0, 0, 6);

            var tblEmploy = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 2,
                AutoSize = true,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblEmploy.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 120f));
            tblEmploy.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblEmploy.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));
            tblEmploy.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));
            tblEmploy.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));

            DesignerLabelStyle(this.lblJobTitle,  "Radno mjesto:");
            DesignerLabelStyle(this.lblHireDate,  "Datum zaposlenja:");

            this.tbxJobTitle.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxJobTitle.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxJobTitle.Font        = AppTheme.FontBody;
            this.tbxJobTitle.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.dtpHireDate.Dock   = System.Windows.Forms.DockStyle.Fill;
            this.dtpHireDate.Margin = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.dtpHireDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpHireDate.Font   = AppTheme.FontBody;

            this.chkIsActive.Text      = "Aktivan zaposlenik";
            this.chkIsActive.Font      = AppTheme.FontBody;
            this.chkIsActive.ForeColor = AppTheme.TextDark;
            this.chkIsActive.Anchor    = System.Windows.Forms.AnchorStyles.Left |
                                         System.Windows.Forms.AnchorStyles.Top;
            this.chkIsActive.AutoSize  = true;
            this.chkIsActive.Margin    = new System.Windows.Forms.Padding(0, 8, 0, 0);

            // Empty label placeholder for chkIsActive alignment
            var lblEmpty = new System.Windows.Forms.Label { Dock = System.Windows.Forms.DockStyle.Fill };

            tblEmploy.Controls.Add(this.lblJobTitle,  0, 0); tblEmploy.Controls.Add(this.tbxJobTitle,  1, 0);
            tblEmploy.Controls.Add(this.lblHireDate,  0, 1); tblEmploy.Controls.Add(this.dtpHireDate,  1, 1);
            tblEmploy.Controls.Add(lblEmpty,          0, 2); tblEmploy.Controls.Add(this.chkIsActive,  1, 2);
            this.grpEmployment.Controls.Add(tblEmploy);

            // ── GroupBox: Contact ─────────────────────────────────────
            this.grpContact.Text      = "Kontakt podaci";
            this.grpContact.Font      = AppTheme.FontBold;
            this.grpContact.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpContact.BackColor = AppTheme.White;
            this.grpContact.Margin    = new System.Windows.Forms.Padding(3, 0, 0, 0);

            var tblContact = new System.Windows.Forms.TableLayoutPanel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                ColumnCount = 2,
                AutoSize = true,
                Padding = new System.Windows.Forms.Padding(8, 4, 8, 4)
            };
            tblContact.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Absolute, 120f));
            tblContact.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblContact.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));
            tblContact.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 36f));

            DesignerLabelStyle(this.lblEmail, "Email:");
            DesignerLabelStyle(this.lblPhone, "Telefon:");

            this.tbxEmail.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxEmail.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxEmail.Font        = AppTheme.FontBody;
            this.tbxEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.tbxPhoneNumber.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxPhoneNumber.Margin      = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this.tbxPhoneNumber.Font        = AppTheme.FontBody;
            this.tbxPhoneNumber.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            tblContact.Controls.Add(this.lblEmail,       0, 0); tblContact.Controls.Add(this.tbxEmail,       1, 0);
            tblContact.Controls.Add(this.lblPhone,       0, 1); tblContact.Controls.Add(this.tbxPhoneNumber, 1, 1);
            this.grpContact.Controls.Add(tblContact);

            // Assemble right column
            tblRight.Controls.Add(this.grpEmployment, 0, 0);
            tblRight.Controls.Add(this.grpContact,    0, 1);

            // Assemble outer table
            tblOuter.Controls.Add(this.grpPicture,  0, 0);
            tblOuter.Controls.Add(this.grpPersonal, 1, 0);
            tblOuter.Controls.Add(tblRight,         2, 0);
            this.pnlContent.Controls.Add(tblOuter);

            // ── BOTTOM ACTIONS ────────────────────────────────────────
            // pnlActions is only visible when adding a NEW employee.
            // For existing employees, changes are saved via the main toolbar Spremi button.
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Bottom;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.pnlActions.Visible   = false;   // hidden by default; shown only for new employees
            this.pnlActions.Controls.Add(this.btnCancel);
            this.pnlActions.Controls.Add(this.btnSave);

            this.btnSave.Text      = "💾  Spremi promjene";
            this.btnSave.Location  = new System.Drawing.Point(16, 10);
            this.btnSave.Size      = new System.Drawing.Size(200, 32);
            this.btnSave.BackColor = AppTheme.Success;
            this.btnSave.ForeColor = AppTheme.White;
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Font      = AppTheme.FontBold;
            this.btnSave.FlatAppearance.BorderSize = 0;
            this.btnSave.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnSave.Click    += new System.EventHandler(this.btnSave_Click);

            this.btnCancel.Text      = "✕  Odustani";
            this.btnCancel.Location  = new System.Drawing.Point(226, 10);
            this.btnCancel.Size      = new System.Drawing.Size(130, 32);
            this.btnCancel.BackColor = System.Drawing.Color.FromArgb(220, 53, 69);
            this.btnCancel.ForeColor = AppTheme.White;
            this.btnCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCancel.Font      = AppTheme.FontBold;
            this.btnCancel.FlatAppearance.BorderSize = 0;
            this.btnCancel.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnCancel.Visible   = false;
            this.btnCancel.Click    += new System.EventHandler(this.btnCancel_Click);

            // ── frmEmployeeDetails ────────────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1100, 600);
            this.MinimumSize         = new System.Drawing.Size(800, 500);
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlActions);
            this.Controls.Add(this.pnlProfileHeader);
            this.Name        = "frmEmployeeDetails";
            this.Text        = "Detalji zaposlenika";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmEmployeeDetails_FormClosing);
            this.Load        += new System.EventHandler(this.frmEmployeeDetails_Load);

            ((System.ComponentModel.ISupportInitialize)(this.picProfilePhoto)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPicture)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
            this.pnlProfileHeader.ResumeLayout(false);
            this.pnlProfileHeader.PerformLayout();
            this.pnlContent.ResumeLayout(false);
            this.grpPicture.ResumeLayout(false);
            this.grpPersonal.ResumeLayout(false);
            this.grpPersonal.PerformLayout();
            this.grpEmployment.ResumeLayout(false);
            this.grpEmployment.PerformLayout();
            this.grpContact.ResumeLayout(false);
            this.grpContact.PerformLayout();
            this.pnlActions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        // ── Design-time helpers (must live outside InitializeComponent) ──
        private static void DesignerLabelStyle(System.Windows.Forms.Label l, string text)
        {
            l.Text      = text;
            l.AutoSize  = false;
            l.Dock      = System.Windows.Forms.DockStyle.Fill;
            l.Margin    = System.Windows.Forms.Padding.Empty;
            l.Font      = AppTheme.FontLabel;
            l.ForeColor = AppTheme.TextMid;
            l.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        }

        private System.Windows.Forms.Panel          pnlProfileHeader;
        private System.Windows.Forms.PictureBox     picProfilePhoto;
        private System.Windows.Forms.Label          lblProfileName;
        private System.Windows.Forms.Label          lblProfileTitle;
        private System.Windows.Forms.Label          lblProfileStatus;
        private System.Windows.Forms.Panel          pnlContent;
        private System.Windows.Forms.GroupBox       grpPicture;
        private System.Windows.Forms.PictureBox     pictureBoxPicture;
        private System.Windows.Forms.Button         btnSelectPicture;
        private System.Windows.Forms.GroupBox       grpPersonal;
        private System.Windows.Forms.Label          lblFirstName;
        private System.Windows.Forms.TextBox        tbxFirstName;
        private System.Windows.Forms.Label          lblLastName;
        private System.Windows.Forms.TextBox        tbxLastName;
        private System.Windows.Forms.Label          lblMiddleName;
        private System.Windows.Forms.TextBox        tbxMiddleName;
        private System.Windows.Forms.Label          lblDOB;
        private System.Windows.Forms.DateTimePicker dtpDateOfBirth;
        private System.Windows.Forms.Label          lblGender;
        private System.Windows.Forms.ComboBox       cboGender;
        private System.Windows.Forms.GroupBox       grpEmployment;
        private System.Windows.Forms.Label          lblJobTitle;
        private System.Windows.Forms.TextBox        tbxJobTitle;
        private System.Windows.Forms.Label          lblHireDate;
        private System.Windows.Forms.DateTimePicker dtpHireDate;
        private System.Windows.Forms.CheckBox       chkIsActive;
        private System.Windows.Forms.GroupBox       grpContact;
        private System.Windows.Forms.Label          lblEmail;
        private System.Windows.Forms.TextBox        tbxEmail;
        private System.Windows.Forms.Label          lblPhone;
        private System.Windows.Forms.TextBox        tbxPhoneNumber;
        private System.Windows.Forms.Panel          pnlActions;
        private System.Windows.Forms.Button         btnSave;
        private System.Windows.Forms.Button         btnCancel;
        private System.Windows.Forms.ErrorProvider  errorProvider;
}
}

