namespace ChessGame.App
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnlHeader = new Panel();
            pnlMainContent = new Panel();
            btnToggleTheme = new Button();
            pnlHeader.SuspendLayout();
            SuspendLayout();
            // 
            // pnlHeader
            // 
            pnlHeader.BackColor = SystemColors.ControlDark;
            pnlHeader.Controls.Add(btnToggleTheme);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(1262, 52);
            pnlHeader.TabIndex = 0;
            pnlHeader.Tag = "siderbar";
            pnlHeader.Paint += pnlHeader_Paint;
            // 
            // pnlMainContent
            // 
            pnlMainContent.Dock = DockStyle.Fill;
            pnlMainContent.Location = new Point(0, 52);
            pnlMainContent.Name = "pnlMainContent";
            pnlMainContent.Size = new Size(1262, 621);
            pnlMainContent.TabIndex = 1;
            // 
            // btnToggleTheme
            // 
            btnToggleTheme.Location = new Point(1114, 12);
            btnToggleTheme.Name = "btnToggleTheme";
            btnToggleTheme.Size = new Size(120, 34);
            btnToggleTheme.TabIndex = 0;
            btnToggleTheme.Text = "Chế độ Tối";
            btnToggleTheme.UseVisualStyleBackColor = true;
            btnToggleTheme.Click += btnToggleTheme_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1262, 673);
            Controls.Add(pnlMainContent);
            Controls.Add(pnlHeader);
            MinimizeBox = false;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "CHESS GO";
            pnlHeader.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlHeader;
        private Panel pnlMainContent;
        private Button btnToggleTheme;
    }
}
