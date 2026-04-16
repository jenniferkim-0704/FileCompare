using static System.ComponentModel.Design.ObjectSelectorEditor;

namespace FileCompare
{
    public partial class Form1 : Form
    {
        Dictionary<string, FileInfo> leftFiles = new Dictionary<string, FileInfo>();
        Dictionary<string, FileInfo> rightFiles = new Dictionary<string, FileInfo>();
        public Form1()
        {
            InitializeComponent();
        }

        private void CopyFileWithConfirmation(string src, string dest)
        {
            try
            {
                if (File.Exists(dest))
                {
                    var srcInfo = new FileInfo(src);
                    var destInfo = new FileInfo(dest);

                    string message =
                        "같은 이름의 파일이 이미 있습니다.\n\n" +
                        $"원본 파일 날짜: {srcInfo.LastWriteTime}\n" +
                        $"대상 파일 날짜: {destInfo.LastWriteTime}\n\n" +
                        "복사하시겠습니까?";

                    var result = MessageBox.Show(
                        message,
                        "복사 확인",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result != DialogResult.Yes)
                        return;
                }

                File.Copy(src, dest, true);

                // 복사 후 리스트뷰 갱신
                if (!string.IsNullOrWhiteSpace(txtLeftDir.Text) && Directory.Exists(txtLeftDir.Text))
                    PopulateListView(lvwLeftDir, txtLeftDir.Text, txtRightDir.Text);
                if (!string.IsNullOrWhiteSpace(txtRightDir.Text) && Directory.Exists(txtRightDir.Text))
                    PopulateListView(lvwRightDir, txtRightDir.Text, txtLeftDir.Text);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, "입출력 오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(this, "권한 오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string FormatSizeInKb(long size)
        {
            return (size / 1024.0).ToString("N1") + " KB";
        }

        private void PopulateListView(ListView lv, string folderPath, string comparePath)
        {
            lv.BeginUpdate();
            lv.Items.Clear();

            try
            {
                // 폴더(디렉터리) 먼저 추가
                var dirs = Directory.EnumerateDirectories(folderPath)
                    .Select(p => new DirectoryInfo(p))
                    .OrderBy(d => d.Name);

                foreach (var d in dirs)
                {
                    var item = new ListViewItem(d.Name);
                    item.SubItems.Add("<DIR>");
                    item.SubItems.Add(d.LastWriteTime.ToString("g"));
                    lv.Items.Add(item);
                }

                // 비교 대상 파일들 미리 저장
                Dictionary<string, FileInfo> compareFiles = new Dictionary<string, FileInfo>();

                if (!string.IsNullOrWhiteSpace(comparePath) && Directory.Exists(comparePath))
                {
                    compareFiles = Directory.EnumerateFiles(comparePath)
                        .Select(p => new FileInfo(p))
                        .ToDictionary(f => f.Name, f => f);
                }

                // 현재 폴더 파일 추가
                var files = Directory.EnumerateFiles(folderPath)
                    .Select(p => new FileInfo(p))
                    .OrderBy(f => f.Name)
                    .ToList();

                // 여기서 dictionary 저장
                if (lv == lvwLeftDir)
                    leftFiles = files.ToDictionary(f => f.Name, f => f);
                else if (lv == lvwRightDir)
                    rightFiles = files.ToDictionary(f => f.Name, f => f);

                foreach (var f in files)
                {
                    var item = new ListViewItem(f.Name);
                    item.SubItems.Add(FormatSizeInKb(f.Length));
                    item.SubItems.Add(f.LastWriteTime.ToString("g"));

                    if (compareFiles.TryGetValue(f.Name, out var rf))
                    {
                        if (f.Length == rf.Length && f.LastWriteTime == rf.LastWriteTime)
                        {
                            item.ForeColor = Color.Black;
                        }
                        else if (f.LastWriteTime > rf.LastWriteTime)
                        {
                            item.ForeColor = Color.Red;   // NEW
                        }
                        else
                        {
                            item.ForeColor = Color.Gray;  // OLD
                        }
                    }
                    else
                    {
                        item.ForeColor = Color.Purple;   // 단독 파일
                    }

                    lv.Items.Add(item);
                }

                for (int i = 0; i < lv.Columns.Count; i++)
                {
                    lv.AutoResizeColumn(i, ColumnHeaderAutoResizeStyle.ColumnContent);
                }
            }
            catch (DirectoryNotFoundException)
            {
                MessageBox.Show(this, "폴더를 찾을 수 없습니다.", "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, "입출력 오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                lv.EndUpdate();
            }
        }

        private void btnLeftDir_Click_1(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "폴더를 선택하세요.";

                if (!string.IsNullOrWhiteSpace(txtLeftDir.Text) && Directory.Exists(txtLeftDir.Text))
                {
                    dlg.SelectedPath = txtLeftDir.Text;
                }

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtLeftDir.Text = dlg.SelectedPath;

                    PopulateListView(lvwLeftDir, txtLeftDir.Text, txtRightDir.Text);

                    if (!string.IsNullOrWhiteSpace(txtRightDir.Text) && Directory.Exists(txtRightDir.Text))
                    {
                        PopulateListView(lvwRightDir, txtRightDir.Text, txtLeftDir.Text);
                    }
                }
            }
        }

        private void btnRightDir_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "폴더를 선택하세요.";

                if (!string.IsNullOrWhiteSpace(txtRightDir.Text) && Directory.Exists(txtRightDir.Text))
                {
                    dlg.SelectedPath = txtRightDir.Text;
                }

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtRightDir.Text = dlg.SelectedPath;

                    PopulateListView(lvwRightDir, txtRightDir.Text, txtLeftDir.Text);

                    if (!string.IsNullOrWhiteSpace(txtLeftDir.Text) && Directory.Exists(txtLeftDir.Text))
                    {
                        PopulateListView(lvwLeftDir, txtLeftDir.Text, txtRightDir.Text);
                    }
                }
            }
        }

        private void btnCopyFromLeft_Click(object sender, EventArgs e)
        {
            var selected = lvwLeftDir.SelectedItems;

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "복사할 파일을 선택하세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtRightDir.Text) || !Directory.Exists(txtRightDir.Text))
            {
                MessageBox.Show(this, "대상 폴더를 먼저 선택하세요.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (ListViewItem item in selected)
            {
                var name = item.Text;

                // 디렉터리 항목(<DIR>)이면 건너뜀
                if (item.SubItems.Count > 1 && item.SubItems[1].Text == "<DIR>")
                    continue;

                if (!leftFiles.TryGetValue(name, out var src))
                    continue;

                var destPath = Path.Combine(txtRightDir.Text, src.Name);

                CopyFileWithConfirmation(src.FullName, destPath);
            }
        }

        private void btnCopyFromRight_Click(object sender, EventArgs e)
        {
            var selected = lvwRightDir.SelectedItems;

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "복사할 파일을 선택하세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtLeftDir.Text) || !Directory.Exists(txtLeftDir.Text))
            {
                MessageBox.Show(this, "대상 폴더를 먼저 선택하세요.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            foreach (ListViewItem item in selected)
            {
                var name = item.Text;

                if (item.SubItems.Count > 1 && item.SubItems[1].Text == "<DIR>")
                    continue;

                if (!rightFiles.TryGetValue(name, out var src))
                    continue;

                var destPath = Path.Combine(txtLeftDir.Text, src.Name);

                CopyFileWithConfirmation(src.FullName, destPath);
            }
        }

        private void MoveFileWithConfirmation(string src, string dest)
        {
            try
            {
                if (File.Exists(dest))
                {
                    var srcInfo = new FileInfo(src);
                    var destInfo = new FileInfo(dest);

                    string message =
                        "같은 이름의 파일이 이미 있습니다.\n\n" +
                        $"원본 파일 날짜: {srcInfo.LastWriteTime}\n" +
                        $"대상 파일 날짜: {destInfo.LastWriteTime}\n\n" +
                        "덮어쓰시겠습니까?";

                    var result = MessageBox.Show(
                        message,
                        "덮어쓰기 확인",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result != DialogResult.Yes)
                        return;

                    // 삭제 후 이동 (File.Move는 대상 파일을 덮어쓰지 않음)
                    File.Delete(dest);
                }

                File.Move(src, dest);

                // 이동 후 리스트뷰 갱신
                if (!string.IsNullOrWhiteSpace(txtLeftDir.Text) && Directory.Exists(txtLeftDir.Text))
                    PopulateListView(lvwLeftDir, txtLeftDir.Text, txtRightDir.Text);
                if (!string.IsNullOrWhiteSpace(txtRightDir.Text) && Directory.Exists(txtRightDir.Text))
                    PopulateListView(lvwRightDir, txtRightDir.Text, txtLeftDir.Text);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, "입출력 오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(this, "권한 오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "오류: " + ex.Message, "오류",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}