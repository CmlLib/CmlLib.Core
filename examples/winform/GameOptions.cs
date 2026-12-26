using CmlLib.Core.Utils;

namespace CmlLibWinFormSample
{
    public partial class GameOptions : Form
    {
        private string Path { get; set; }

        public GameOptions(string path)
        {
            this.Path = path;
            InitializeComponent();
        }

        GameOptionsFile? optionFile;

        private void GameOptions_Load(object sender, EventArgs e)
        {
            txtPath.Text = Path;
            btnLoad_Click(null, null);
        }

        private void btnLoad_Click(object? sender, EventArgs? e)
        {
            optionFile = GameOptionsFile.ReadFrom(txtPath.Text);
            Path = txtPath.Text;
            pKeyValue.Visible = false;
            ShowEntries(optionFile);
        }

        private void ShowEntries(GameOptionsFile file)
        {
            var effectiveEntries = file.Entries
                .Where(entry => entry.Value != null)
                .Reverse()
                .DistinctBy(entry => entry.Key, StringComparer.Ordinal)
                .Reverse();

            listView1.Items.Clear();
            foreach (var item in effectiveEntries)
            {
                listView1.Items.Add(new ListViewItem(new []
                {
                    item.Key,
                    item.Value!
                }));
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            OpenPanel("", "", true);
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (optionFile == null || listView1.SelectedItems.Count == 0)
                return;

            var key = listView1.SelectedItems[0].Text;
            optionFile.Remove(key);
            if (!txtKey.Enabled && originalKey == key)
                pKeyValue.Visible = false;

            ShowEntries(optionFile);
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (optionFile == null || listView1.SelectedItems.Count == 0)
                return;

            var key = listView1.SelectedItems[0].Text;
            OpenPanel(key, optionFile.GetRawString(key), false);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (optionFile == null)
            {
                MessageBox.Show("Load the option file first");
                return;
            }

            optionFile.SaveTo(Path);
        }

        private void OpenPanel(string key, string value, bool enableKey)
        {
            originalKey = key;
            originalValue = value;
            pKeyValue.Visible = true;
            txtKey.Text = key;
            txtValue.Text = value;
            txtKey.Enabled = enableKey;
        }

        private string originalKey = "";
        private string originalValue = "";

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (optionFile == null)
                return;

            if (txtKey.Enabled || txtValue.Text != originalValue)
            {
                try
                {
                    optionFile.SetRawValue(txtKey.Text, txtValue.Text);
                }
                catch (ArgumentException ex)
                {
                    MessageBox.Show(this, ex.Message, "Invalid option", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ShowEntries(optionFile);
            }

            pKeyValue.Visible = false;
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            pKeyValue.Visible = false;
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtKey.Text = originalKey;
            txtValue.Text = originalValue;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
