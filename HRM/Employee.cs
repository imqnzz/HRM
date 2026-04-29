using System;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HRM
{
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmEmployee : Form
    {

        public frmEmployee()
        {
            InitializeComponent();
        }

        private void frmEmployee_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            BindGrid();
        }

        private void BindGrid()
        {
            if (!(this.MdiParent is frmMain parent)) return;

            UiHelper.StyleGrid(dataGridView1, readOnly: true);

            // Remove all auto-generated columns; define only the ones we want
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.Columns.Clear();

            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "EmployeeId", HeaderText = "ID",
                Width = 50, FillWeight = 1, AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "LastName",  HeaderText = "Last Name",  FillWeight = 120
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "FirstName", HeaderText = "First Name", FillWeight = 100
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "JobTitle",  HeaderText = "Job Title",  FillWeight = 140
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Email",     HeaderText = "Email",      FillWeight = 160
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "PhoneNumber", HeaderText = "Phone",    FillWeight = 110
            });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "HireDate",  HeaderText = "Hire Date",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy" },
                FillWeight = 90
            });

            // Active status with colour
            var activeCol = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "IsActive", HeaderText = "Status", FillWeight = 70,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            dataGridView1.Columns.Add(activeCol);

            dataGridView1.DataSource = parent.BindingSource;

            // Format Active column
            dataGridView1.CellFormatting += (s, ev) =>
            {
                if (dataGridView1.Columns[ev.ColumnIndex]?.DataPropertyName == "IsActive" && ev.Value != null)
                {
                    bool active = Convert.ToBoolean(ev.Value);
                    ev.Value = active ? "● Active" : "○ Inactive";
                    ev.CellStyle.ForeColor = active ? AppTheme.Success : AppTheme.TextMuted;
                    ev.CellStyle.Font      = AppTheme.FontBold;
                    ev.FormattingApplied   = true;
                }
            };

            // Double-click navigates to details
            dataGridView1.CellDoubleClick += (s, ev) =>
            {
                if (ev.RowIndex < 0) return;
                OpenEmployeeDetails();
            };

            // Reposition buttons on resize
            this.Resize += (s, ev) => PositionButtons();
            PositionButtons();
        }

        // ── Button positioning (anchored to right of header) ──────────
        private void PositionButtons()
        {
            int right = pnlHeader.Width - 16;
            btnDeleteEmployee.Location = new Point(right - btnDeleteEmployee.Width, 12);
            btnNewEmployee.Location    = new Point(right - btnDeleteEmployee.Width - btnNewEmployee.Width - 10, 12);
        }

        // ── Open the details form for the currently selected employee ──
        private void OpenEmployeeDetails()
        {
            if (!(this.MdiParent is frmMain p)) return;
            // Use the tracked singleton — never create an independent instance here
            p.ShowEmployeeDetails();
        }

        // ── New Employee ───────────────────────────────────────────────
        private void btnNewEmployee_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;
            // Delegate entirely to the central StartNewEmployee() on frmMain so
            // the logic (cancel ghost rows, AddNew, show details first, etc.) is
            // in one place and both toolbar and list buttons behave identically.
            parent.StartNewEmployee();
        }

        // ── Delete Employee ────────────────────────────────────────────
        private void btnDeleteEmployee_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;

            if (parent.BindingSource.Current == null)
            {
                MessageBox.Show("Please select an employee to delete.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!(parent.BindingSource.Current is DataRowView row)) return;

            // If this is an unsaved new row, just cancel it — no DB work needed
            if (row.Row.RowState == DataRowState.Added)
            {
                parent.BindingSource.CancelEdit();
                parent.BindingSource.RemoveCurrent();
                return;
            }

            int    empId = Convert.ToInt32(row["EmployeeId"]);
            string name  = $"{row["FirstName"]} {row["LastName"]}".Trim();
            if (string.IsNullOrEmpty(name)) name = "(zaposlenik bez imena)";

            // Two-step confirmation — first step general, second step explicit warning
            var confirm = MessageBox.Show(
                $"Jeste li sigurni da želite trajno obrisati zaposlenika:\n\n" +
                $"  {name}\n\n" +
                $"⚠  Ova radnja će TRAJNO obrisati SVE podatke vezane uz ovog zaposlenika:\n" +
                $"     • Bilješke\n" +
                $"     • Izostanci / Odsustva\n" +
                $"     • Preporuke poslodavaca\n" +
                $"     • Evidencija radnog vremena\n\n" +
                $"Ova radnja se NE MOŽE poništiti!",
                "Potvrda brisanja zaposlenika",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);   // default = No for safety

            if (confirm != DialogResult.Yes) return;

            try
            {
                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();

                    // Wrap all deletes in a transaction so that a mid-way failure
                    // never leaves orphaned child rows in the database.
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // Delete in FK dependency order — children first, parent last.
                            // Table names are hard-coded constants, so string interpolation
                            // here carries no SQL-injection risk.
                            var tables = new[]
                            {
                                "dbo.Note",
                                "dbo.Absence",
                                "dbo.EmployerRecommendations",
                                "dbo.TimeManagement",
                                "dbo.Salary"
                            };

                            foreach (string table in tables)
                            {
                                using (var cmd = new SqlCommand(
                                    $"DELETE FROM {table} WHERE EmployeeId = @Id", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@Id", empId);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // Finally delete the employee record itself
                            using (var cmd = new SqlCommand(
                                "DELETE FROM dbo.Employee WHERE EmployeeId = @Id", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@Id", empId);
                                cmd.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            // Roll back so no partial deletes are committed
                            tx.Rollback();
                            throw;
                        }
                    }
                }

                // Refresh the in-memory DataSet to reflect the deletion
                parent.RefreshAllData();

                MessageBox.Show(
                    $"Zaposlenik  {name}  je uspješno obrisan zajedno sa svim vezanim podacima.",
                    "Brisanje uspješno",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri brisanju zaposlenika:\n{ex.Message}",
                    "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void frmEmployee_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }



        // ── Designer-generated members ──

        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.dataGridView1   = new System.Windows.Forms.DataGridView();
            this.pnlHeader       = new System.Windows.Forms.Panel();
            this.lblTitle        = new System.Windows.Forms.Label();
            this.lblSubtitle     = new System.Windows.Forms.Label();
            this.btnNewEmployee  = new System.Windows.Forms.Button();
            this.btnDeleteEmployee = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            this.pnlHeader.SuspendLayout();
            this.SuspendLayout();

            // pnlHeader
            this.pnlHeader.BackColor = AppTheme.Primary;
            this.pnlHeader.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Height    = 56;
            this.pnlHeader.Controls.Add(this.btnDeleteEmployee);
            this.pnlHeader.Controls.Add(this.btnNewEmployee);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);

            this.lblTitle.AutoSize  = true;
            this.lblTitle.Font      = AppTheme.FontH2;
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location  = new System.Drawing.Point(20, 8);
            this.lblTitle.Text      = "Zaposlenici";

            this.lblSubtitle.AutoSize  = true;
            this.lblSubtitle.Font      = AppTheme.FontSmall;
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(186, 207, 255);
            this.lblSubtitle.Location  = new System.Drawing.Point(20, 34);
            this.lblSubtitle.Text      = "Double-click a row to open employee details · Use buttons to add or remove employees";

            // btnNewEmployee
            this.btnNewEmployee.Text      = "➕  Novi zaposlenik";
            this.btnNewEmployee.Anchor    = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.btnNewEmployee.Size      = new System.Drawing.Size(160, 32);
            this.btnNewEmployee.Location  = new System.Drawing.Point(0, 12);
            this.btnNewEmployee.BackColor = AppTheme.Success;
            this.btnNewEmployee.ForeColor = System.Drawing.Color.White;
            this.btnNewEmployee.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNewEmployee.Font      = AppTheme.FontBold;
            this.btnNewEmployee.FlatAppearance.BorderSize = 0;
            this.btnNewEmployee.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnNewEmployee.Click    += new System.EventHandler(this.btnNewEmployee_Click);

            // btnDeleteEmployee
            this.btnDeleteEmployee.Text      = "🗑  Obriši zaposlenika";
            this.btnDeleteEmployee.Anchor    = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.btnDeleteEmployee.Size      = new System.Drawing.Size(170, 32);
            this.btnDeleteEmployee.Location  = new System.Drawing.Point(0, 12);
            this.btnDeleteEmployee.BackColor = System.Drawing.Color.FromArgb(220, 53, 69);
            this.btnDeleteEmployee.ForeColor = System.Drawing.Color.White;
            this.btnDeleteEmployee.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeleteEmployee.Font      = AppTheme.FontBold;
            this.btnDeleteEmployee.FlatAppearance.BorderSize = 0;
            this.btnDeleteEmployee.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnDeleteEmployee.Click    += new System.EventHandler(this.btnDeleteEmployee_Click);

            // dataGridView1
            this.dataGridView1.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.dataGridView1.Location  = new System.Drawing.Point(0, 56);
            this.dataGridView1.Name      = "dataGridView1";
            this.dataGridView1.TabIndex  = 0;

            // frmEmployee
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(900, 500);
            this.MinimumSize         = new System.Drawing.Size(700, 400);
            this.Controls.Add(this.dataGridView1);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmEmployee";
            this.Text        = "Zaposlenici";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmEmployee_FormClosing);
            this.Load        += new System.EventHandler(this.frmEmployee_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Panel        pnlHeader;
        private System.Windows.Forms.Label        lblTitle;
        private System.Windows.Forms.Label        lblSubtitle;
        private System.Windows.Forms.Button       btnNewEmployee;
        private System.Windows.Forms.Button       btnDeleteEmployee;
}
}

