using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RadtelFirmwareExtractor
{
    internal sealed class MainForm : Form
    {
        private readonly TextBox packagePath = new TextBox();
        private readonly Button browseButton = new Button();
        private readonly Button analyzeButton = new Button();
        private readonly Button cancelButton = new Button();
        private readonly ComboBox languageBox = new ComboBox();
        private readonly TextBox packageInfo = new TextBox();
        private readonly ListView candidates = new ListView();
        private readonly TextBox details = new TextBox();
        private readonly Button extractButton = new Button();
        private readonly Button referenceButton = new Button();
        private readonly Button compareButton = new Button();
        private readonly Button hexToBinButton = new Button();
        private readonly Button binToHexButton = new Button();
        private readonly Button saveReportButton = new Button();
        private readonly TextBox log = new TextBox();
        private readonly Label status = new Label();
        private readonly ProgressBar progress = new ProgressBar();
        private volatile bool cancelRequested;
        private PackageAnalysisResult currentAnalysis;
        private HexParseResult referenceHex;
        private string referencePath;

        public MainForm()
        {
            Font = new Font("Segoe UI", 9F);
            MinimumSize = new Size(950, 700);
            Size = new Size(1120, 800);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            ApplyLanguage();
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(10) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(root);

            GroupBox packageGroup = new GroupBox { Dock = DockStyle.Fill };
            packageGroup.Name = "packageGroup";
            TableLayoutPanel packageLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, Padding = new Padding(6) };
            packageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            packageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            packageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            packageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            packageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            packageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            packageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            packageGroup.Controls.Add(packageLayout);
            root.Controls.Add(packageGroup, 0, 0);

            packagePath.Dock = DockStyle.Fill;
            packagePath.ReadOnly = true;
            packageLayout.Controls.Add(packagePath, 0, 0);
            browseButton.Dock = DockStyle.Fill;
            browseButton.Click += BrowsePackage;
            packageLayout.Controls.Add(browseButton, 1, 0);
            analyzeButton.Dock = DockStyle.Fill;
            analyzeButton.BackColor = Color.FromArgb(29, 111, 66);
            analyzeButton.ForeColor = Color.White;
            analyzeButton.FlatStyle = FlatStyle.Flat;
            analyzeButton.Click += async delegate { await AnalyzeAsync(); };
            packageLayout.Controls.Add(analyzeButton, 2, 0);
            cancelButton.Dock = DockStyle.Fill;
            cancelButton.Text = "Cancel";
            cancelButton.Enabled = false;
            cancelButton.Click += delegate { cancelRequested = true; };
            packageLayout.Controls.Add(cancelButton, 3, 0);
            languageBox.Dock = DockStyle.Fill;
            languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            languageBox.Items.AddRange(new object[] { "Português", "English" });
            languageBox.SelectedIndex = L.Portuguese ? 0 : 1;
            languageBox.SelectedIndexChanged += delegate { L.Portuguese = languageBox.SelectedIndex == 0; ApplyLanguage(); };
            packageLayout.Controls.Add(languageBox, 4, 0);

            packageInfo.Dock = DockStyle.Fill;
            packageInfo.Multiline = true;
            packageInfo.ReadOnly = true;
            packageInfo.BackColor = Color.White;
            packageInfo.ScrollBars = ScrollBars.Vertical;
            packageLayout.Controls.Add(packageInfo, 0, 1);
            packageLayout.SetColumnSpan(packageInfo, 5);

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 570 };
            root.Controls.Add(split, 0, 1);
            GroupBox candidatesGroup = new GroupBox { Dock = DockStyle.Fill, Name = "candidatesGroup" };
            candidates.Dock = DockStyle.Fill;
            candidates.View = View.Details;
            candidates.FullRowSelect = true;
            candidates.HideSelection = false;
            candidates.Columns.Add("#", 38);
            candidates.Columns.Add("Valid", 58);
            candidates.Columns.Add("Encoding", 120);
            candidates.Columns.Add("Offset", 90);
            candidates.Columns.Add("Records", 70);
            candidates.Columns.Add("Bytes", 78);
            candidates.Columns.Add("Address range", 150);
            candidates.SelectedIndexChanged += CandidateSelected;
            candidatesGroup.Controls.Add(candidates);
            split.Panel1.Controls.Add(candidatesGroup);

            details.Dock = DockStyle.Fill;
            details.Multiline = true;
            details.ReadOnly = true;
            details.BackColor = Color.White;
            details.Font = new Font("Consolas", 9F);
            details.ScrollBars = ScrollBars.Both;
            details.WordWrap = false;
            split.Panel2.Controls.Add(details);

            FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 6, 0, 0) };
            root.Controls.Add(actions, 0, 2);
            ConfigureAction(extractButton, ExtractCandidate);
            ConfigureAction(referenceButton, SelectReference);
            ConfigureAction(compareButton, CompareReference);
            ConfigureAction(hexToBinButton, ConvertHexToBin);
            ConfigureAction(binToHexButton, ConvertBinToHex);
            ConfigureAction(saveReportButton, SaveReport);
            actions.Controls.AddRange(new Control[] { extractButton, referenceButton, compareButton, hexToBinButton, binToHexButton, saveReportButton });

            GroupBox logGroup = new GroupBox { Dock = DockStyle.Fill, Name = "logGroup" };
            log.Dock = DockStyle.Fill;
            log.Multiline = true;
            log.ReadOnly = true;
            log.BackColor = Color.White;
            log.Font = new Font("Consolas", 8.5F);
            log.ScrollBars = ScrollBars.Both;
            log.WordWrap = false;
            logGroup.Controls.Add(log);
            root.Controls.Add(logGroup, 0, 3);

            TableLayoutPanel statusPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            progress.Dock = DockStyle.Fill;
            progress.Style = ProgressBarStyle.Blocks;
            statusPanel.Controls.Add(status, 0, 0);
            statusPanel.Controls.Add(progress, 1, 0);
            root.Controls.Add(statusPanel, 0, 4);
            UpdateActions();
        }

        private static void ConfigureAction(Button button, EventHandler handler)
        {
            button.Width = 165;
            button.Height = 30;
            button.Click += handler;
        }

        private void ApplyLanguage()
        {
            Text = L.T("Title");
            Control packageGroup = Controls.Find("packageGroup", true)[0];
            Control candidatesGroup = Controls.Find("candidatesGroup", true)[0];
            Control logGroup = Controls.Find("logGroup", true)[0];
            packageGroup.Text = L.T("Package");
            candidatesGroup.Text = L.T("Candidates");
            logGroup.Text = L.T("Logs");
            browseButton.Text = L.T("Browse");
            analyzeButton.Text = L.T("Analyze");
            cancelButton.Text = L.Portuguese ? "Cancelar" : "Cancel";
            extractButton.Text = L.T("Extract");
            referenceButton.Text = L.T("Reference");
            compareButton.Text = L.T("Compare");
            hexToBinButton.Text = L.T("HexToBin");
            binToHexButton.Text = L.T("BinToHex");
            saveReportButton.Text = L.T("SaveLog");
            candidates.Columns[1].Text = L.T("Valid");
            candidates.Columns[2].Text = L.T("Encoding");
            candidates.Columns[3].Text = L.T("Offset");
            candidates.Columns[4].Text = L.T("Records");
            candidates.Columns[5].Text = L.T("Bytes");
            candidates.Columns[6].Text = L.T("AddressRange");
            if (currentAnalysis == null) status.Text = L.T("Ready");
        }

        private void BrowsePackage(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog { Filter = L.T("PackageFilter"), CheckFileExists = true, Multiselect = false })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    packagePath.Text = dialog.FileName;
                    currentAnalysis = null;
                    candidates.Items.Clear();
                    details.Clear();
                    packageInfo.Clear();
                    UpdateActions();
                    WriteLog("Selected package: " + Path.GetFileName(dialog.FileName));
                }
            }
        }

        private async Task AnalyzeAsync()
        {
            if (String.IsNullOrWhiteSpace(packagePath.Text))
            {
                MessageBox.Show(this, L.T("SelectFirst"), L.T("Warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SetBusy(true);
            cancelRequested = false;
            status.Text = L.T("Analyzing");
            progress.Style = ProgressBarStyle.Marquee;
            WriteLog("Static analysis started. The input file will not be executed.");
            try
            {
                string path = packagePath.Text;
                PackageAnalysisResult analysis = await Task.Run(delegate { return PackageAnalyzer.Analyze(path, delegate { return cancelRequested; }); });
                currentAnalysis = analysis;
                ShowAnalysis(analysis);
                status.Text = analysis.Pe.IsPortableExecutable ? L.T("Done") : L.T("InvalidPe") + analysis.Pe.Error;
            }
            catch (OperationCanceledException)
            {
                status.Text = L.Portuguese ? "Análise cancelada com segurança." : "Analysis cancelled safely.";
                WriteLog("Analysis cancelled. No output was created.");
            }
            catch (Exception ex)
            {
                status.Text = L.T("Error") + ": " + ex.Message;
                WriteLog("ERROR: " + ex);
                MessageBox.Show(this, ex.Message, L.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                progress.Style = ProgressBarStyle.Blocks;
                progress.Value = 0;
                SetBusy(false);
            }
        }

        private void ShowAnalysis(PackageAnalysisResult analysis)
        {
            candidates.Items.Clear();
            PeAnalysisResult pe = analysis.Pe;
            StringBuilder info = new StringBuilder();
            info.AppendLine((L.Portuguese ? "Arquivo: " : "File: ") + analysis.PackageName);
            info.AppendLine("SHA-256: " + pe.FileSha256);
            info.AppendLine((L.Portuguese ? "Tamanho: " : "Size: ") + pe.FileSize + " bytes | PE: " + pe.IsPortableExecutable + " | " + (L.Portuguese ? "Arquitetura: " : "Architecture: ") + pe.Architecture);
            info.AppendLine("CLR: " + pe.HasClrHeader + " | " + (L.Portuguese ? "Tabela de certificados: " : "Certificate table: ") + pe.HasCertificateTable + " | Overlay: " + pe.OverlaySize + " bytes");
            if (!pe.IsPortableExecutable) info.AppendLine((L.Portuguese ? "Erro: " : "Error: ") + pe.Error);
            packageInfo.Text = info.ToString();
            foreach (FirmwareCandidate value in analysis.Candidates)
            {
                string range = value.Hex.StartAddress.HasValue ? "0x" + value.Hex.StartAddress.Value.ToString("X8") + "–0x" + value.Hex.EndAddress.Value.ToString("X8") : "n/a";
                ListViewItem item = new ListViewItem(value.Id.ToString());
                item.SubItems.Add(value.Hex.IsValid ? (L.Portuguese ? "Sim" : "Yes") : (L.Portuguese ? "Não" : "No"));
                item.SubItems.Add(value.EncodingName);
                item.SubItems.Add("0x" + value.FileOffset.ToString("X"));
                item.SubItems.Add(value.Hex.RecordCount.ToString());
                item.SubItems.Add(value.Hex.DataByteCount.ToString());
                item.SubItems.Add(range);
                item.Tag = value;
                candidates.Items.Add(item);
            }
            WriteLog("Package SHA-256: " + pe.FileSha256);
            WriteLog("PE architecture: " + pe.Architecture + "; CLR: " + pe.HasClrHeader + "; candidates: " + analysis.Candidates.Count);
            if (analysis.Candidates.Count == 0) WriteLog(L.T("NoCandidate"));
            else candidates.Items[0].Selected = true;
            UpdateActions();
        }

        private void CandidateSelected(object sender, EventArgs e)
        {
            FirmwareCandidate selected = SelectedCandidate();
            if (selected == null) { details.Clear(); UpdateActions(); return; }
            details.Text = Reports.PackageReport(currentAnalysis, selected) + Environment.NewLine + Preview(selected.ExportText);
            UpdateActions();
        }

        private static string Preview(string text)
        {
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            StringBuilder preview = new StringBuilder();
            preview.AppendLine();
            preview.AppendLine(L.Portuguese ? "Prévia:" : "Preview:");
            for (int i = 0; i < Math.Min(3, lines.Length); i++) if (lines[i].Length > 0) preview.AppendLine(lines[i]);
            if (lines.Length > 6) preview.AppendLine("...");
            for (int i = Math.Max(3, lines.Length - 3); i < lines.Length; i++) if (i >= 0 && lines[i].Length > 0) preview.AppendLine(lines[i]);
            return preview.ToString();
        }

        private void ExtractCandidate(object sender, EventArgs e)
        {
            FirmwareCandidate selected = SelectedCandidate();
            if (selected == null) return;
            if (!selected.Hex.IsValid && MessageBox.Show(this, L.T("InvalidExport"), L.T("Warning"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string baseName = Reports.SafeOutputBaseName(currentAnalysis.PackageName) + "_candidate_" + selected.Id.ToString("00") + (selected.Hex.IsValid ? "" : "_INVALID");
            using (SaveFileDialog dialog = new SaveFileDialog { Filter = L.T("HexFilter"), FileName = baseName + ".hex", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllBytes(dialog.FileName, selected.ExportBytes);
                WriteSiblingWithoutOverwrite(Path.ChangeExtension(dialog.FileName, ".report.txt"), Reports.PackageReport(currentAnalysis, selected));
                WriteSiblingWithoutOverwrite(Path.ChangeExtension(dialog.FileName, ".manifest.json"), Reports.PackageManifestJson(currentAnalysis, selected));
                WriteLog("Extracted: " + Path.GetFileName(dialog.FileName) + " SHA-256 " + selected.Hex.ContentSha256);
                MessageBox.Show(this, L.T("Exported") + Environment.NewLine + selected.Hex.ContentSha256, L.T("Title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void SelectReference(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog { Filter = L.T("HexFilter"), CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                byte[] bytes = File.ReadAllBytes(dialog.FileName);
                referenceHex = IntelHexParser.ParseBytes(bytes, Path.GetFileName(dialog.FileName));
                referencePath = dialog.FileName;
                WriteLog("Reference selected: " + Path.GetFileName(referencePath) + " SHA-256 " + referenceHex.ContentSha256 + " valid=" + referenceHex.IsValid);
                UpdateActions();
            }
        }

        private void CompareReference(object sender, EventArgs e)
        {
            FirmwareCandidate selected = SelectedCandidate();
            if (selected == null || referenceHex == null) return;
            ComparisonResult value = HexComparer.Compare(selected.Hex, referenceHex, 100);
            string report = Reports.ComparisonReport(selected.Hex, referenceHex, value);
            details.Text = report;
            WriteLog("Comparison with " + Path.GetFileName(referencePath) + ": logicalEqual=" + value.LogicalEqual + ", different=" + value.DifferentBytes + ", onlyCandidate=" + value.OnlyLeftBytes + ", onlyReference=" + value.OnlyRightBytes);
        }

        private void SaveReport(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog { Filter = L.T("ReportFilter"), FileName = "radtel-extractor-report.txt", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dialog.FileName, log.Text + Environment.NewLine + Environment.NewLine + details.Text, new UTF8Encoding(false));
            }
        }

        private void ConvertHexToBin(object sender, EventArgs e)
        {
            using (OpenFileDialog input = new OpenFileDialog { Filter = L.T("HexFilter"), CheckFileExists = true })
            {
                if (input.ShowDialog(this) != DialogResult.OK) return;
                byte[] source = File.ReadAllBytes(input.FileName);
                HexParseResult parsed = IntelHexParser.ParseBytes(source, Path.GetFileName(input.FileName));
                if (!parsed.IsValid)
                {
                    MessageBox.Show(this, L.Portuguese ? "O arquivo HEX não é válido e não pode ser convertido com segurança." : "The HEX file is invalid and cannot be converted safely.", L.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                using (HexToBinOptionsDialog options = new HexToBinOptionsDialog(parsed))
                {
                    if (options.ShowDialog(this) != DialogResult.OK) return;
                    BinaryConversionResult converted = HexBinConverter.HexToBinary(parsed, options.FillByte);
                    using (SaveFileDialog output = new SaveFileDialog { Filter = "Binary file (*.bin)|*.bin|All files (*.*)|*.*", FileName = Path.GetFileNameWithoutExtension(input.FileName) + ".bin", OverwritePrompt = true })
                    {
                        if (output.ShowDialog(this) != DialogResult.OK) return;
                        File.WriteAllBytes(output.FileName, converted.Bytes);
                        string report = "HEX -> BIN" + Environment.NewLine + (L.Portuguese ? "SHA-256 da entrada: " : "Input SHA-256: ") + parsed.ContentSha256 + Environment.NewLine + (L.Portuguese ? "SHA-256 da saída: " : "Output SHA-256: ") + IntelHexParser.Sha256(converted.Bytes) + Environment.NewLine + (L.Portuguese ? "Endereço-base: 0x" : "Base address: 0x") + converted.BaseAddress.ToString("X8") + Environment.NewLine + (L.Portuguese ? "Endereço final: 0x" : "End address: 0x") + converted.EndAddress.ToString("X8") + Environment.NewLine + (L.Portuguese ? "Byte de preenchimento: 0x" : "Fill byte: 0x") + converted.FillByte.ToString("X2") + Environment.NewLine + (L.Portuguese ? "Bytes de lacuna preenchidos: " : "Gap bytes filled: ") + converted.FilledGapBytes;
                        WriteSiblingWithoutOverwrite(Path.ChangeExtension(output.FileName, ".conversion.txt"), report);
                        details.Text = report;
                        WriteLog("HEX -> BIN: " + Path.GetFileName(output.FileName) + " SHA-256 " + IntelHexParser.Sha256(converted.Bytes));
                    }
                }
            }
        }

        private void ConvertBinToHex(object sender, EventArgs e)
        {
            using (OpenFileDialog input = new OpenFileDialog { Filter = "Binary file (*.bin)|*.bin|All files (*.*)|*.*", CheckFileExists = true })
            {
                if (input.ShowDialog(this) != DialogResult.OK) return;
                byte[] source = File.ReadAllBytes(input.FileName);
                if (source.Length == 0 || source.Length > HexBinConverter.MaximumBinarySize)
                {
                    MessageBox.Show(this, L.Portuguese ? "O BIN está vazio ou ultrapassa o limite seguro de 256 MiB." : "The BIN is empty or exceeds the 256 MiB safety limit.", L.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                using (BinToHexOptionsDialog options = new BinToHexOptionsDialog(source.Length))
                {
                    if (options.ShowDialog(this) != DialogResult.OK) return;
                    string generated = HexBinConverter.BinaryToHex(source, options.BaseAddress, options.RecordSize);
                    byte[] generatedBytes = Encoding.ASCII.GetBytes(generated);
                    HexParseResult validation = IntelHexParser.ParseBytes(generatedBytes, Path.GetFileNameWithoutExtension(input.FileName) + ".hex");
                    if (!validation.IsValid || validation.Memory.Count != source.Length)
                        throw new InvalidDataException("Internal validation of the generated Intel HEX failed.");
                    using (SaveFileDialog output = new SaveFileDialog { Filter = L.T("HexFilter"), FileName = Path.GetFileNameWithoutExtension(input.FileName) + ".hex", OverwritePrompt = true })
                    {
                        if (output.ShowDialog(this) != DialogResult.OK) return;
                        File.WriteAllBytes(output.FileName, generatedBytes);
                        uint end = checked(options.BaseAddress + (uint)source.Length - 1);
                        string report = "BIN -> HEX" + Environment.NewLine + (L.Portuguese ? "SHA-256 da entrada: " : "Input SHA-256: ") + IntelHexParser.Sha256(source) + Environment.NewLine + (L.Portuguese ? "SHA-256 da saída: " : "Output SHA-256: ") + validation.ContentSha256 + Environment.NewLine + (L.Portuguese ? "Endereço-base: 0x" : "Base address: 0x") + options.BaseAddress.ToString("X8") + Environment.NewLine + (L.Portuguese ? "Endereço final: 0x" : "End address: 0x") + end.ToString("X8") + Environment.NewLine + (L.Portuguese ? "Bytes por registro: " : "Record size: ") + options.RecordSize + Environment.NewLine + (L.Portuguese ? "Validação do HEX gerado: APROVADO" : "Generated HEX validation: PASS");
                        WriteSiblingWithoutOverwrite(Path.ChangeExtension(output.FileName, ".conversion.txt"), report);
                        details.Text = report;
                        WriteLog("BIN -> HEX: " + Path.GetFileName(output.FileName) + " SHA-256 " + validation.ContentSha256 + " validation=PASS");
                    }
                }
            }
        }

        private static void WriteSiblingWithoutOverwrite(string path, string content)
        {
            string target = path;
            if (File.Exists(target)) target = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + Path.GetExtension(path));
            File.WriteAllText(target, content, new UTF8Encoding(false));
        }

        private FirmwareCandidate SelectedCandidate()
        {
            return candidates.SelectedItems.Count == 0 ? null : candidates.SelectedItems[0].Tag as FirmwareCandidate;
        }

        private void SetBusy(bool busy)
        {
            browseButton.Enabled = !busy;
            analyzeButton.Enabled = !busy;
            cancelButton.Enabled = busy;
            languageBox.Enabled = !busy;
            UpdateActions();
        }

        private void UpdateActions()
        {
            bool selected = SelectedCandidate() != null;
            extractButton.Enabled = selected;
            referenceButton.Enabled = currentAnalysis != null;
            compareButton.Enabled = selected && referenceHex != null;
            hexToBinButton.Enabled = true;
            binToHexButton.Enabled = true;
            saveReportButton.Enabled = log.TextLength > 0 || details.TextLength > 0;
        }

        private void WriteLog(string message)
        {
            log.AppendText("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine);
            UpdateActions();
        }
    }
}
