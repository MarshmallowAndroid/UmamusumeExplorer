namespace UmamusumeExplorer.Controls
{
    partial class UnitSetupForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(UnitSetupForm));
            singersPanel = new FlowLayoutPanel();
            tableLayoutPanel = new TableLayoutPanel();
            confirmButton = new Button();
            optionsContainerPanel = new FlowLayoutPanel();
            sfxCheckBox = new CheckBox();
            allowDuplicatesCheckbox = new CheckBox();
            tableLayoutPanel.SuspendLayout();
            optionsContainerPanel.SuspendLayout();
            SuspendLayout();
            // 
            // singersPanel
            // 
            resources.ApplyResources(singersPanel, "singersPanel");
            singersPanel.Name = "singersPanel";
            // 
            // tableLayoutPanel
            // 
            resources.ApplyResources(tableLayoutPanel, "tableLayoutPanel");
            tableLayoutPanel.Controls.Add(singersPanel, 0, 0);
            tableLayoutPanel.Controls.Add(confirmButton, 0, 1);
            tableLayoutPanel.Controls.Add(optionsContainerPanel, 0, 2);
            tableLayoutPanel.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            tableLayoutPanel.Name = "tableLayoutPanel";
            // 
            // confirmButton
            // 
            resources.ApplyResources(confirmButton, "confirmButton");
            confirmButton.Name = "confirmButton";
            confirmButton.UseVisualStyleBackColor = true;
            confirmButton.Click += ConfirmButton_Click;
            // 
            // optionsContainerPanel
            // 
            resources.ApplyResources(optionsContainerPanel, "optionsContainerPanel");
            optionsContainerPanel.Controls.Add(allowDuplicatesCheckbox);
            optionsContainerPanel.Controls.Add(sfxCheckBox);
            optionsContainerPanel.Name = "optionsContainerPanel";
            // 
            // sfxCheckBox
            // 
            resources.ApplyResources(sfxCheckBox, "sfxCheckBox");
            sfxCheckBox.Checked = true;
            sfxCheckBox.CheckState = CheckState.Checked;
            sfxCheckBox.Name = "sfxCheckBox";
            sfxCheckBox.UseVisualStyleBackColor = true;
            // 
            // allowDuplicatesCheckbox
            // 
            resources.ApplyResources(allowDuplicatesCheckbox, "allowDuplicatesCheckbox");
            allowDuplicatesCheckbox.Name = "allowDuplicatesCheckbox";
            allowDuplicatesCheckbox.UseVisualStyleBackColor = true;
            // 
            // UnitSetupForm
            // 
            AcceptButton = confirmButton;
            resources.ApplyResources(this, "$this");
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(tableLayoutPanel);
            MaximizeBox = false;
            Name = "UnitSetupForm";
            tableLayoutPanel.ResumeLayout(false);
            tableLayoutPanel.PerformLayout();
            optionsContainerPanel.ResumeLayout(false);
            optionsContainerPanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.FlowLayoutPanel singersPanel;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel;
        private System.Windows.Forms.Button confirmButton;
        private FlowLayoutPanel optionsContainerPanel;
        private CheckBox sfxCheckBox;
        private CheckBox allowDuplicatesCheckbox;
    }
}