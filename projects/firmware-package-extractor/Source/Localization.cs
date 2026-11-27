using System;
using System.Collections.Generic;

namespace RadtelFirmwareExtractor
{
    internal static class L
    {
#if DEFAULT_PT
        public static bool Portuguese = true;
#else
        public static bool Portuguese = false;
#endif
        private static readonly Dictionary<string, string> Pt = new Dictionary<string, string>
        {
            {"Title", "Radtel RT-1000 / RT-1000 Pro — Extrator de Firmware de Pacotes"},
            {"Package", "Pacote de entrada"}, {"Browse", "Selecionar pacote"}, {"Analyze", "ANALISAR PACOTE"},
            {"Candidates", "Candidatos Intel HEX"}, {"Extract", "EXTRAIR HEX"}, {"Compare", "COMPARAR"},
            {"HexToBin", "HEX → BIN"}, {"BinToHex", "BIN → HEX"},
            {"Valid", "Válido"}, {"Encoding", "Codificação"}, {"Offset", "Offset"}, {"Records", "Registros"}, {"Bytes", "Bytes"}, {"AddressRange", "Intervalo de endereços"},
            {"Reference", "Selecionar HEX de referência"}, {"Logs", "Log e relatório"}, {"SaveLog", "Salvar relatório"},
            {"Ready", "Pronto. O pacote selecionado nunca será executado."}, {"Analyzing", "Analisando estaticamente..."},
            {"NoCandidate", "Nenhum candidato Intel HEX coerente foi encontrado."}, {"Done", "Análise concluída."},
            {"InvalidPe", "O arquivo não é um PE válido: "}, {"SelectFirst", "Selecione primeiro um pacote EXE."},
            {"SelectCandidate", "Selecione um candidato."}, {"Exported", "Arquivo extraído com sucesso."},
            {"Comparison", "Comparação por mapa de memória"}, {"Error", "Erro"}, {"Language", "Idioma"},
            {"Portuguese", "Português"}, {"English", "English"}, {"PackageFilter", "Pacotes executáveis (*.exe)|*.exe|Todos os arquivos (*.*)|*.*"},
            {"HexFilter", "Intel HEX (*.hex)|*.hex|Todos os arquivos (*.*)|*.*"}, {"ReportFilter", "Relatório (*.txt)|*.txt|Todos os arquivos (*.*)|*.*"},
            {"Overwrite", "O arquivo já existe. Deseja substituí-lo?"}, {"Warning", "Aviso"},
            {"InvalidExport", "O candidato é inválido. A exportação usará o sufixo INVALID e não representa firmware utilizável. Continuar?"}
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            {"Title", "Radtel RT-1000 / RT-1000 Pro — Firmware Package Extractor"},
            {"Package", "Input package"}, {"Browse", "Browse package"}, {"Analyze", "ANALYZE PACKAGE"},
            {"Candidates", "Intel HEX candidates"}, {"Extract", "EXTRACT HEX"}, {"Compare", "COMPARE"},
            {"HexToBin", "HEX → BIN"}, {"BinToHex", "BIN → HEX"},
            {"Valid", "Valid"}, {"Encoding", "Encoding"}, {"Offset", "Offset"}, {"Records", "Records"}, {"Bytes", "Bytes"}, {"AddressRange", "Address range"},
            {"Reference", "Select reference HEX"}, {"Logs", "Log and report"}, {"SaveLog", "Save report"},
            {"Ready", "Ready. The selected package will never be executed."}, {"Analyzing", "Performing static analysis..."},
            {"NoCandidate", "No coherent Intel HEX candidate was found."}, {"Done", "Analysis completed."},
            {"InvalidPe", "The file is not a valid PE: "}, {"SelectFirst", "Select an EXE package first."},
            {"SelectCandidate", "Select a candidate."}, {"Exported", "Extracted file saved successfully."},
            {"Comparison", "Logical memory-map comparison"}, {"Error", "Error"}, {"Language", "Language"},
            {"Portuguese", "Português"}, {"English", "English"}, {"PackageFilter", "Executable packages (*.exe)|*.exe|All files (*.*)|*.*"},
            {"HexFilter", "Intel HEX (*.hex)|*.hex|All files (*.*)|*.*"}, {"ReportFilter", "Report (*.txt)|*.txt|All files (*.*)|*.*"},
            {"Overwrite", "The file already exists. Replace it?"}, {"Warning", "Warning"},
            {"InvalidExport", "This candidate is invalid. The export will use an INVALID suffix and is not usable firmware. Continue?"}
        };

        public static string T(string key)
        {
            Dictionary<string, string> values = Portuguese ? Pt : En;
            return values.ContainsKey(key) ? values[key] : key;
        }
    }
}
