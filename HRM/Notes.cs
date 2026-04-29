using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HRM
{
    [System.ComponentModel.DesignerCategory("Code")]
    public class frmNotes : Form
    {

        private BindingSource _notesBS;
        private bool _loaded = false;

        public frmNotes()
        {
            InitializeComponent();
        }

        private void frmNotes_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            splitMain.Panel1MinSize = 200;
            splitMain.Panel2MinSize = 300;
            BindData();

            if (!_loaded)
            {
                splitMain.SizeChanged += (s, ev) => UpdateSplitter();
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

        private void BindData()
        {
            if (!(this.MdiParent is frmMain parent)) return;

            UiHelper.StyleGrid(dgvNotes, readOnly: true);
            dgvNotes.AutoGenerateColumns = false;
            dgvNotes.Columns.Clear();
            dgvNotes.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NoteId",     Visible = false });
            dgvNotes.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "EmployeeId", Visible = false });
            dgvNotes.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Subject", HeaderText = "Naslov bilješke",
                FillWeight = 180
            });
            dgvNotes.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "CreatedDate", HeaderText = "Kreirano",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm" },
                FillWeight = 90
            });
            dgvNotes.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "ModifiedDate", HeaderText = "Izmijenjeno",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm" },
                FillWeight = 90
            });

            _notesBS = new BindingSource();
            _notesBS.DataSource  = parent.BindingSource;
            _notesBS.DataMember  = "Employee_Notes";

            dgvNotes.DataSource = _notesBS;

            // Bind detail panel
            tbxSubject.DataBindings.Clear();
            tbxSubject.DataBindings.Add("Text", _notesBS, "Subject");
            tbxText.DataBindings.Clear();
            tbxText.DataBindings.Add("Text", _notesBS, "Text");

            // Employee name label
            lblEmployeeName.DataBindings.Clear();
            var nameBinding = new Binding("Text", parent.BindingSource, "FirstName", true);
            nameBinding.Format += (s, ev) =>
            {
                if (parent.BindingSource.Current is DataRowView row)
                {
                    string fn = row["FirstName"]?.ToString() ?? "";
                    string ln = row["LastName"]?.ToString()  ?? "";
                    ev.Value = $"Bilješke o zaposleniku: {fn} {ln}";
                }
            };
            lblEmployeeName.DataBindings.Add(nameBinding);

            // Character count update — subscribe only once
            if (!_loaded)
            {
                tbxText.TextChanged += (s, ev) =>
                {
                    lblCharCount.Text = $"{tbxText.Text.Length} znakova";
                };
            }

            // Timestamps — subscribe only once
            if (!_loaded)
                _notesBS.CurrentChanged += (s, ev) => RefreshTimestamps();

            RefreshTimestamps();
        }

        private void RefreshTimestamps()
        {
            if (_notesBS?.Current is DataRowView row)
            {
                string created  = row["CreatedDate"]  != DBNull.Value
                    ? Convert.ToDateTime(row["CreatedDate"]).ToString("dd.MM.yyyy HH:mm")
                    : "";
                string modified = row["ModifiedDate"] != DBNull.Value
                    ? Convert.ToDateTime(row["ModifiedDate"]).ToString("dd.MM.yyyy HH:mm")
                    : "—";
                lblTimestamps.Text = $"Kreirano: {created}   |   Izmijenjeno: {modified}";
            }
            else
            {
                lblTimestamps.Text = "";
            }
        }

        // ── Add new note ──────────────────────────────────────────────
        private void btnNewNote_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;

            _notesBS?.AddNew();

            // Stamp the current employee's ID onto the new row immediately.
            // Without this, EmployeeId is DBNull and the INSERT fails.
            if (_notesBS?.Current is DataRowView drv &&
                parent.BindingSource.Current is DataRowView empRow)
            {
                drv.Row["EmployeeId"] = empRow["EmployeeId"];
            }

            tbxSubject.Focus();
        }

        // ── Save note ────────────────────────────────────────────────
        private void btnSaveNote_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;

            if (string.IsNullOrWhiteSpace(tbxSubject.Text))
            {
                MessageBox.Show("Naslov bilješke je obavezan.", "Validacija",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbxSubject.Focus();
                return;
            }

            try
            {
                _notesBS.EndEdit();

                var dt = parent.DataSet.Tables["Note"];
                if (dt == null) return;

                // Get current employee ID to scope the save — prevents accidentally
                // saving another employee's pending notes at the same time
                int currentEmpId = 0;
                if (parent.BindingSource.Current is DataRowView empRow)
                    currentEmpId = Convert.ToInt32(empRow["EmployeeId"]);

                // Collect added/modified rows from the REAL table (not a detached copy).
                // GetChanges() returns a copy — assignments to it are lost on AcceptChanges().
                var addedRows    = dt.Rows.Cast<DataRow>()
                                     .Where(r => r.RowState == DataRowState.Added &&
                                                 Convert.ToInt32(r["EmployeeId"]) == currentEmpId)
                                     .ToList();
                var modifiedRows = dt.Rows.Cast<DataRow>()
                                     .Where(r => r.RowState == DataRowState.Modified &&
                                                 Convert.ToInt32(r["EmployeeId"]) == currentEmpId)
                                     .ToList();

                if (!addedRows.Any() && !modifiedRows.Any()) return;

                using (var conn = new SqlConnection(parent.ConnStr))
                {
                    conn.Open();

                    foreach (DataRow row in addedRows)
                    {
                        string sql = @"INSERT INTO dbo.Note (EmployeeId, Subject, Text, CreatedDate)
                                       VALUES (@EmpId, @Subject, @Text, GETDATE());
                                       SELECT SCOPE_IDENTITY();";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@EmpId",   row["EmployeeId"]);
                            cmd.Parameters.AddWithValue("@Subject", row["Subject"]);
                            cmd.Parameters.AddWithValue("@Text",    row["Text"] == DBNull.Value ? (object)DBNull.Value : row["Text"]);
                            var id = cmd.ExecuteScalar();
                            // Write into the real row — these are now visible after AcceptChanges()
                            row["NoteId"]      = Convert.ToInt32(id);
                            row["CreatedDate"] = DateTime.Now;
                        }
                    }

                    foreach (DataRow row in modifiedRows)
                    {
                        string sql = @"UPDATE dbo.Note
                                       SET Subject = @Subject, Text = @Text, ModifiedDate = GETDATE()
                                       WHERE NoteId = @NoteId";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Subject", row["Subject"]);
                            cmd.Parameters.AddWithValue("@Text",    row["Text"] == DBNull.Value ? (object)DBNull.Value : row["Text"]);
                            cmd.Parameters.AddWithValue("@NoteId",  row["NoteId"]);
                            cmd.ExecuteNonQuery();
                            // Write into the real row
                            row["ModifiedDate"] = DateTime.Now;
                        }
                    }
                }

                dt.AcceptChanges();
                RefreshTimestamps();
                MessageBox.Show("Bilješka je uspješno snimljena.", "Uspješno",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri snimanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── Delete note ──────────────────────────────────────────────
        private void btnDeleteNote_Click(object sender, EventArgs e)
        {
            if (!(this.MdiParent is frmMain parent)) return;
            if (!(_notesBS?.Current is DataRowView row)) return;

            // If the note hasn't been saved yet (temp negative ID), just cancel the edit
            object noteIdVal = row["NoteId"];
            bool isUnsaved = noteIdVal == DBNull.Value ||
                             (noteIdVal is int nid && nid < 0) ||
                             Convert.ToInt32(noteIdVal) < 0;

            if (isUnsaved)
            {
                _notesBS.CancelEdit();
                _notesBS.RemoveCurrent();
                return;
            }

            if (MessageBox.Show("Jeste li sigurni da želite obrisati ovu bilješku?",
                "Potvrda brisanja", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                int noteId = Convert.ToInt32(noteIdVal);
                using (var conn = new SqlConnection(parent.ConnStr))
                using (var cmd  = new SqlCommand("DELETE FROM dbo.Note WHERE NoteId=@Id", conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", noteId);
                    cmd.ExecuteNonQuery();
                }
                _notesBS.RemoveCurrent();
                parent.DataSet.Tables["Note"].AcceptChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Greška pri brisanju:\n{ex.Message}", "Greška",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void frmNotes_FormClosing(object sender, FormClosingEventArgs e)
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
            this.splitMain       = new System.Windows.Forms.SplitContainer();
            this.dgvNotes        = new System.Windows.Forms.DataGridView();
            this.pnlDetail       = new System.Windows.Forms.Panel();
            this.grpDetail       = new System.Windows.Forms.GroupBox();
            this.lblSubjectLbl   = new System.Windows.Forms.Label();
            this.tbxSubject      = new System.Windows.Forms.TextBox();
            this.lblTextLbl      = new System.Windows.Forms.Label();
            this.tbxText         = new System.Windows.Forms.TextBox();
            this.lblCharCount    = new System.Windows.Forms.Label();
            this.lblTimestamps   = new System.Windows.Forms.Label();
            this.pnlActions      = new System.Windows.Forms.Panel();
            this.btnNewNote      = new System.Windows.Forms.Button();
            this.btnSaveNote     = new System.Windows.Forms.Button();
            this.btnDeleteNote   = new System.Windows.Forms.Button();

            this.pnlHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvNotes)).BeginInit();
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
            this.lblEmployeeName.Text      = "Bilješke o zaposleniku";

            // ── SPLIT CONTAINER ───────────────────────────────────────
            this.splitMain.Dock             = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Orientation      = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterWidth    = 4;
            this.splitMain.BackColor        = AppTheme.BorderLight;
            this.splitMain.Panel1MinSize    = 100;
            this.splitMain.Panel2MinSize    = 100;

            this.splitMain.Panel1.Controls.Add(this.dgvNotes);
            this.splitMain.Panel1.BackColor = AppTheme.White;
            this.dgvNotes.Dock              = System.Windows.Forms.DockStyle.Fill;

            this.splitMain.Panel2.Controls.Add(this.pnlDetail);
            this.splitMain.Panel2.BackColor = AppTheme.Surface;

            // ── DETAIL PANEL ──────────────────────────────────────────
            this.pnlDetail.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetail.BackColor = AppTheme.Surface;
            this.pnlDetail.Padding   = new System.Windows.Forms.Padding(6);
            this.pnlDetail.Controls.Add(this.grpDetail);

            this.grpDetail.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.grpDetail.Text      = "Sadržaj bilješke";
            this.grpDetail.Font      = AppTheme.FontBold;
            this.grpDetail.BackColor = AppTheme.White;

            // ── TableLayoutPanel inside grpDetail ─────────────────────
            var tblNote = new System.Windows.Forms.TableLayoutPanel
            {
                Dock        = System.Windows.Forms.DockStyle.Fill,
                ColumnCount = 1,
                Padding     = new System.Windows.Forms.Padding(10, 6, 10, 6)
            };
            tblNote.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(
                System.Windows.Forms.SizeType.Percent, 100f));
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 22f));   // subject label
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 30f));   // subject textbox
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 22f));   // text label
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Percent, 100f));   // text box fills space
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 22f));   // char count
            tblNote.RowStyles.Add(new System.Windows.Forms.RowStyle(
                System.Windows.Forms.SizeType.Absolute, 22f));   // timestamps

            this.lblSubjectLbl.Text      = "Naslov:";
            this.lblSubjectLbl.AutoSize  = false;
            this.lblSubjectLbl.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblSubjectLbl.Font      = AppTheme.FontLabel;
            this.lblSubjectLbl.ForeColor = AppTheme.TextMid;
            this.lblSubjectLbl.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.tbxSubject.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxSubject.Font        = AppTheme.FontBody;
            this.tbxSubject.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.lblTextLbl.Text      = "Tekst bilješke:";
            this.lblTextLbl.AutoSize  = false;
            this.lblTextLbl.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblTextLbl.Font      = AppTheme.FontLabel;
            this.lblTextLbl.ForeColor = AppTheme.TextMid;
            this.lblTextLbl.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.tbxText.Dock        = System.Windows.Forms.DockStyle.Fill;
            this.tbxText.Multiline   = true;
            this.tbxText.ScrollBars  = System.Windows.Forms.ScrollBars.Vertical;
            this.tbxText.Font        = AppTheme.FontBody;
            this.tbxText.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.lblCharCount.AutoSize  = false;
            this.lblCharCount.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblCharCount.Font      = AppTheme.FontSmall;
            this.lblCharCount.ForeColor = AppTheme.TextMuted;
            this.lblCharCount.Text      = "0 znakova";
            this.lblCharCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.lblTimestamps.AutoSize  = false;
            this.lblTimestamps.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblTimestamps.Font      = AppTheme.FontSmall;
            this.lblTimestamps.ForeColor = AppTheme.TextMuted;
            this.lblTimestamps.Text      = "";
            this.lblTimestamps.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            tblNote.Controls.Add(this.lblSubjectLbl, 0, 0);
            tblNote.Controls.Add(this.tbxSubject,    0, 1);
            tblNote.Controls.Add(this.lblTextLbl,    0, 2);
            tblNote.Controls.Add(this.tbxText,       0, 3);
            tblNote.Controls.Add(this.lblCharCount,  0, 4);
            tblNote.Controls.Add(this.lblTimestamps, 0, 5);
            this.grpDetail.Controls.Add(tblNote);

            // ── ACTION PANEL ──────────────────────────────────────────
            this.pnlActions.Dock      = System.Windows.Forms.DockStyle.Top;
            this.pnlActions.Height    = 52;
            this.pnlActions.BackColor = AppTheme.White;
            this.pnlActions.Padding   = new System.Windows.Forms.Padding(12, 10, 12, 10);

            this.btnNewNote.Text      = "+ Nova bilješka";
            this.btnNewNote.Location  = new System.Drawing.Point(12, 10);
            this.btnNewNote.Size      = new System.Drawing.Size(130, 32);
            this.btnNewNote.BackColor = AppTheme.Primary;
            this.btnNewNote.ForeColor = AppTheme.White;
            this.btnNewNote.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNewNote.Font      = AppTheme.FontBold;
            this.btnNewNote.FlatAppearance.BorderSize = 0;
            this.btnNewNote.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnNewNote.Click    += new System.EventHandler(this.btnNewNote_Click);

            this.btnSaveNote.Text      = "💾 Spremi";
            this.btnSaveNote.Location  = new System.Drawing.Point(154, 10);
            this.btnSaveNote.Size      = new System.Drawing.Size(100, 32);
            this.btnSaveNote.BackColor = AppTheme.Success;
            this.btnSaveNote.ForeColor = AppTheme.White;
            this.btnSaveNote.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSaveNote.Font      = AppTheme.FontBold;
            this.btnSaveNote.FlatAppearance.BorderSize = 0;
            this.btnSaveNote.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnSaveNote.Click    += new System.EventHandler(this.btnSaveNote_Click);

            this.btnDeleteNote.Text      = "🗑 Obriši";
            this.btnDeleteNote.Location  = new System.Drawing.Point(266, 10);
            this.btnDeleteNote.Size      = new System.Drawing.Size(100, 32);
            this.btnDeleteNote.BackColor = AppTheme.Danger;
            this.btnDeleteNote.ForeColor = AppTheme.White;
            this.btnDeleteNote.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeleteNote.Font      = AppTheme.FontBold;
            this.btnDeleteNote.FlatAppearance.BorderSize = 0;
            this.btnDeleteNote.Cursor    = System.Windows.Forms.Cursors.Hand;
            this.btnDeleteNote.Click    += new System.EventHandler(this.btnDeleteNote_Click);

            this.pnlActions.Controls.AddRange(new System.Windows.Forms.Control[] {
                this.btnNewNote, this.btnSaveNote, this.btnDeleteNote });
            this.pnlDetail.Controls.Add(this.pnlActions);

            // ── frmNotes ──────────────────────────────────────────────
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor           = AppTheme.Surface;
            this.ClientSize          = new System.Drawing.Size(1000, 600);
            this.MinimumSize         = new System.Drawing.Size(700, 450);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlHeader);
            this.Name        = "frmNotes";
            this.Text        = "Bilješke o zaposleniku";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmNotes_FormClosing);
            this.Load        += new System.EventHandler(this.frmNotes_Load);

            this.pnlHeader.ResumeLayout(false);
            this.splitMain.SplitterDistance = 100;
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvNotes)).EndInit();
            this.pnlDetail.ResumeLayout(false);
            this.grpDetail.ResumeLayout(false);
            this.pnlActions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel          pnlHeader;
        private System.Windows.Forms.Label          lblEmployeeName;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.DataGridView   dgvNotes;
        private System.Windows.Forms.Panel          pnlDetail;
        private System.Windows.Forms.GroupBox       grpDetail;
        private System.Windows.Forms.Label          lblSubjectLbl;
        private System.Windows.Forms.TextBox        tbxSubject;
        private System.Windows.Forms.Label          lblTextLbl;
        private System.Windows.Forms.TextBox        tbxText;
        private System.Windows.Forms.Label          lblCharCount;
        private System.Windows.Forms.Label          lblTimestamps;
        private System.Windows.Forms.Panel          pnlActions;
        private System.Windows.Forms.Button         btnNewNote;
        private System.Windows.Forms.Button         btnSaveNote;
        private System.Windows.Forms.Button         btnDeleteNote;
}
}
