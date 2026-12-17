using SanguoRandomizer.Core;

namespace SanguoRandomizer;

public sealed class MainForm : Form
{
    private readonly Settings _settings = Settings.Load();

    private readonly TextBox _gameDir = new();
    private readonly TextBox _quotes = new();
    private readonly TextBox _outDir = new();
    private readonly CheckBox _overwrite = new();
    private readonly CheckedListBox _langs = new();
    private readonly CheckBox _places = new();
    private readonly TextBox _placeFile = new();
    private readonly NumericUpDown _maxQuote = new();
    private readonly NumericUpDown _maxPlace = new();
    private readonly TextBox _seed = new();
    private readonly Button _btnRandom = new();
    private readonly Button _btnSeed = new();
    private readonly Button _btnRestore = new();
    private readonly TextBox _log = new();

    public MainForm()
    {
        Text = "法環・新三國台詞隨機化工具 v0.5";
        Width = 760;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(700, 700);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            Padding = new Padding(12),
            AutoScroll = true,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Controls.Add(root);

        int row = 0;
        void AddRow(string label, Control field, Button? browse = null)
        {
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 8, 3) }, 0, row);
            field.Dock = DockStyle.Fill;
            root.Controls.Add(field, 1, row);
            if (browse != null) root.Controls.Add(browse, 2, row);
            row++;
        }
        void AddWide(Control c, int height = 0)
        {
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c.Dock = DockStyle.Fill;
            if (height > 0) c.Height = height;
            root.Controls.Add(c, 0, row);
            root.SetColumnSpan(c, 3);
            row++;
        }
        Button BrowseButton(Action onClick)
        {
            var b = new Button { Text = "瀏覽…", AutoSize = true };
            b.Click += (_, _) => onClick();
            return b;
        }

        AddRow("遊戲資料夾", _gameDir, BrowseButton(PickGameDir));
        AddRow("台詞文檔", _quotes, BrowseButton(() => PickFile(_quotes, "文字檔 (*.txt)|*.txt|所有檔案|*.*")));
        AddRow("輸出資料夾", _outDir, BrowseButton(() => PickFolder(_outDir)));

        _overwrite.Text = "直接覆蓋遊戲原檔（會先自動備份成 .bak_sanguo）";
        _overwrite.AutoSize = true;
        AddWide(_overwrite);

        _langs.Height = 80;
        _langs.CheckOnClick = true;
        _langs.MultiColumn = true;
        AddRow("語言", _langs);

        _places.Text = "同時替換地名";
        _places.AutoSize = true;
        AddWide(_places);
        AddRow("地名文檔（選填）", _placeFile, BrowseButton(() => PickFile(_placeFile, "文字檔 (*.txt)|*.txt|所有檔案|*.*")));

        _maxQuote.Minimum = 0; _maxQuote.Maximum = 500; _maxQuote.Width = 80;
        AddRow("台詞字數上限（0＝不限）", _maxQuote);
        _maxPlace.Minimum = 1; _maxPlace.Maximum = 100; _maxPlace.Width = 80;
        AddRow("地名字數上限", _maxPlace);

        AddRow("種子碼", _seed);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        _btnRandom.Text = "🎲 隨機化並產生";
        _btnRandom.AutoSize = true;
        _btnRandom.Click += (_, _) => Generate(newSeed: true);
        _btnSeed.Text = "用此種子碼產生";
        _btnSeed.AutoSize = true;
        _btnSeed.Click += (_, _) => Generate(newSeed: false);
        _btnRestore.Text = "還原遊戲原檔";
        _btnRestore.AutoSize = true;
        _btnRestore.Click += (_, _) => Restore();
        buttons.Controls.AddRange(new Control[] { _btnRandom, _btnSeed, _btnRestore });
        AddWide(buttons);

        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = ScrollBars.Vertical;
        _log.Height = 220;
        AddWide(_log);

        _gameDir.Leave += (_, _) => RefreshLanguages();
        LoadSettingsToUi();
        FormClosing += (_, _) => { ReadUiToSettings(); _settings.Save(); };
    }

    // ---------- UI helpers ----------

    private void PickFolder(TextBox target)
    {
        using var dlg = new FolderBrowserDialog { SelectedPath = target.Text };
        if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.SelectedPath;
    }

    private void PickFile(TextBox target, string filter)
    {
        using var dlg = new OpenFileDialog { Filter = filter, FileName = target.Text };
        if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.FileName;
    }

    private void PickGameDir()
    {
        PickFolder(_gameDir);
        RefreshLanguages();
    }

    private void RefreshLanguages()
    {
        var checkedNow = _langs.CheckedItems.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (checkedNow.Count == 0) foreach (var l in _settings.Languages) checkedNow.Add(l);

        _langs.Items.Clear();
        foreach (string lang in Randomizer.ListLanguages(_gameDir.Text.Trim()))
            _langs.Items.Add(lang, checkedNow.Contains(lang));
    }

    private void LoadSettingsToUi()
    {
        _gameDir.Text = _settings.GameDir;
        _quotes.Text = _settings.QuotesPath;
        _placeFile.Text = _settings.PlaceNamesPath;
        _outDir.Text = _settings.OutputDir;
        _overwrite.Checked = _settings.OverwriteGame;
        _places.Checked = _settings.RandomizePlaceNames;
        _maxQuote.Value = Math.Clamp(_settings.MaxQuoteLength, 0, 500);
        _maxPlace.Value = Math.Clamp(_settings.MaxPlaceLength, 1, 100);
        _seed.Text = _settings.Seed;
        RefreshLanguages();
    }

    private void ReadUiToSettings()
    {
        _settings.GameDir = _gameDir.Text.Trim();
        _settings.QuotesPath = _quotes.Text.Trim();
        _settings.PlaceNamesPath = _placeFile.Text.Trim();
        _settings.OutputDir = _outDir.Text.Trim();
        _settings.OverwriteGame = _overwrite.Checked;
        _settings.RandomizePlaceNames = _places.Checked;
        _settings.MaxQuoteLength = (int)_maxQuote.Value;
        _settings.MaxPlaceLength = (int)_maxPlace.Value;
        _settings.Seed = _seed.Text.Trim();
        var langs = _langs.CheckedItems.Cast<string>().ToList();
        if (langs.Count > 0) _settings.Languages = langs;
    }

    private void Log(string line)
    {
        if (InvokeRequired) { BeginInvoke(new Action(() => Log(line))); return; }
        _log.AppendText(line + Environment.NewLine);
    }

    private void SetBusy(bool busy)
    {
        _btnRandom.Enabled = !busy;
        _btnSeed.Enabled = !busy;
        _btnRestore.Enabled = !busy;
        UseWaitCursor = busy;
    }

    // ---------- actions ----------

    private async void Generate(bool newSeed)
    {
        if (newSeed) _seed.Text = SeededRandom.NewSeedCode();
        ReadUiToSettings();
        _settings.Save();

        if (_overwrite.Checked)
        {
            var ok = MessageBox.Show(this,
                "將直接改寫遊戲的 msg 資料夾（原檔會先備份）。\n請確認已離線、並且不會連線遊玩。\n\n要繼續嗎？",
                "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (ok != DialogResult.Yes) return;
        }

        var options = new RandomizerOptions
        {
            GameDir = _settings.GameDir,
            OutputDir = _settings.OutputDir,
            OverwriteGame = _settings.OverwriteGame,
            Languages = _langs.CheckedItems.Cast<string>().ToList(),
            Seed = _settings.Seed,
            QuotesPath = _settings.QuotesPath,
            RandomizePlaceNames = _settings.RandomizePlaceNames,
            PlaceNamesPath = _settings.PlaceNamesPath,
            MaxQuoteLength = _settings.MaxQuoteLength,
            MaxPlaceLength = _settings.MaxPlaceLength,
        };

        _log.Clear();
        SetBusy(true);
        try
        {
            await Task.Run(() => Randomizer.Run(options, Log));
            MessageBox.Show(this, "完成！重新啟動遊戲後生效。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log("錯誤：" + ex.Message);
            if (ex.InnerException != null) Log("  " + ex.InnerException.Message);
            MessageBox.Show(this, ex.Message, "發生錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void Restore()
    {
        ReadUiToSettings();
        string gameDir = _settings.GameDir;
        var langs = _langs.CheckedItems.Cast<string>().ToList();
        _log.Clear();
        SetBusy(true);
        try
        {
            await Task.Run(() => Randomizer.RestoreBackups(gameDir, langs, Log));
        }
        catch (Exception ex)
        {
            Log("錯誤：" + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }
}
