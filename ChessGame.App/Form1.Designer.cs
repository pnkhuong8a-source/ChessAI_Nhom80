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
            btnToggleTheme = new Button();
            pnlMainContent = new Panel();
            pnlHeader.SuspendLayout();
            SuspendLayout();
            // 
            // pnlHeader
            // 
            pnlHeader.BackColor = SystemColors.ControlDark;
            pnlHeader.Controls.Add(btnToggleTheme);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Margin = new Padding(4, 4, 4, 4);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(1578, 65);
            pnlHeader.TabIndex = 0;
            pnlHeader.Tag = "siderbar";
            pnlHeader.Paint += pnlHeader_Paint;
            // 
            // btnToggleTheme
            // 
            btnToggleTheme.Location = new Point(1392, 15);
            btnToggleTheme.Margin = new Padding(4, 4, 4, 4);
            btnToggleTheme.Name = "btnToggleTheme";
            btnToggleTheme.Size = new Size(150, 42);
            btnToggleTheme.TabIndex = 0;
            btnToggleTheme.Text = "Chế độ Tối";
            btnToggleTheme.UseVisualStyleBackColor = true;
            btnToggleTheme.Click += btnToggleTheme_Click;
            // 
            // pnlMainContent
            // 
            pnlMainContent.Dock = DockStyle.Fill;
            pnlMainContent.Location = new Point(0, 65);
            pnlMainContent.Margin = new Padding(4, 4, 4, 4);
            pnlMainContent.Name = "pnlMainContent";
            pnlMainContent.Size = new Size(1578, 776);
            pnlMainContent.TabIndex = 1;
            pnlMainContent.Paint += pnlMainContent_Paint;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1578, 841);
            Controls.Add(pnlMainContent);
            Controls.Add(pnlHeader);
            Margin = new Padding(4, 4, 4, 4);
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
