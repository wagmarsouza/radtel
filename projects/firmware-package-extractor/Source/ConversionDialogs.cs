using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace RadtelFirmwareExtractor
{
    internal sealed class HexToBinOptionsDialog : Form
    {
        private readonly ComboBox fill = new ComboBox();
        public byte FillByte { get { return fill.SelectedIndex == 0 ? (byte)0xFF : (byte)0x00; } }

        public HexToBinOptionsDialog(HexParseResult value)
        {
            Text = L.Portuguese ? "Opções HEX → BIN" : "HEX → BIN options";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ClientSize = new Size(500, 235);
            long rangeSize = (long)value.EndAddress.Value - value.StartAddress.Value + 1L;
            long gapBytes = rangeSize - value.Memory.Count;
            Label info = new Label { Left = 15, Top = 15, Width = 470, Height = 80, Text = (L.Portuguese ? "Intervalo convertido: " : "Converted range: ") + "0x" + value.StartAddress.Value.ToString("X8") + "–0x" + value.EndAddress.Value.ToString("X8") + Environment.NewLine + (L.Portuguese ? "Tamanho final: " : "Final size: ") + rangeSize + " bytes" + Environment.NewLine + (gapBytes == 0 ? (L.Portuguese ? "Não existem lacunas; a escolha abaixo não altera os dados." : "There are no gaps; the choice below does not change the data.") : (L.Portuguese ? "Lacunas encontradas: " + gapBytes + " bytes. Escolha como preenchê-las:" : "Gaps found: " + gapBytes + " bytes. Choose how to fill them:")) };
            fill.Left = 15; fill.Top = 105; fill.Width = 470; fill.DropDownStyle = ComboBoxStyle.DropDownList;
            fill.Items.AddRange(new object[] {
                L.Portuguese ? "Recomendado — flash apagada (0xFF)" : "Recommended — erased flash (0xFF)",
                L.Portuguese ? "Avançado — preencher com zeros (0x00)" : "Advanced — zero fill (0x00)"
            }); fill.SelectedIndex = 0;
            Controls.Add(new Label { Left = 15, Top = 145, Width = 470, Height = 36, Text = L.Portuguese ? "O arquivo HEX original não será modificado. O relatório registrará esta escolha." : "The original HEX file is not modified. The report records this choice." });
            Button ok = new Button { Text = L.Portuguese ? "Gerar BIN" : "Generate BIN", DialogResult = DialogResult.OK, Left = 285, Top = 195, Width = 105 };
            Button cancel = new Button { Text = L.Portuguese ? "Cancelar" : "Cancel", DialogResult = DialogResult.Cancel, Left = 400, Top = 195, Width = 80 };
            Controls.AddRange(new Control[] { info, fill, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
        }
    }

    internal sealed class BinToHexOptionsDialog : Form
    {
        private readonly ComboBox preset = new ComboBox();
        private readonly TextBox address = new TextBox();
        private readonly NumericUpDown recordSize = new NumericUpDown();
        private readonly Label range = new Label();
        private readonly int binaryLength;
        public uint BaseAddress { get; private set; }
        public int RecordSize { get { return (int)recordSize.Value; } }

        public BinToHexOptionsDialog(int inputLength)
        {
            binaryLength = inputLength;
            Text = L.Portuguese ? "Opções BIN → HEX" : "BIN → HEX options";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;
            ClientSize = new Size(500, 265);
            Controls.Add(new Label { Left = 15, Top = 18, Width = 465, Height = 34, Text = L.Portuguese ? "Onde estes bytes devem começar na memória? Para firmware RT-1000, use a opção recomendada." : "Where should these bytes begin in memory? For RT-1000 firmware, use the recommended option." });
            preset.Left = 15; preset.Top = 56; preset.Width = 465; preset.DropDownStyle = ComboBoxStyle.DropDownList;
            preset.Items.AddRange(new object[] {
                L.Portuguese ? "RT-1000 / RT-1000 Pro — recomendado (0x08002800)" : "RT-1000 / RT-1000 Pro — recommended (0x08002800)",
                L.Portuguese ? "Início da flash (0x08000000)" : "Flash start (0x08000000)",
                L.Portuguese ? "Personalizado — avançado" : "Custom — advanced"
            });
            preset.SelectedIndex = 0; preset.SelectedIndexChanged += PresetChanged; Controls.Add(preset);
            Controls.Add(new Label { Left = 15, Top = 98, Width = 200, Text = L.Portuguese ? "Endereço personalizado:" : "Custom address:" });
            address.Left = 230; address.Top = 94; address.Width = 250; address.Text = "08002800"; address.Enabled = false; address.TextChanged += delegate { UpdateRange(); }; Controls.Add(address);
            Controls.Add(new Label { Left = 15, Top = 136, Width = 200, Text = L.Portuguese ? "Bytes por linha (avançado):" : "Bytes per line (advanced):" });
            recordSize.Left = 230; recordSize.Top = 132; recordSize.Width = 250; recordSize.Minimum = 1; recordSize.Maximum = 255; recordSize.Value = 16; Controls.Add(recordSize);
            range.Left = 15; range.Top = 172; range.Width = 465; range.Height = 38; Controls.Add(range);
            Button ok = new Button { Text = L.Portuguese ? "Gerar HEX" : "Generate HEX", Left = 285, Top = 220, Width = 105 };
            ok.Click += ValidateAndClose;
            Button cancel = new Button { Text = L.Portuguese ? "Cancelar" : "Cancel", DialogResult = DialogResult.Cancel, Left = 400, Top = 220, Width = 80 };
            Controls.AddRange(new Control[] { ok, cancel }); CancelButton = cancel;
            UpdateRange();
        }

        private void PresetChanged(object sender, EventArgs e)
        {
            if (preset.SelectedIndex == 0) address.Text = "08002800";
            else if (preset.SelectedIndex == 1) address.Text = "08000000";
            address.Enabled = preset.SelectedIndex == 2;
            UpdateRange();
        }

        private void UpdateRange()
        {
            string value = address.Text.Trim();
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) value = value.Substring(2);
            uint parsed;
            if (!UInt32.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed) || binaryLength <= 0 || (ulong)parsed + (ulong)binaryLength - 1UL > uint.MaxValue)
                range.Text = L.Portuguese ? "Intervalo calculado: endereço inválido." : "Calculated range: invalid address.";
            else
                range.Text = (L.Portuguese ? "Intervalo que será gravado no HEX: " : "Range encoded in the HEX: ") + "0x" + parsed.ToString("X8") + "–0x" + ((uint)(parsed + binaryLength - 1)).ToString("X8") + Environment.NewLine + (L.Portuguese ? "O HEX será validado automaticamente antes de salvar." : "The HEX will be validated automatically before saving.");
        }

        private void ValidateAndClose(object sender, EventArgs e)
        {
            string value = address.Text.Trim();
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) value = value.Substring(2);
            uint parsed;
            if (!UInt32.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed))
            {
                MessageBox.Show(this, L.Portuguese ? "Endereço-base hexadecimal inválido." : "Invalid hexadecimal base address.", L.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            BaseAddress = parsed;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
