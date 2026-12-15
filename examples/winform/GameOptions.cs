using CmlLib.Core.Utils;

namespace CmlLibWinFormSample
{
    public partial class GameOptions : Form
    {
        private string? loadedPath;
        private ListViewItem? editingItem;

        public GameOptions(string path)
        {
            InitializeComponent();
            txtPath.Text = path;
        }

        private void GameOptions_Load(object sender, EventArgs e)
        {
            btnLoad_Click(null, null);
        }

        private void btnLoad_Click(object? sender, EventArgs? e)
        {
            var path = txtPath.Text;
            var optionFile = GameOptionsFile.ReadFile(path);

            ClosePanel();
            loadedPath = path;
            listView1.Items.Clear();
            foreach (var item in optionFile)
            {
                listView1.Items.Add(new ListViewItem(new []
                {
                    item.Key,
                    item.Value ?? string.Empty
                }));
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            OpenPanel(null);
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0)
                return;

            var item = listView1.SelectedItems[0];
            if (item == editingItem)
                ClosePanel();

            item.Remove();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0)
                return;

            OpenPanel(listView1.SelectedItems[0]);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (loadedPath == null)
            {
                MessageBox.Show("Load the option file first");
                return;
            }

            var optionFile = new GameOptionsFile();
            foreach (ListViewItem item in listView1.Items)
            {
                optionFile.SetRawValue(item.Text, item.SubItems[1].Text);
            }

            // GameOptionsFile.Save leaves trailing bytes when overwriting a longer file.
            var tempPath = Path.GetTempFileName();
            try
            {
                optionFile.Save(tempPath);
                File.Copy(tempPath, loadedPath, overwrite: true);
            }
            finally
            {
                File.Delete(tempPath);
            }
        }

        private void OpenPanel(ListViewItem? item)
        {
            editingItem = item;
            ResetFields();
            txtKey.Enabled = item == null;
            pKeyValue.Visible = true;
        }

        private void ClosePanel()
        {
            pKeyValue.Visible = false;
            editingItem = null;
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (editingItem == null)
                listView1.Items.Add(new ListViewItem(new [] { txtKey.Text, txtValue.Text }));
            else
                editingItem.SubItems[1].Text = txtValue.Text;

            ClosePanel();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            ClosePanel();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetFields();
        }

        private void ResetFields()
        {
            txtKey.Text = editingItem?.Text ?? string.Empty;
            txtValue.Text = editingItem?.SubItems[1].Text ?? string.Empty;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
