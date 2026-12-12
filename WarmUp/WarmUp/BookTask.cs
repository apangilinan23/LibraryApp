namespace WarmUp
{
    public partial class BookTask    : Form
    {
        public BookTask()
        {
            InitializeComponent();

            //initiaiale book tasks
            var strategies = new Dictionary<Button, IBookTaskStrategy>
            {
                [powerTwoBtn] = new PowerOfTwoStrategy(),
                [reverseBtn] = new ReverseTitleStrategy(),
                [generateReplicaBtn] = new GenerateReplicasStrategy(),
                [oddListBtn] = new ListOddIdsStrategy()
            };

            foreach (var (button, strategy) in strategies)
            {
                button.Click += delegate (object? sender, EventArgs e)
                {
                    ShowTask(strategy);
                };
            }

            resultsPanel.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(12, 12),
                Text = "Select a book task to get started."
            });
        }

        //render view for the selected task strategy
        private void ShowTask(IBookTaskStrategy strategy)
        {
            var view = strategy.CreateView();

            resultsPanel.SuspendLayout();
            try
            {
                while (resultsPanel.Controls.Count > 0)
                {
                    var control = resultsPanel.Controls[0];
                    resultsPanel.Controls.Remove(control);
                    control.Dispose();
                }

                resultsPanel.Controls.Add(view);
            }
            finally
            {
                resultsPanel.ResumeLayout(true);
            }
        }
    }
}
