using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Management;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RadtelUniversalUploader
{
    internal sealed class PortItem
    {
        public string PortName;
        public string Description;
        public override string ToString() { return String.IsNullOrEmpty(Description) ? PortName : PortName + " — " + Description; }
    }

    internal sealed class MainForm : Form
    {
        private readonly ComboBox portCombo = new ComboBox();
        private readonly ComboBox modelCombo = new ComboBox();
        private readonly ComboBox scenarioCombo = new ComboBox();
        private readonly TextBox filePath = new TextBox();
        private readonly TextBox firmwareInfo = new TextBox();
        private readonly TextBox validationInfo = new TextBox();
        private readonly RichTextBox logBox = new RichTextBox();
        private readonly Button validateButton = new Button();
        private readonly Button simulateButton = new Button();
        private readonly Button updateButton = new Button();
        private readonly Button browseButton = new Button();
        private readonly Button refreshButton = new Button();
        private readonly ProgressBar progress = new ProgressBar();
        private readonly Label communicationState = new Label();
        private readonly Label currentStage = new Label();
        private readonly Label progressDetail = new Label();
        private HexParseResult parsedFirmware;
        private CompatibilityResult compatibility;
        private bool busy;

        public MainForm()
        {
            Text = "Radtel RT-1000 / RT-1000 Pro — Carregador Universal de Firmware";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1000, 720);
            Size = new Size(1120, 800);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(245, 247, 250);
            AutoScaleMode = AutoScaleMode.Dpi;
            BuildUi();
            RefreshPorts();
            Log("Aplicativo iniciado em modo seguro. Nenhuma porta serial foi aberta.");
            Log("O botão de atualização real só será habilitado após validação e seleção explícita de uma porta.");
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(14);
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 205F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 64));
            Controls.Add(root);

            Label title = new Label();
            title.Text = "Radtel RT-1000 / RT-1000 Pro — Carregador Universal de Firmware";
            title.Font = new Font("Segoe UI Semibold", 17F);
            title.ForeColor = Color.FromArgb(24, 49, 83);
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 12);
            root.Controls.Add(title, 0, 0);

            TableLayoutPanel upper = new TableLayoutPanel();
            upper.Dock = DockStyle.Fill;
            upper.AutoSize = false;
            upper.ColumnCount = 2;
            upper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            upper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            upper.Controls.Add(BuildCommunicationGroup(), 0, 0);
            upper.Controls.Add(BuildFirmwareGroup(), 1, 0);
            root.Controls.Add(upper, 0, 1);

            TableLayoutPanel middle = new TableLayoutPanel();
            middle.Dock = DockStyle.Fill;
            middle.ColumnCount = 2;
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            middle.Controls.Add(BuildValidationGroup(), 0, 0);
            middle.Controls.Add(BuildUpdateGroup(), 1, 0);
            root.Controls.Add(middle, 0, 2);

            root.Controls.Add(BuildProgressPanel(), 0, 3);
            root.Controls.Add(BuildLogGroup(), 0, 4);
        }

        private GroupBox BuildCommunicationGroup()
        {
            GroupBox group = Group("Comunicação");
            group.MinimumSize = new Size(0, 195);
            TableLayoutPanel p = Grid(3, 3);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            p.Controls.Add(LabelFor("Modelo:"), 0, 0);
            modelCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            modelCombo.Items.Add("RT-1000 Pro (mapa comprovado)");
            modelCombo.Items.Add("RT-1000 (V1.23 oficial compartilhado)");
            modelCombo.SelectedIndex = 0;
            modelCombo.Dock = DockStyle.Fill;
            modelCombo.SelectedIndexChanged += delegate { Reevaluate(); };
            p.Controls.Add(modelCombo, 1, 0);
            p.SetColumnSpan(modelCombo, 2);
            p.Controls.Add(LabelFor("Porta:"), 0, 1);
            portCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            portCombo.Dock = DockStyle.Fill;
            portCombo.SelectedIndexChanged += delegate { UpdateButtons(); };
            p.Controls.Add(portCombo, 1, 1);
            refreshButton.Text = "Atualizar portas";
            refreshButton.AutoSize = true;
            refreshButton.Click += delegate { RefreshPorts(); };
            p.Controls.Add(refreshButton, 2, 1);
            p.Controls.Add(LabelFor("Estado:"), 0, 2);
            communicationState.Text = "Desconectado — porta fechada";
            communicationState.ForeColor = Color.FromArgb(128, 70, 15);
            communicationState.AutoSize = true;
            communicationState.Padding = new Padding(0, 5, 0, 0);
            p.Controls.Add(communicationState, 1, 2);
            p.SetColumnSpan(communicationState, 2);
            group.Controls.Add(p);
            return group;
        }

        private GroupBox BuildFirmwareGroup()
        {
            GroupBox group = Group("Firmware Intel HEX");
            group.MinimumSize = new Size(0, 195);
            TableLayoutPanel p = Grid(2, 3);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            filePath.Dock = DockStyle.Fill;
            filePath.ReadOnly = true;
            p.Controls.Add(filePath, 0, 0);
            browseButton.Text = "Procurar arquivo…";
            browseButton.AutoSize = true;
            browseButton.Click += BrowseFirmware;
            p.Controls.Add(browseButton, 1, 0);
            firmwareInfo.Multiline = true;
            firmwareInfo.ReadOnly = true;
            firmwareInfo.ScrollBars = ScrollBars.Vertical;
            firmwareInfo.BackColor = Color.White;
            firmwareInfo.Dock = DockStyle.Fill;
            p.Controls.Add(firmwareInfo, 0, 1);
            p.SetColumnSpan(firmwareInfo, 2);
            validateButton.Text = "VALIDAR FIRMWARE";
            validateButton.Font = new Font(Font, FontStyle.Bold);
            validateButton.Height = 34;
            validateButton.Dock = DockStyle.Fill;
            validateButton.Enabled = false;
            validateButton.Click += ValidateFirmware;
            p.Controls.Add(validateButton, 0, 2);
            p.SetColumnSpan(validateButton, 2);
            group.Controls.Add(p);
            return group;
        }

        private GroupBox BuildValidationGroup()
        {
            GroupBox group = Group("Validação offline e compatibilidade");
            validationInfo.Multiline = true;
            validationInfo.ReadOnly = true;
            validationInfo.ScrollBars = ScrollBars.Both;
            validationInfo.WordWrap = false;
            validationInfo.BackColor = Color.White;
            validationInfo.Dock = DockStyle.Fill;
            validationInfo.Text = "Selecione um arquivo e clique em VALIDAR FIRMWARE.";
            group.Controls.Add(validationInfo);
            return group;
        }

        private GroupBox BuildUpdateGroup()
        {
            GroupBox group = Group("Simulação e atualização");
            TableLayoutPanel p = Grid(2, 4);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            p.Controls.Add(LabelFor("Cenário dry run:"), 0, 0);
            scenarioCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            scenarioCombo.Items.Add("Normal");
            scenarioCombo.Items.Add("Timeout + retransmissão simulada");
            scenarioCombo.Items.Add("Resposta inesperada");
            scenarioCombo.Items.Add("Interrupção simulada");
            scenarioCombo.SelectedIndex = 0;
            scenarioCombo.Dock = DockStyle.Fill;
            p.Controls.Add(scenarioCombo, 1, 0);
            simulateButton.Text = "EXECUTAR SIMULAÇÃO / DRY RUN";
            simulateButton.Height = 38;
            simulateButton.Dock = DockStyle.Fill;
            simulateButton.Enabled = false;
            simulateButton.Click += RunSimulation;
            p.Controls.Add(simulateButton, 0, 1);
            p.SetColumnSpan(simulateButton, 2);
            updateButton.Text = "INICIAR ATUALIZAÇÃO REAL";
            updateButton.Font = new Font(Font, FontStyle.Bold);
            updateButton.ForeColor = Color.White;
            updateButton.BackColor = Color.FromArgb(174, 49, 49);
            updateButton.FlatStyle = FlatStyle.Flat;
            updateButton.Height = 42;
            updateButton.Dock = DockStyle.Fill;
            updateButton.Enabled = false;
            updateButton.Click += RunRealUpdate;
            p.Controls.Add(updateButton, 0, 2);
            p.SetColumnSpan(updateButton, 2);
            Label warning = new Label();
            warning.Text = "A atualização real nunca inicia automaticamente. Não há cancelamento após o comando UPDATE, pois o protocolo original não comprova interrupção segura.";
            warning.ForeColor = Color.FromArgb(145, 52, 52);
            warning.AutoSize = true;
            warning.MaximumSize = new Size(500, 0);
            p.Controls.Add(warning, 0, 3);
            p.SetColumnSpan(warning, 2);
            group.Controls.Add(p);
            return group;
        }

        private Control BuildProgressPanel()
        {
            TableLayoutPanel p = Grid(2, 2);
            p.Margin = new Padding(3, 7, 3, 7);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            progress.Dock = DockStyle.Fill;
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Height = 22;
            p.Controls.Add(progress, 0, 0);
            progressDetail.Text = "0% — 0 / 251.904 bytes";
            progressDetail.TextAlign = ContentAlignment.MiddleRight;
            progressDetail.Dock = DockStyle.Fill;
            p.Controls.Add(progressDetail, 1, 0);
            currentStage.Text = "Etapa atual: aguardando firmware";
            currentStage.AutoSize = true;
            p.Controls.Add(currentStage, 0, 1);
            p.SetColumnSpan(currentStage, 2);
            return p;
        }

        private GroupBox BuildLogGroup()
        {
            GroupBox group = Group("Log em tempo real");
            TableLayoutPanel p = Grid(1, 2);
            p.AutoSize = false;
            p.RowStyles.Clear();
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            logBox.Dock = DockStyle.Fill;
            logBox.ReadOnly = true;
            logBox.BackColor = Color.FromArgb(21, 27, 35);
            logBox.ForeColor = Color.FromArgb(221, 230, 237);
            logBox.Font = new Font("Consolas", 9F);
            logBox.WordWrap = false;
            p.Controls.Add(logBox, 0, 0);
            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            Button copy = new Button(); copy.Text = "Copiar log"; copy.AutoSize = true;
            copy.Click += delegate { if (logBox.TextLength > 0) Clipboard.SetText(logBox.Text); };
            Button export = new Button(); export.Text = "Exportar log…"; export.AutoSize = true;
            export.Click += ExportLog;
            buttons.Controls.Add(copy); buttons.Controls.Add(export);
            p.Controls.Add(buttons, 0, 1);
            group.Controls.Add(p);
            return group;
        }

        private static GroupBox Group(string text)
        {
            GroupBox g = new GroupBox();
            g.Text = text;
            g.Dock = DockStyle.Fill;
            g.Padding = new Padding(10);
            g.Margin = new Padding(4);
            return g;
        }

        private static TableLayoutPanel Grid(int columns, int rows)
        {
            TableLayoutPanel p = new TableLayoutPanel();
            p.Dock = DockStyle.Fill;
            p.AutoSize = true;
            p.ColumnCount = columns;
            p.RowCount = rows;
            return p;
        }

        private static Label LabelFor(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Padding = new Padding(0, 5, 5, 0);
            return label;
        }

        private void BrowseFirmware(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Selecionar firmware Intel HEX";
                dialog.Filter = "Firmware Intel HEX (*.hex)|*.hex|Todos os arquivos (*.*)|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                filePath.Text = dialog.FileName;
                firmwareInfo.Text = "Arquivo: " + Path.GetFileName(dialog.FileName) + Environment.NewLine +
                                    "Tamanho em disco: " + new FileInfo(dialog.FileName).Length.ToString("N0") + " bytes" + Environment.NewLine +
                                    "Aguardando validação offline.";
                parsedFirmware = null;
                compatibility = null;
                validationInfo.Text = "Ainda não validado.";
                validateButton.Enabled = true;
                UpdateButtons();
                Log("Firmware selecionado: " + dialog.FileName);
            }
        }

        private void ValidateFirmware(object sender, EventArgs e)
        {
            if (String.IsNullOrWhiteSpace(filePath.Text)) return;
            try
            {
                SetBusy(true, "Validando firmware offline");
                parsedFirmware = IntelHexParser.Parse(filePath.Text);
                Reevaluate();
                ShowFirmwareInfo();
                ShowValidation();
                Log("Validação offline concluída: " + (parsedFirmware.IsValid ? "integridade válida" : "FALHA") + ".");
                Log("SHA-256 do arquivo: " + parsedFirmware.FileSha256);
                Log("SHA-256 da imagem de protocolo: " + parsedFirmware.ProtocolImageSha256);
                foreach (string error in parsedFirmware.Errors) Log("ERRO: " + error);
                foreach (string warning in parsedFirmware.Warnings) Log("AVISO: " + warning);
            }
            catch (Exception ex)
            {
                parsedFirmware = null;
                compatibility = null;
                validationInfo.Text = "Falha inesperada: " + ex.Message;
                Log("ERRO ao validar: " + ex);
            }
            finally
            {
                SetBusy(false, parsedFirmware != null && parsedFirmware.IsValid ? "Firmware validado" : "Validação falhou");
                UpdateButtons();
            }
        }

        private void Reevaluate()
        {
            RadioModel model = modelCombo.SelectedIndex == 1 ? RadioModel.Rt1000 : RadioModel.Rt1000Pro;
            compatibility = FirmwarePolicy.Evaluate(parsedFirmware, model);
            if (parsedFirmware != null) ShowValidation();
            UpdateButtons();
        }

        private void ShowFirmwareInfo()
        {
            if (parsedFirmware == null) return;
            StringBuilder text = new StringBuilder();
            text.AppendLine("Arquivo: " + parsedFirmware.FileName + " (" + parsedFirmware.FileSize.ToString("N0") + " bytes)");
            text.AppendLine("SHA-256: " + parsedFirmware.FileSha256);
            text.AppendLine("Registros: " + parsedFirmware.RecordCount.ToString("N0") + " | Dados: " + parsedFirmware.DataByteCount.ToString("N0") + " bytes");
            text.AppendLine("Endereços: " + Address(parsedFirmware.StartAddress) + " – " + Address(parsedFirmware.EndAddress) + " | Segmentos: " + parsedFirmware.Segments.Count);
            text.AppendLine("Versão no conteúdo: " + (parsedFirmware.DetectedVersion ?? "não encontrada") + " | Data: " + (parsedFirmware.DetectedDate ?? "não encontrada"));
            firmwareInfo.Text = text.ToString();
        }

        private void ShowValidation()
        {
            if (parsedFirmware == null || compatibility == null) return;
            StringBuilder text = new StringBuilder();
            text.AppendLine(parsedFirmware.IsValid ? "INTEGRIDADE: VÁLIDA" : "INTEGRIDADE: INVÁLIDA");
            text.AppendLine(compatibility.Summary);
            text.AppendLine();
            foreach (string check in compatibility.Checks) text.AppendLine(check);
            foreach (string error in parsedFirmware.Errors) text.AppendLine("ERRO — " + error);
            foreach (string warning in parsedFirmware.Warnings) text.AppendLine("AVISO — " + warning);
            if (!parsedFirmware.StartLinearAddress.HasValue)
                text.AppendLine("AVISO — registro Start Linear Address (tipo 05) ausente; opcional para a imagem entregue pelo protocolo original.");
            text.AppendLine("Imagem entregue à rotina original: " + IntelHexParser.ProtocolImageLength.ToString("N0") + " bytes, zero-fill preservado.");
            text.AppendLine("SHA-256 da imagem: " + parsedFirmware.ProtocolImageSha256);
            validationInfo.Text = text.ToString();
        }

        private async void RunSimulation(object sender, EventArgs e)
        {
            if (parsedFirmware == null || compatibility == null || !compatibility.CanSimulate) return;
            SetBusy(true, "Executando simulação");
            progress.Value = 0;
            SimulationScenario scenario = (SimulationScenario)Math.Max(0, scenarioCombo.SelectedIndex);
            try
            {
                await Task.Run(delegate
                {
                    new DryRunSimulator().Run(parsedFirmware.ProtocolImage, scenario, LogThreadSafe, ReportProgressThreadSafe);
                });
                Log("RESULTADO DRY RUN: SUCESSO.");
                currentStage.Text = "Etapa atual: simulação concluída";
            }
            catch (Exception ex)
            {
                Log("RESULTADO DRY RUN: falha simulada — " + ex.Message);
                currentStage.Text = "Etapa atual: falha simulada";
            }
            finally { SetBusy(false, currentStage.Text.Replace("Etapa atual: ", "")); }
        }

        private async void RunRealUpdate(object sender, EventArgs e)
        {
            PortItem selected = portCombo.SelectedItem as PortItem;
            if (selected == null || parsedFirmware == null || compatibility == null || !compatibility.CanRealUpdate) return;
            string confirmation = "Você está prestes a iniciar uma atualização REAL em " + selected.PortName + ".\r\n\r\n" +
                                  "Modelo selecionado: " + modelCombo.SelectedItem + "\r\n" +
                                  "Firmware: " + parsedFirmware.FileName + "\r\n" +
                                  "SHA-256: " + parsedFirmware.FileSha256 + "\r\n\r\n" +
                                  "Após o comando UPDATE não há cancelamento seguro comprovado. Continuar?";
            if (MessageBox.Show(this, confirmation, "Confirmação obrigatória", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                Log("Atualização real cancelada antes da abertura da porta.");
                return;
            }

            SetBusy(true, "Atualização real em andamento");
            communicationState.Text = "Conectando a " + selected.PortName;
            communicationState.ForeColor = Color.DarkOrange;
            progress.Value = 0;
            try
            {
                await Task.Run(delegate
                {
                    new SerialUpdater().Run(selected.PortName, parsedFirmware.ProtocolImage, LogThreadSafe, ReportProgressThreadSafe);
                });
                communicationState.Text = "Atualização concluída; porta fechada";
                communicationState.ForeColor = Color.DarkGreen;
                currentStage.Text = "Etapa atual: sucesso";
                Log("RESULTADO FINAL: SUCESSO segundo a sequência original (sem validação em hardware além das respostas do bootloader).");
            }
            catch (Exception ex)
            {
                communicationState.Text = "Erro; porta fechada";
                communicationState.ForeColor = Color.DarkRed;
                currentStage.Text = "Etapa atual: erro";
                Log("RESULTADO FINAL: ERRO — " + ex.Message);
                MessageBox.Show(this, ex.Message, "Falha na atualização", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetBusy(false, currentStage.Text.Replace("Etapa atual: ", "")); }
        }

        private void RefreshPorts()
        {
            string previous = null;
            PortItem old = portCombo.SelectedItem as PortItem;
            if (old != null) previous = old.PortName;
            portCombo.Items.Clear();
            Dictionary<string, string> descriptions = GetPortDescriptions();
            string[] names = SerialPort.GetPortNames();
            Array.Sort(names, StringComparer.OrdinalIgnoreCase);
            foreach (string name in names)
            {
                string description;
                descriptions.TryGetValue(name, out description);
                PortItem item = new PortItem { PortName = name, Description = description };
                portCombo.Items.Add(item);
                if (String.Equals(name, previous, StringComparison.OrdinalIgnoreCase)) portCombo.SelectedItem = item;
            }
            communicationState.Text = names.Length == 0 ? "Nenhuma porta detectada — porta fechada" : names.Length + " porta(s) detectada(s) — todas fechadas";
            communicationState.ForeColor = Color.FromArgb(128, 70, 15);
            Log("Enumeração concluída: " + names.Length + " porta(s); nenhuma foi aberta.");
            UpdateButtons();
        }

        private static Dictionary<string, string> GetPortDescriptions()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'") )
                {
                    foreach (ManagementObject item in searcher.Get())
                    {
                        string name = Convert.ToString(item["Name"]);
                        int open = name.LastIndexOf("(COM", StringComparison.OrdinalIgnoreCase);
                        int close = name.LastIndexOf(')');
                        if (open >= 0 && close > open)
                        {
                            string port = name.Substring(open + 1, close - open - 1);
                            result[port] = name.Substring(0, open).Trim();
                        }
                    }
                }
            }
            catch { }
            return result;
        }

        private void UpdateButtons()
        {
            bool valid = parsedFirmware != null && parsedFirmware.IsValid && compatibility != null;
            simulateButton.Enabled = !busy && valid && compatibility.CanSimulate;
            updateButton.Enabled = !busy && valid && compatibility.CanRealUpdate && portCombo.SelectedItem != null;
            browseButton.Enabled = !busy;
            refreshButton.Enabled = !busy;
            validateButton.Enabled = !busy && !String.IsNullOrWhiteSpace(filePath.Text);
            modelCombo.Enabled = !busy;
            portCombo.Enabled = !busy;
            scenarioCombo.Enabled = !busy;
        }

        private void SetBusy(bool value, string stage)
        {
            busy = value;
            currentStage.Text = "Etapa atual: " + stage;
            UpdateButtons();
        }

        private void ReportProgressThreadSafe(UpdateProgress value)
        {
            if (InvokeRequired) { BeginInvoke(new Action<UpdateProgress>(ReportProgressThreadSafe), value); return; }
            progress.Value = Math.Max(0, Math.Min(100, value.Percent));
            string eta = value.Remaining.HasValue ? " | restante ~" + value.Remaining.Value.ToString(@"mm\:ss") : "";
            progressDetail.Text = value.Percent + "% — " + value.BytesProcessed.ToString("N0") + " / " + value.TotalBytes.ToString("N0") + " bytes";
            currentStage.Text = "Etapa atual: " + value.Stage + " | decorrido " + value.Elapsed.ToString(@"mm\:ss") + eta;
        }

        private void LogThreadSafe(string message)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(LogThreadSafe), message); return; }
            Log(message);
        }

        private void Log(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine;
            logBox.AppendText(line);
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
        }

        private void ExportLog(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Exportar log";
                dialog.Filter = "Arquivo de log (*.log)|*.log|Texto (*.txt)|*.txt";
                dialog.FileName = "Radtel_Uploader_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    File.WriteAllText(dialog.FileName, logBox.Text, new UTF8Encoding(true));
                    Log("Log exportado para " + dialog.FileName);
                }
            }
        }

        private static string Address(uint? address)
        {
            return address.HasValue ? "0x" + address.Value.ToString("X8") : "—";
        }
    }
}
