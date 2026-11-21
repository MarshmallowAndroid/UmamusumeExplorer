using System.Text;
using UmamusumeData;
using UmamusumeExplorer.Assets;
using UmamusumeExplorer.Controls;

namespace UmamusumeExplorer
{
    public partial class SplashForm : BorderlessAeroForm
    {
        private Thread? loadThread;
        private bool loadSuccess = false;

        public SplashForm()
        {
            InitializeComponent();
            SetBorderlessAndAdjust();
        }

        public bool LoadAndClose()
        {
            loadThread = new(() =>
            {
                try
                {
                    UmaDataHelper.Initialize();

                    //var all = UmaDataHelper.GetManifestEntries();
                    //foreach (var item in all)
                    //{
                    //    if (File.Exists(UmaDataHelper.GetPath(item)))
                    //        item.State = 1;
                    //    else
                    //        item.State = 0;
                    //}
                    //UmaDataHelper.UpdateManifestEntries(all);

                    AssetTables.UpdateProgress += UpdateProgress;
                    AssetTables.Initialize();
                    AssetTables.UpdateProgress -= UpdateProgress;
                    Invoke(() => Close());
                    loadSuccess = true;
                }
                catch (Exception e)
                {
                    StringBuilder message = new();
                    message.AppendLine($"Error reading tables: {e.Message}");
                    
                    if (e.InnerException is not null)
                        message.AppendLine($"\n{e.InnerException.GetType().Name}: {e.InnerException?.Message ?? ""}");

                    MessageBox.Show(message.ToString(), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Application.Exit();
                }
            });
            ShowDialog();

            return loadSuccess;
        }

        private void UpdateProgress(int progress, string name)
        {
            Invoke(() =>
            {
                loadingProgressBar.Value = progress;
                if (progress < 100)
                    loadingLabel.Text = $"Loading {name}...";
                else
                    loadingLabel.Text = "Starting...";
            });
        }

        private void SplashForm_Load(object sender, EventArgs e)
        {
            loadThread?.Start();
        }
    }
}
