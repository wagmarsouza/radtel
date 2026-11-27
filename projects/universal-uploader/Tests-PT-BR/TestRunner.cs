using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RadtelUniversalUploader;

internal static class TestRunner
{
    private static int passed;
    private static int failed;
    private static readonly List<string> Results = new List<string>();

    private static void Main(string[] args)
    {
        string projectRoot = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        string firmware = Path.Combine(projectRoot, "Firmware", "V1_23_261016_TESTE.hex");
        string temp = Path.Combine(projectRoot, "Tests", "TempRun_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            Run("HEX válido principal", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware);
                Assert(value.IsValid, String.Join("; ", value.Errors.ToArray()));
                Assert(value.RecordCount == 15299, "record count");
                Assert(value.DataByteCount == 244700, "data bytes");
                Assert(value.StartAddress == 0x08002800 && value.EndAddress == 0x0803E3DB, "address range");
                Assert(value.ProtocolImageSha256 == "98AEA646A74CFC039B6C3A12F182FA9EDC16DE2F8B144BF860A5C1433C33B56B", "image hash");
                Assert(value.DetectedVersion == "V1.23", "embedded version");
            });

            Run("Checksum incorreto", delegate
            {
                string[] lines = File.ReadAllLines(firmware);
                lines[1] = lines[1].Substring(0, lines[1].Length - 2) + "00";
                string path = Write(temp, "bad_checksum.hex", lines);
                Assert(!IntelHexParser.Parse(path).IsValid, "bad checksum accepted");
            });

            Run("Arquivo truncado", delegate
            {
                string[] lines = File.ReadAllLines(firmware);
                lines[100] = lines[100].Substring(0, lines[100].Length - 1);
                string path = Write(temp, "truncated.hex", lines);
                Assert(!IntelHexParser.Parse(path).IsValid, "truncated record accepted");
            });

            Run("Ausência de EOF", delegate
            {
                string[] lines = File.ReadAllLines(firmware);
                string path = Write(temp, "no_eof.hex", lines.Take(lines.Length - 1));
                Assert(!IntelHexParser.Parse(path).IsValid, "missing EOF accepted");
            });

            Run("Endereçamento estendido", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware);
                Assert(value.StartAddress == 0x08002800, "extended linear address ignored");
            });

            Run("Sobreposição de segmentos", delegate
            {
                List<string> lines = File.ReadAllLines(firmware).ToList();
                lines.Insert(lines.Count - 1, ":020000040800F2");
                lines.Insert(lines.Count - 1, lines[1]);
                string path = Write(temp, "overlap.hex", lines);
                HexParseResult value = IntelHexParser.Parse(path);
                Assert(value.Errors.Any(x => x.Contains("duplicado")), "overlap not detected");
            });

            Run("Endereço incompatível/protegido", delegate
            {
                string path = Write(temp, "protected.hex", new[] { Record(2, 0, 4, new byte[] { 0x08, 0x00 }), Record(4, 0, 0, new byte[] { 1, 2, 3, 4 }), Record(0, 0, 1, new byte[0]) });
                HexParseResult value = IntelHexParser.Parse(path);
                Assert(value.IsValid, "fixture parse");
                Assert(!FirmwarePolicy.Evaluate(value, RadioModel.Rt1000Pro).CanRealUpdate, "protected range accepted");
            });

            Run("Arquivo vazio", delegate
            {
                string path = Path.Combine(temp, "empty.hex"); File.WriteAllBytes(path, new byte[0]);
                Assert(!IntelHexParser.Parse(path).IsValid, "empty accepted");
            });

            Run("Tamanho diferente do original", delegate
            {
                string path = Write(temp, "small.hex", new[] { Record(2, 0, 4, new byte[] { 0x08, 0x00 }), Record(4, 0x2800, 0, new byte[] { 1, 2, 3, 4 }), Record(0, 0, 1, new byte[0]) });
                HexParseResult value = IntelHexParser.Parse(path);
                Assert(value.IsValid, "fixture invalid");
                Assert(!FirmwarePolicy.Evaluate(value, RadioModel.Rt1000Pro).CanRealUpdate, "different size accepted");
            });

            Run("Caminho com espaços", delegate
            {
                string dir = Path.Combine(temp, "pasta com espaços"); Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "firmware teste.hex"); File.Copy(firmware, path);
                Assert(IntelHexParser.Parse(path).IsValid, "space path failed");
            });

            Run("Caminho Unicode", delegate
            {
                string dir = Path.Combine(temp, "rádio_日本語"); Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "versão_ç.hex"); File.Copy(firmware, path);
                Assert(IntelHexParser.Parse(path).IsValid, "unicode path failed");
            });

            Run("Integridade dos dados entregues", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware);
                byte[] reconstructed = new byte[value.ProtocolImage.Length];
                for (int block = 0; block < OriginalProtocol.BlockCount; block++)
                {
                    int offset = block * OriginalProtocol.BlockSize;
                    byte[] packet = OriginalProtocol.BuildPacket(value.ProtocolImage, offset);
                    Assert(packet[1027] == OriginalProtocol.CalculateChecksum(packet, packet.Length), "packet checksum");
                    Buffer.BlockCopy(packet, 3, reconstructed, offset, OriginalProtocol.BlockSize);
                }
                Assert(reconstructed.SequenceEqual(value.ProtocolImage), "payload changed before writer");
            });

            Run("Simulação normal e progresso", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware); UpdateProgress last = null;
                new DryRunSimulator().Run(value.ProtocolImage, SimulationScenario.Normal, delegate { }, delegate(UpdateProgress p) { last = p; });
                Assert(last != null && last.Percent == 100 && last.BytesProcessed == 251904, "progress final");
            });

            Run("Timeout e retransmissão simulada", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware); bool retry = false;
                new DryRunSimulator().Run(value.ProtocolImage, SimulationScenario.TimeoutWithRetry, delegate(string x) { if (x.Contains("retransmissão")) retry = true; }, delegate { });
                Assert(retry, "simulated retry absent");
            });

            Run("Resposta inesperada simulada", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware); bool threw = false;
                try { new DryRunSimulator().Run(value.ProtocolImage, SimulationScenario.UnexpectedResponse, delegate { }, delegate { }); }
                catch (InvalidOperationException) { threw = true; }
                Assert(threw, "unexpected response did not stop");
            });

            Run("Interrupção simulada", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware); bool threw = false;
                try { new DryRunSimulator().Run(value.ProtocolImage, SimulationScenario.Interrupted, delegate { }, delegate { }); }
                catch (InvalidOperationException) { threw = true; }
                Assert(threw, "simulated interruption did not stop");
            });

            Run("Compatibilidade oficial RT-1000", delegate
            {
                HexParseResult value = IntelHexParser.Parse(firmware);
                Assert(FirmwarePolicy.Evaluate(value, RadioModel.Rt1000).CanRealUpdate, "official shared V1.23 rejected");
            });
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }

        string report = "Testes executados em " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine +
                        "Aprovados: " + passed + Environment.NewLine + "Falharam: " + failed + Environment.NewLine + Environment.NewLine +
                        String.Join(Environment.NewLine, Results.ToArray()) + Environment.NewLine;
        string output = Path.Combine(projectRoot, "Tests", "test-results.txt");
        File.WriteAllText(output, report, new UTF8Encoding(true));
        Console.Write(report);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try { test(); passed++; Results.Add("PASS  " + name); }
        catch (Exception ex) { failed++; Results.Add("FAIL  " + name + " — " + ex.Message); }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static string Write(string root, string name, IEnumerable<string> lines)
    {
        string path = Path.Combine(root, name);
        File.WriteAllLines(path, lines, Encoding.ASCII);
        return path;
    }

    private static string Record(int count, int address, int type, byte[] data)
    {
        List<byte> bytes = new List<byte>();
        bytes.Add((byte)count); bytes.Add((byte)(address >> 8)); bytes.Add((byte)address); bytes.Add((byte)type); bytes.AddRange(data);
        int sum = bytes.Sum(x => (int)x) & 0xFF;
        bytes.Add((byte)((0x100 - sum) & 0xFF));
        return ":" + String.Concat(bytes.Select(x => x.ToString("X2")).ToArray());
    }
}
