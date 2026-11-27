using System;
using System.Diagnostics;
using System.IO.Ports;
using System.Threading;

namespace RadtelUniversalUploader
{
    internal enum SimulationScenario
    {
        Normal,
        TimeoutWithRetry,
        UnexpectedResponse,
        Interrupted
    }

    internal sealed class UpdateProgress
    {
        public string Stage;
        public int BytesProcessed;
        public int TotalBytes;
        public int Percent;
        public TimeSpan Elapsed;
        public TimeSpan? Remaining;
    }

    internal static class OriginalProtocol
    {
        internal static readonly byte[] ConnectFrame = { 0x39, 0x33, 0x05, 0x10, 0x28 };
        internal static readonly byte[] UpdateFrame = { 0x39, 0x33, 0x05, 0x55, 0x6D };
        internal static readonly byte[] EndFrameUnused = { 0x39, 0x33, 0x05, 0xEE, 0x06 };
        public const int BlockSize = 1024;
        public const int PacketSize = 1028;
        public const int BlockCount = 246;

        public static byte CalculateChecksum(byte[] packet, int length)
        {
            byte sum = 0;
            for (int i = 0; i < length - 1; i++) unchecked { sum += packet[i]; }
            unchecked
            {
                sum += 0x52; // 'R'
                sum += 0x54; // 'T'
                sum += 1;
            }
            return sum;
        }

        public static byte[] BuildPacket(byte[] image, int offset)
        {
            if (image == null || image.Length != IntelHexParser.ProtocolImageLength)
                throw new ArgumentException("The image must contain exactly 251,904 bytes.");
            if (offset < 0 || offset + BlockSize > image.Length || (offset % BlockSize) != 0)
                throw new ArgumentOutOfRangeException("offset");
            byte[] packet = new byte[PacketSize];
            packet[0] = 0x57;
            packet[1] = (byte)(offset >> 8);
            packet[2] = (byte)(offset & 0xFF);
            Buffer.BlockCopy(image, offset, packet, 3, BlockSize);
            packet[1027] = CalculateChecksum(packet, packet.Length);
            return packet;
        }
    }

    internal sealed class DryRunSimulator
    {
        public void Run(byte[] image, SimulationScenario scenario, Action<string> log, Action<UpdateProgress> progress)
        {
            if (image == null || image.Length != IntelHexParser.ProtocolImageLength)
                throw new ArgumentException("Invalid protocol image.");
            Stopwatch watch = Stopwatch.StartNew();
            log("SIMULATION: in-memory serial transport; no COM port will be opened.");
            for (int handshake = 1; handshake <= 3; handshake++)
            {
                log("SIM TX CONNECT " + handshake + "/3: " + Hex(OriginalProtocol.ConnectFrame));
                log("SIM RX ACK: 06");
            }
            log("SIM TX UPDATE: " + Hex(OriginalProtocol.UpdateFrame));
            log("SIM RX ACK: 06");

            bool retryInjected = false;
            for (int block = 0; block < OriginalProtocol.BlockCount; block++)
            {
                if (scenario == SimulationScenario.Interrupted && block == 41)
                    throw new InvalidOperationException("Simulated interruption at block 42; no real transmission occurred.");
                if (scenario == SimulationScenario.UnexpectedResponse && block == 17)
                    throw new InvalidOperationException("Simulated unexpected response 0x32 at block 18.");
                if (scenario == SimulationScenario.TimeoutWithRetry && block == 23 && !retryInjected)
                {
                    retryInjected = true;
                    log("SIM TIMEOUT at block 24; simulated retry 1/1.");
                }

                int offset = block * OriginalProtocol.BlockSize;
                byte[] packet = OriginalProtocol.BuildPacket(image, offset);
                if (block < 3 || block == OriginalProtocol.BlockCount - 1 || block % 32 == 0)
                    log("SIM TX block " + (block + 1) + "/246, offset 0x" + offset.ToString("X5") + ", checksum 0x" + packet[1027].ToString("X2"));
                if (block < OriginalProtocol.BlockCount - 1)
                {
                    // The original uploader requires ACK before constructing/sending the next block.
                }
                Report(progress, watch, "Simulating write", offset + OriginalProtocol.BlockSize, image.Length);
                Thread.Sleep(1);
            }
            log("SIMULATION completed: 251,904 bytes organized into 246 blocks; zero bytes sent to the radio.");
        }

        private static void Report(Action<UpdateProgress> callback, Stopwatch watch, string stage, int done, int total)
        {
            if (callback == null) return;
            int percent = Math.Min(100, (int)((long)done * 100 / total));
            TimeSpan? remaining = null;
            if (done > 0 && done < total)
            {
                double seconds = watch.Elapsed.TotalSeconds * (total - done) / done;
                remaining = TimeSpan.FromSeconds(seconds);
            }
            callback(new UpdateProgress { Stage = stage, BytesProcessed = done, TotalBytes = total, Percent = percent, Elapsed = watch.Elapsed, Remaining = remaining });
        }

        private static string Hex(byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", " ");
        }
    }

    internal sealed class SerialUpdater
    {
        public void Run(string portName, byte[] image, Action<string> log, Action<UpdateProgress> progress)
        {
            if (String.IsNullOrWhiteSpace(portName)) throw new ArgumentException("No COM port selected.");
            if (image == null || image.Length != IntelHexParser.ProtocolImageLength) throw new ArgumentException("Invalid protocol image.");
            Stopwatch watch = Stopwatch.StartNew();
            using (SerialPort port = new SerialPort(portName, 115200, Parity.None, 8, StopBits.One))
            {
                port.DtrEnable = true;
                port.ReadTimeout = 4000;
                port.WriteTimeout = 2000;
                port.Open();
                log("Port " + portName + " opened: 115200, 8N1, DTR enabled.");

                for (int handshake = 1; handshake <= 3; handshake++)
                {
                    port.Write(OriginalProtocol.ConnectFrame, 0, OriginalProtocol.ConnectFrame.Length);
                    log("TX CONNECT " + handshake + "/3.");
                    ExpectAck(port, log, "CONNECT " + handshake);
                    Thread.Sleep(50);
                }

                port.Write(OriginalProtocol.UpdateFrame, 0, OriginalProtocol.UpdateFrame.Length);
                log("TX UPDATE. The critical stage has started; do not close the program or power off the radio.");
                Thread.Sleep(10);
                ExpectAck(port, log, "UPDATE");

                for (int block = 0; block < OriginalProtocol.BlockCount; block++)
                {
                    int offset = block * OriginalProtocol.BlockSize;
                    byte[] packet = OriginalProtocol.BuildPacket(image, offset);
                    port.Write(packet, 0, packet.Length);
                    Thread.Sleep(100);
                    int done = offset + OriginalProtocol.BlockSize;
                    Report(progress, watch, "Writing block " + (block + 1) + "/246", done, image.Length);
                    if (block < OriginalProtocol.BlockCount - 1)
                        ExpectAck(port, log, "block " + (block + 1));
                }
                log("Original sequence completed. The original uploader does not wait for an ACK after the final block.");
            }
        }

        private static void ExpectAck(SerialPort port, Action<string> log, string stage)
        {
            Stopwatch timeout = Stopwatch.StartNew();
            while (true)
            {
                int value;
                try { value = port.ReadByte(); }
                catch (TimeoutException) { throw new TimeoutException("Timeout while waiting for ACK at " + stage + ". No real retry was attempted."); }
                if (value == 0x06) return;
                if (value == 0x00)
                {
                    log("RX 00 at " + stage + "; marker handled by the original, continuing to wait for ACK.");
                    if (timeout.ElapsedMilliseconds > 4000) throw new TimeoutException("Timeout after RX 00 at " + stage + ".");
                    continue;
                }
                if (value == 0xFF) throw new InvalidOperationException("The radio returned 0xFF (error) at " + stage + ".");
                throw new InvalidOperationException("Unexpected response 0x" + value.ToString("X2") + " at " + stage + ".");
            }
        }

        private static void Report(Action<UpdateProgress> callback, Stopwatch watch, string stage, int done, int total)
        {
            if (callback == null) return;
            int percent = Math.Min(100, (int)((long)done * 100 / total));
            double seconds = done > 0 && done < total ? watch.Elapsed.TotalSeconds * (total - done) / done : 0;
            callback(new UpdateProgress
            {
                Stage = stage,
                BytesProcessed = done,
                TotalBytes = total,
                Percent = percent,
                Elapsed = watch.Elapsed,
                Remaining = done < total ? (TimeSpan?)TimeSpan.FromSeconds(seconds) : null
            });
        }
    }
}
