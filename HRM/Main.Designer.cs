namespace HRM
{
    partial class frmMain
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources =
                new System.ComponentModel.ComponentResourceManager(typeof(frmMain));

            this.menuStrip1              = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem   = new System.Windows.Forms.ToolStripMenuItem();
            this.saveAllToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.miRefresh               = new System.Windows.Forms.ToolStripMenuItem();
            this.hRMToolStripMenuItem    = new System.Windows.Forms.ToolStripMenuItem();
            this.miZaposleni             = new System.Windows.Forms.ToolStripMenuItem();
            this.miIzostanci             = new System.Windows.Forms.ToolStripMenuItem();

            this.toolStrip1         = new System.Windows.Forms.ToolStrip();
            this.btnEmployee        = new System.Windows.Forms.ToolStripButton();
            this.btnEmployeeDetails = new System.Windows.Forms.ToolStripButton();
            this.btnNotes           = new System.Windows.Forms.ToolStripButton();
            this.btnAbsence         = new System.Windows.Forms.ToolStripButton();
            this.btnRecommendations = new System.Windows.Forms.ToolStripButton();
            this.btnTimeManagement  = new System.Windows.Forms.ToolStripButton();
            this.btnSalary          = new System.Windows.Forms.ToolStripButton();
            this.toolStripSep1      = new System.Windows.Forms.ToolStripSeparator();
            this.btnNewEmployee     = new System.Windows.Forms.ToolStripButton();
            this.btnSave            = new System.Windows.Forms.ToolStripButton();
            this.btnRefresh         = new System.Windows.Forms.ToolStripButton();
            this.toolStripSep2      = new System.Windows.Forms.ToolStripSeparator();
            this.toolStripSepCompany = new System.Windows.Forms.ToolStripSeparator();
            this.lblSearch          = new System.Windows.Forms.ToolStripLabel();
            this.lblCompanyName     = new System.Windows.Forms.ToolStripLabel();
            this.txtSearch          = new System.Windows.Forms.ToolStripTextBox();
            this.btnSearch          = new System.Windows.Forms.ToolStripButton();
            this.btnClearSearch     = new System.Windows.Forms.ToolStripButton();

            this.bindingNavigator1          = new System.Windows.Forms.BindingNavigator(this.components);
            this.bindingNavigatorMoveFirstItem    = new System.Windows.Forms.ToolStripButton();
            this.bindingNavigatorMovePreviousItem = new System.Windows.Forms.ToolStripButton();
            this.bindingNavigatorSeparator        = new System.Windows.Forms.ToolStripSeparator();
            this.bindingNavigatorPositionItem     = new System.Windows.Forms.ToolStripTextBox();
            this.bindingNavigatorCountItem        = new System.Windows.Forms.ToolStripLabel();
            this.bindingNavigatorSeparator1       = new System.Windows.Forms.ToolStripSeparator();
            this.bindingNavigatorMoveNextItem     = new System.Windows.Forms.ToolStripButton();
            this.bindingNavigatorMoveLastItem     = new System.Windows.Forms.ToolStripButton();
            this.bindingNavigatorSeparator2       = new System.Windows.Forms.ToolStripSeparator();
            this.bindingNavigatorAddNewItem       = new System.Windows.Forms.ToolStripButton();
            this.bindingNavigatorDeleteItem       = new System.Windows.Forms.ToolStripButton();

            this.statusStrip1   = new System.Windows.Forms.StatusStrip();
            this.statusRecord   = new System.Windows.Forms.ToolStripStatusLabel();
            this.statusSpring   = new System.Windows.Forms.ToolStripStatusLabel();
            this.statusInfo     = new System.Windows.Forms.ToolStripStatusLabel();

            this.miPreporuke               = new System.Windows.Forms.ToolStripMenuItem();
            this.miTimeManagement          = new System.Windows.Forms.ToolStripMenuItem();
            this.miSalary                  = new System.Windows.Forms.ToolStripMenuItem();

            this.menuStrip1.SuspendLayout();
            this.toolStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.bindingNavigator1)).BeginInit();
            this.bindingNavigator1.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();

            // ── menuStrip1 ──
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.fileToolStripMenuItem, this.hRMToolStripMenuItem });
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name     = "menuStrip1";
            this.menuStrip1.Size     = new System.Drawing.Size(800, 24);
            this.menuStrip1.TabIndex = 0;

            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.saveAllToolStripMenuItem, this.miRefresh });
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Text = "File";
            this.fileToolStripMenuItem.ForeColor = System.Drawing.Color.White;

            this.saveAllToolStripMenuItem.Name = "saveAllToolStripMenuItem";
            this.saveAllToolStripMenuItem.Text = "Save All  (Ctrl+S)";
            this.saveAllToolStripMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            this.saveAllToolStripMenuItem.Click += new System.EventHandler(this.saveAllToolStripMenuItem_Click);

            this.miRefresh.Name = "miRefresh";
            this.miRefresh.Text = "Refresh Data  (F5)";
            this.miRefresh.ShortcutKeys = System.Windows.Forms.Keys.F5;
            this.miRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            this.hRMToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.miZaposleni, this.miIzostanci, this.miPreporuke, this.miTimeManagement, this.miSalary });
            this.hRMToolStripMenuItem.Name = "hRMToolStripMenuItem";
            this.hRMToolStripMenuItem.Text = "HRM";
            this.hRMToolStripMenuItem.ForeColor = System.Drawing.Color.White;

            this.miZaposleni.Name  = "miZaposleni";
            this.miZaposleni.Text  = "Zaposlenici";
            this.miZaposleni.Click += new System.EventHandler(this.miZaposleni_Click);

            this.miIzostanci.Name  = "miIzostanci";
            this.miIzostanci.Text  = "Izostanci / Odsustva";
            this.miIzostanci.Click += new System.EventHandler(this.miIzostanci_Click);

            this.miPreporuke.Name  = "miPreporuke";
            this.miPreporuke.Text  = "Preporuke poslodavaca";
            this.miPreporuke.Click += new System.EventHandler(this.miPreporuke_Click);

            this.miTimeManagement.Name  = "miTimeManagement";
            this.miTimeManagement.Text  = "Evidencija radnog vremena";
            this.miTimeManagement.Click += new System.EventHandler(this.miTimeManagement_Click);

            this.miSalary.Name  = "miSalary";
            this.miSalary.Text  = "Plate";
            this.miSalary.Click += new System.EventHandler(this.miSalary_Click);

            // ── toolStrip1 ──
            this.toolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.toolStrip1.ImageScalingSize = new System.Drawing.Size(36, 36);
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.lblCompanyName, this.toolStripSepCompany,
                this.btnEmployee, this.btnEmployeeDetails,
                this.btnNotes, this.btnAbsence, this.btnRecommendations, this.btnTimeManagement, this.btnSalary,
                this.toolStripSep1,
                this.btnNewEmployee,
                this.btnSave, this.btnRefresh,
                this.toolStripSep2,
                this.lblSearch, this.txtSearch,
                this.btnSearch, this.btnClearSearch });
            this.toolStrip1.Location = new System.Drawing.Point(0, 24);
            this.toolStrip1.Name     = "toolStrip1";
            this.toolStrip1.Padding  = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.toolStrip1.Size     = new System.Drawing.Size(800, 62);
            this.toolStrip1.TabIndex = 1;

            // btnEmployee
            this.btnEmployee.Image = ((System.Drawing.Image)(resources.GetObject("btnEmployee.Image")));
            this.btnEmployee.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnEmployee.Name                  = "btnEmployee";
            this.btnEmployee.Text                  = "Zaposlenici";
            this.btnEmployee.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnEmployee.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnEmployee.ToolTipText            = "Employee List";
            this.btnEmployee.Click += new System.EventHandler(this.btnEmployee_Click);

            // btnEmployeeDetails
            this.btnEmployeeDetails.Image = ((System.Drawing.Image)(resources.GetObject("btnEmployeeDetails.Image")));
            this.btnEmployeeDetails.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnEmployeeDetails.Name                  = "btnEmployeeDetails";
            this.btnEmployeeDetails.Text                  = "Zaposlenik";
            this.btnEmployeeDetails.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnEmployeeDetails.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnEmployeeDetails.ToolTipText            = "Employee Details";
            this.btnEmployeeDetails.Click += new System.EventHandler(this.btnEmployeeDetails_Click);

            // btnNotes
            this.btnNotes.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButton3.Image")));
            this.btnNotes.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnNotes.Name                  = "btnNotes";
            this.btnNotes.Text                  = "Bilješke";
            this.btnNotes.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnNotes.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnNotes.ToolTipText            = "Employee Notes";
            this.btnNotes.Click += new System.EventHandler(this.btnNotes_Click);

            // btnAbsence
            this.btnAbsence.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButton4.Image")));
            this.btnAbsence.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnAbsence.Name                  = "btnAbsence";
            this.btnAbsence.Text                  = "Izostanci";
            this.btnAbsence.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnAbsence.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnAbsence.ToolTipText            = "Absences / Leave";
            this.btnAbsence.Click += new System.EventHandler(this.btnAbsence_Click);

            // btnRecommendations
            this.btnRecommendations.Image                  = ((System.Drawing.Image)(resources.GetObject("btnRecommendations.Image")));
            this.btnRecommendations.ImageTransparentColor  = System.Drawing.Color.Magenta;
            this.btnRecommendations.Name                   = "btnRecommendations";
            this.btnRecommendations.Text                   = "Preporuke";
            this.btnRecommendations.Padding                = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRecommendations.TextImageRelation       = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnRecommendations.ToolTipText            = "Employer Recommendations";
            this.btnRecommendations.ForeColor              = System.Drawing.Color.White;
            this.btnRecommendations.Click                 += new System.EventHandler(this.btnRecommendations_Click);

            // btnTimeManagement
            this.btnTimeManagement.Image                  = ((System.Drawing.Image)(resources.GetObject("btnTimeManagement.Image")));
            this.btnTimeManagement.ImageTransparentColor  = System.Drawing.Color.Magenta;
            this.btnTimeManagement.Name                   = "btnTimeManagement";
            this.btnTimeManagement.Text                   = "Radno vrijeme";
            this.btnTimeManagement.Padding                = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnTimeManagement.TextImageRelation       = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnTimeManagement.ToolTipText            = "Time Management — Working Hours & Overtime";
            this.btnTimeManagement.ForeColor              = System.Drawing.Color.White;
            this.btnTimeManagement.Click                 += new System.EventHandler(this.btnTimeManagement_Click);

            // btnSalary
            this.btnSalary.Image                  = ((System.Drawing.Image)(resources.GetObject("btnSalary.Image")));
            this.btnSalary.ImageTransparentColor  = System.Drawing.Color.Magenta;
            this.btnSalary.Name                   = "btnSalary";
            this.btnSalary.Text                   = "Plate";
            this.btnSalary.Padding                = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnSalary.TextImageRelation       = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnSalary.ToolTipText            = "Evidencija plata";
            this.btnSalary.ForeColor              = System.Drawing.Color.White;
            this.btnSalary.Click                 += new System.EventHandler(this.btnSalary_Click);

            // separators
            this.toolStripSep1.Name = "toolStripSep1";
            this.toolStripSep2.Name = "toolStripSep2";
            this.toolStripSepCompany.Name = "toolStripSepCompany";

            // lblCompanyName — loaded from App.config CompanyName key in frmMain_Load
            this.lblCompanyName.Name      = "lblCompanyName";
            this.lblCompanyName.Text      = "HRM";
            this.lblCompanyName.Font      = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblCompanyName.ForeColor = System.Drawing.Color.White;
            this.lblCompanyName.Padding   = new System.Windows.Forms.Padding(8, 0, 8, 0);

            // btnNewEmployee
            this.btnNewEmployee.Image                  = ((System.Drawing.Image)(resources.GetObject("btnNewEmployee.Image")));
            this.btnNewEmployee.ImageTransparentColor  = System.Drawing.Color.Magenta;
            this.btnNewEmployee.Name                   = "btnNewEmployee";
            this.btnNewEmployee.Text                   = "Novi zaposlenik";
            this.btnNewEmployee.Padding                = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnNewEmployee.TextImageRelation       = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnNewEmployee.ToolTipText            = "Add New Employee";
            this.btnNewEmployee.ForeColor              = System.Drawing.Color.FromArgb(134, 239, 172);
            this.btnNewEmployee.Click += new System.EventHandler(this.btnNewEmployee_Click);

            // btnSave
            this.btnSave.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButton5.Image")));
            this.btnSave.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnSave.Name                  = "btnSave";
            this.btnSave.Text                  = "Spremi";
            this.btnSave.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnSave.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnSave.ToolTipText            = "Save All (Ctrl+S)";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);

            // btnRefresh
            this.btnRefresh.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButton6.Image")));
            this.btnRefresh.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.btnRefresh.Name                  = "btnRefresh";
            this.btnRefresh.Text                  = "Osvježi";
            this.btnRefresh.Padding               = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRefresh.TextImageRelation      = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.btnRefresh.ToolTipText            = "Refresh Data (F5)";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            // Search
            this.lblSearch.Name = "lblSearch";
            this.lblSearch.Text = "Pretraga:";
            this.lblSearch.ForeColor = System.Drawing.Color.White;

            this.txtSearch.Name            = "txtSearch";
            this.txtSearch.Size            = new System.Drawing.Size(160, 23);
            this.txtSearch.ToolTipText     = "Search by name, job title or email (Enter to search, Esc to clear)";
            this.txtSearch.KeyDown        += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);

            this.btnSearch.DisplayStyle        = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnSearch.Name                = "btnSearch";
            this.btnSearch.Text                = "🔍";
            this.btnSearch.ToolTipText         = "Search";
            this.btnSearch.Click              += new System.EventHandler(this.btnSearch_Click);

            this.btnClearSearch.DisplayStyle   = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnClearSearch.Name           = "btnClearSearch";
            this.btnClearSearch.Text           = "✕";
            this.btnClearSearch.ToolTipText    = "Clear Search";
            this.btnClearSearch.Click         += new System.EventHandler(this.btnClearSearch_Click);

            // ── BindingNavigator ──
            this.bindingNavigator1.AddNewItem    = this.bindingNavigatorAddNewItem;
            this.bindingNavigator1.CountItem     = this.bindingNavigatorCountItem;
            this.bindingNavigator1.DeleteItem    = this.bindingNavigatorDeleteItem;
            this.bindingNavigator1.MoveFirstItem    = this.bindingNavigatorMoveFirstItem;
            this.bindingNavigator1.MoveLastItem     = this.bindingNavigatorMoveLastItem;
            this.bindingNavigator1.MoveNextItem     = this.bindingNavigatorMoveNextItem;
            this.bindingNavigator1.MovePreviousItem = this.bindingNavigatorMovePreviousItem;
            this.bindingNavigator1.PositionItem     = this.bindingNavigatorPositionItem;
            this.bindingNavigator1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.bindingNavigatorMoveFirstItem,
                this.bindingNavigatorMovePreviousItem,
                this.bindingNavigatorSeparator,
                this.bindingNavigatorPositionItem,
                this.bindingNavigatorCountItem,
                this.bindingNavigatorSeparator1,
                this.bindingNavigatorMoveNextItem,
                this.bindingNavigatorMoveLastItem,
                this.bindingNavigatorSeparator2,
                this.bindingNavigatorAddNewItem,
                this.bindingNavigatorDeleteItem });
            this.bindingNavigator1.Dock     = System.Windows.Forms.DockStyle.Top;
            this.bindingNavigator1.Name     = "bindingNavigator1";
            this.bindingNavigator1.Size     = new System.Drawing.Size(800, 25);
            this.bindingNavigator1.TabIndex = 2;

            this.bindingNavigatorMoveFirstItem.DisplayStyle    = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorMoveFirstItem.Image           = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorMoveFirstItem.Image")));
            this.bindingNavigatorMoveFirstItem.Name            = "bindingNavigatorMoveFirstItem";
            this.bindingNavigatorMoveFirstItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorMoveFirstItem.Text            = "Move first";

            this.bindingNavigatorMovePreviousItem.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorMovePreviousItem.Image        = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorMovePreviousItem.Image")));
            this.bindingNavigatorMovePreviousItem.Name         = "bindingNavigatorMovePreviousItem";
            this.bindingNavigatorMovePreviousItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorMovePreviousItem.Text         = "Move previous";

            this.bindingNavigatorSeparator.Name  = "bindingNavigatorSeparator";

            this.bindingNavigatorPositionItem.AccessibleName = "Position";
            this.bindingNavigatorPositionItem.AutoSize       = false;
            this.bindingNavigatorPositionItem.Font           = new System.Drawing.Font("Segoe UI", 9F);
            this.bindingNavigatorPositionItem.Name           = "bindingNavigatorPositionItem";
            this.bindingNavigatorPositionItem.Size           = new System.Drawing.Size(50, 23);
            this.bindingNavigatorPositionItem.Text           = "0";
            this.bindingNavigatorPositionItem.ToolTipText    = "Current position";

            this.bindingNavigatorCountItem.Name         = "bindingNavigatorCountItem";
            this.bindingNavigatorCountItem.Text         = "of {0}";
            this.bindingNavigatorCountItem.ToolTipText  = "Total number of items";

            this.bindingNavigatorSeparator1.Name = "bindingNavigatorSeparator1";

            this.bindingNavigatorMoveNextItem.DisplayStyle    = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorMoveNextItem.Image           = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorMoveNextItem.Image")));
            this.bindingNavigatorMoveNextItem.Name            = "bindingNavigatorMoveNextItem";
            this.bindingNavigatorMoveNextItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorMoveNextItem.Text            = "Move next";

            this.bindingNavigatorMoveLastItem.DisplayStyle    = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorMoveLastItem.Image           = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorMoveLastItem.Image")));
            this.bindingNavigatorMoveLastItem.Name            = "bindingNavigatorMoveLastItem";
            this.bindingNavigatorMoveLastItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorMoveLastItem.Text            = "Move last";

            this.bindingNavigatorSeparator2.Name = "bindingNavigatorSeparator2";

            this.bindingNavigatorAddNewItem.DisplayStyle  = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorAddNewItem.Image         = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorAddNewItem.Image")));
            this.bindingNavigatorAddNewItem.Name          = "bindingNavigatorAddNewItem";
            this.bindingNavigatorAddNewItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorAddNewItem.Text          = "Add new";

            this.bindingNavigatorDeleteItem.DisplayStyle  = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.bindingNavigatorDeleteItem.Image         = ((System.Drawing.Image)(resources.GetObject("bindingNavigatorDeleteItem.Image")));
            this.bindingNavigatorDeleteItem.Name          = "bindingNavigatorDeleteItem";
            this.bindingNavigatorDeleteItem.RightToLeftAutoMirrorImage = true;
            this.bindingNavigatorDeleteItem.Text          = "Delete";

            // ── StatusStrip ──
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.statusRecord, this.statusSpring, this.statusInfo });
            this.statusStrip1.Dock     = System.Windows.Forms.DockStyle.Bottom;
            this.statusStrip1.Name     = "statusStrip1";
            this.statusStrip1.Size     = new System.Drawing.Size(800, 22);
            this.statusStrip1.TabIndex = 3;

            this.statusRecord.Name      = "StatusRecord";
            this.statusRecord.Text      = "Ready";
            this.statusRecord.ForeColor = System.Drawing.Color.White;

            this.statusSpring.Name   = "statusSpring";
            this.statusSpring.Spring = true;

            this.statusInfo.Name      = "StatusInfo";
            this.statusInfo.Text      = "● Saved";
            this.statusInfo.ForeColor = System.Drawing.Color.FromArgb(134, 239, 172);

            // ── frmMain ──
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize          = new System.Drawing.Size(800, 450);
            this.MinimumSize         = new System.Drawing.Size(900, 500);
            this.Controls.Add(this.bindingNavigator1);
            this.Controls.Add(this.toolStrip1);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.menuStrip1);
            this.IsMdiContainer  = true;
            this.MainMenuStrip   = this.menuStrip1;
            this.Name            = "frmMain";
            this.Icon            = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text            = "HRM — Human Resources Management";
            this.WindowState     = System.Windows.Forms.FormWindowState.Maximized;
            this.Load           += new System.EventHandler(this.frmMain_Load);
            this.Shown          += new System.EventHandler(this.frmMain_Shown);
            this.FormClosing    += new System.Windows.Forms.FormClosingEventHandler(this.frmMain_FormClosing);

            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.bindingNavigator1)).EndInit();
            this.bindingNavigator1.ResumeLayout(false);
            this.bindingNavigator1.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        // ── Field declarations ──
        private System.Windows.Forms.MenuStrip    menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveAllToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem miRefresh;
        private System.Windows.Forms.ToolStripMenuItem hRMToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem miZaposleni;
        private System.Windows.Forms.ToolStripMenuItem miIzostanci;
        private System.Windows.Forms.ToolStripMenuItem miPreporuke;
        private System.Windows.Forms.ToolStripMenuItem miTimeManagement;
        private System.Windows.Forms.ToolStripMenuItem miSalary;

        private System.Windows.Forms.ToolStrip    toolStrip1;
        private System.Windows.Forms.ToolStripButton btnEmployee;
        private System.Windows.Forms.ToolStripButton btnEmployeeDetails;
        private System.Windows.Forms.ToolStripButton btnNotes;
        private System.Windows.Forms.ToolStripButton btnAbsence;
        private System.Windows.Forms.ToolStripButton btnRecommendations;
        private System.Windows.Forms.ToolStripButton btnTimeManagement;
        private System.Windows.Forms.ToolStripButton btnSalary;
        private System.Windows.Forms.ToolStripSeparator toolStripSep1;
        private System.Windows.Forms.ToolStripSeparator toolStripSep2;
        private System.Windows.Forms.ToolStripSeparator toolStripSepCompany;
        private System.Windows.Forms.ToolStripLabel     lblCompanyName;
        private System.Windows.Forms.ToolStripButton btnNewEmployee;
        private System.Windows.Forms.ToolStripButton btnSave;
        private System.Windows.Forms.ToolStripButton btnRefresh;
        private System.Windows.Forms.ToolStripLabel  lblSearch;
        private System.Windows.Forms.ToolStripTextBox txtSearch;
        private System.Windows.Forms.ToolStripButton  btnSearch;
        private System.Windows.Forms.ToolStripButton  btnClearSearch;

        private System.Windows.Forms.BindingNavigator bindingNavigator1;
        private System.Windows.Forms.ToolStripButton bindingNavigatorMoveFirstItem;
        private System.Windows.Forms.ToolStripButton bindingNavigatorMovePreviousItem;
        private System.Windows.Forms.ToolStripSeparator bindingNavigatorSeparator;
        private System.Windows.Forms.ToolStripTextBox bindingNavigatorPositionItem;
        private System.Windows.Forms.ToolStripLabel  bindingNavigatorCountItem;
        private System.Windows.Forms.ToolStripSeparator bindingNavigatorSeparator1;
        private System.Windows.Forms.ToolStripButton bindingNavigatorMoveNextItem;
        private System.Windows.Forms.ToolStripButton bindingNavigatorMoveLastItem;
        private System.Windows.Forms.ToolStripSeparator bindingNavigatorSeparator2;
        private System.Windows.Forms.ToolStripButton bindingNavigatorAddNewItem;
        private System.Windows.Forms.ToolStripButton bindingNavigatorDeleteItem;

        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel statusSpring;
        private System.Windows.Forms.ToolStripStatusLabel statusRecord;
        private System.Windows.Forms.ToolStripStatusLabel statusInfo;
    }
}
