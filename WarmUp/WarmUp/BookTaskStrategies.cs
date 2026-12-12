using System.Numerics;

namespace WarmUp
{
    internal interface IBookTaskStrategy
    {
        Control CreateView();
    }

    internal sealed class PowerOfTwoStrategy : IBookTaskStrategy
    {
        public Control CreateView()
        {
            var bookIdInput = new NumericUpDown
            {
                Name = "bookIdInput",
                Minimum = int.MinValue,
                Maximum = int.MaxValue,
                Width = 280
            };

            return BookTaskView.Create(
                "Check if a Book ID is a Power of Two",
                "Enter a Book ID to check whether it is a power of 2.",
                () => Execute((int)bookIdInput.Value),
                new Label { AutoSize = true, Text = "Book ID" },
                bookIdInput);
        }

        private static string Execute(int bookId)
        {
            return BitOperations.IsPow2(bookId) ? $"Yes, {bookId} is a power of two." : $"No, {bookId} is not a power of two.";
        }
    }

    internal sealed class ReverseTitleStrategy : IBookTaskStrategy
    {
        public Control CreateView()
        {
            var bookTitleInput = new TextBox { Name = "bookTitleInput", Width = 280 };

            return BookTaskView.Create(
                "Reverse a Book Title",
                "Enter a book title to reverse. Example: Moby Dick -> kciD yboM.",
                () => Execute(bookTitleInput.Text),
                new Label { AutoSize = true, Text = "Book title" },
                bookTitleInput);
        }

        private static string Execute(string bookTitle)
        {
            return new string(bookTitle.Reverse().ToArray());
        }
    }

    internal sealed class GenerateReplicasStrategy : IBookTaskStrategy
    {
        public Control CreateView()
        {
            var bookTitleInput = new TextBox { Name = "bookTitleInput", Width = 280 };
            var repetitionCountInput = new NumericUpDown
            {
                Name = "repetitionCountInput",
                Minimum = 0,
                Maximum = int.MaxValue,
                Value = 3,
                Width = 280
            };

            return BookTaskView.Create(
                "Generate Book Title Replicas",
                "Enter a title and repetition count. Example: Read, 3 -> ReadReadRead.",
                () => Execute(bookTitleInput.Text, (int)repetitionCountInput.Value),
                new Label { AutoSize = true, Text = "Book title" },
                bookTitleInput,
                new Label { AutoSize = true, Text = "Repetition count" },
                repetitionCountInput);
        }

        private static string Execute(string bookTitle, int repetitionCount)
        {
            return string.Concat(Enumerable.Repeat(bookTitle, repetitionCount));
        }
    }

    internal sealed class ListOddIdsStrategy : IBookTaskStrategy
    {
        public Control CreateView()
        {
            return BookTaskView.Create(
                "List Odd-Numbered Book IDs",
                "List all odd-numbered Book IDs between 0 and 100. No input is needed.",
                Execute);
        }

        private static string Execute()
        {
            var oddIds = Enumerable.Range(0, 101).Where(id => id % 2 != 0);
            return string.Join(", ", oddIds);
        }
    }

    internal static class BookTaskView
    {
        public static Control Create(string title, string instruction, Func<string> getAnswer, params Control[] inputs)
        {
            var view = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(12)
            };

            view.Controls.Add(new Label { AutoSize = true, Text = title });
            view.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(740, 0),
                Text = instruction
            });
            view.Controls.AddRange(inputs);

            var answerTextBox = new TextBox
            {
                Name = "answerTextBox",
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Size = new Size(740, 80),
                Visible = false
            };
            var requiredInputs = inputs.Where(input => input is TextBox or NumericUpDown).ToArray();
            var goButton = new Button
            {
                Name = "goButton",
                Text = "Go",
                AutoSize = true,
                Enabled = requiredInputs.All(input => !string.IsNullOrWhiteSpace(input.Text))
            };

            foreach (var input in requiredInputs)
            {
                input.TextChanged += delegate (object? sender, EventArgs e)
                {
                    answerTextBox.Clear();
                    answerTextBox.Visible = false;
                    goButton.Enabled = requiredInputs.All(control => !string.IsNullOrWhiteSpace(control.Text));
                };
            }

            goButton.Click += delegate (object? sender, EventArgs e)
            {
                answerTextBox.Text = getAnswer();
                answerTextBox.Visible = true;
                view.ScrollControlIntoView(answerTextBox);
            };

            view.Controls.Add(goButton);
            view.Controls.Add(answerTextBox);

            return view;
        }
    }
}
