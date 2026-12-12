namespace WarmUp
{
    partial class BookTask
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
            powerTwoBtn = new Button();
            reverseBtn = new Button();
            oddListBtn = new Button();
            generateReplicaBtn = new Button();
            resultsPanel = new Panel();
            SuspendLayout();
            // 
            // powerTwoBtn
            // 
            powerTwoBtn.Location = new Point(12, 24);
            powerTwoBtn.Name = "powerTwoBtn";
            powerTwoBtn.Size = new Size(199, 87);
            powerTwoBtn.TabIndex = 0;
            powerTwoBtn.Text = "Power of two?";
            powerTwoBtn.UseVisualStyleBackColor = true;
            // 
            // reverseBtn
            // 
            reverseBtn.Location = new Point(217, 24);
            reverseBtn.Name = "reverseBtn";
            reverseBtn.Size = new Size(199, 87);
            reverseBtn.TabIndex = 2;
            reverseBtn.Text = "Reverse Title";
            reverseBtn.UseVisualStyleBackColor = true;
            // 
            // oddListBtn
            // 
            oddListBtn.Location = new Point(627, 24);
            oddListBtn.Name = "oddListBtn";
            oddListBtn.Size = new Size(199, 87);
            oddListBtn.TabIndex = 3;
            oddListBtn.Text = "List Odd Numbered Ids";
            oddListBtn.UseVisualStyleBackColor = true;
            // 
            // generateReplicaBtn
            // 
            generateReplicaBtn.Location = new Point(422, 24);
            generateReplicaBtn.Name = "generateReplicaBtn";
            generateReplicaBtn.Size = new Size(199, 87);
            generateReplicaBtn.TabIndex = 4;
            generateReplicaBtn.Text = "Generate Replica";
            generateReplicaBtn.UseVisualStyleBackColor = true;
            // 
            // resultsPanel
            // 
            resultsPanel.Location = new Point(12, 159);
            resultsPanel.Name = "resultsPanel";
            resultsPanel.Size = new Size(814, 279);
            resultsPanel.TabIndex = 1;
            // 
            // BookTasks
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(837, 450);
            Controls.Add(oddListBtn);
            Controls.Add(generateReplicaBtn);
            Controls.Add(reverseBtn);
            Controls.Add(resultsPanel);
            Controls.Add(powerTwoBtn);
            Name = "BookTasks";
            Text = "Book Tasks";
            ResumeLayout(false);
        }

        #endregion

        private Button powerTwoBtn;
        private Button reverseBtn;
        private Button oddListBtn;
        private Button generateReplicaBtn;
        private Panel resultsPanel;
    }
}
