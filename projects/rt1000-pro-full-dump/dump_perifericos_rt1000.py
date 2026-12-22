#!/usr/bin/env python3
"""Captura os periféricos expostos pelo fontloader_rt1000_extradump_uart6.hex.

Uso:
  py -I dump_perifericos_rt1000.py COM3 C:\\caminho\\da\\pasta-do-dump

Somente leitura. O firmware precisa responder aos comandos 8, 9, 10 e 11.
"""
import argparse
import csv
import hashlib
import importlib.util
import json
import struct
from datetime import datetime, timezone
from pathlib import Path

import serial

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("dump_rt1000_serial", HERE / "dump_rt1000_serial.py")
proto = importlib.util.module_from_spec(spec)
spec.loader.exec_module(proto)


def save_region(folder, manifest, name, data, address, command, description):
    target = folder / name
    if target.exists():
        raise FileExistsError(f"arquivo ja existe: {target}")
    partial = folder / (name + ".partial")
    partial.write_bytes(data)
    partial.replace(target)
    manifest["regions"][name] = {
        "address": address,
        "expected_bytes": len(data),
        "command": command,
        "status": "complete",
        "bytes": len(data),
        "sha256": hashlib.sha256(data).hexdigest(),
        "region": description,
        "capture_time_utc": datetime.now(timezone.utc).isoformat(),
    }
    proto.save_manifest(folder, manifest)
    print(f"salvo: {target} ({len(data)} bytes)")


def mcu_registers():
    regs = []
    gpio_offsets = ((0x00, "CFGR"), (0x04, "OMODE"), (0x08, "ODRVR"),
                    (0x0C, "PULL"), (0x10, "IDT"), (0x14, "ODT"),
                    (0x20, "MUXL"), (0x24, "MUXH"))
    for port, base in (("A", 0x40020000), ("B", 0x40020400),
                       ("C", 0x40020800), ("D", 0x40020C00),
                       ("F", 0x40021400)):
        regs.extend((f"GPIO{port}_{name}", base + off) for off, name in gpio_offsets)
    for name, base in (("USART2", 0x40004400), ("USART6", 0x40011400)):
        regs.extend((f"{name}_{n}", base + off) for off, n in
                    ((0x00, "STS"), (0x08, "BAUDR"), (0x0C, "CTRL1"),
                     (0x10, "CTRL2"), (0x14, "CTRL3")))
    for name, base in (("SPI2", 0x40003800), ("SPI3", 0x40003C00)):
        regs.extend((f"{name}_{n}", base + off) for off, n in
                    ((0x00, "CTRL1"), (0x04, "CTRL2"), (0x08, "STS")))
    regs.extend((("CRM_APB2EN", 0x40021018), ("CRM_APB1EN", 0x4002101C)))
    return regs


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("port", help="porta do radio, ex. COM3")
    ap.add_argument("folder", type=Path, help="pasta existente do dump principal")
    ap.add_argument("--baud", type=int, default=115200)
    ap.add_argument("--no-dtr", action="store_true")
    args = ap.parse_args()

    folder = args.folder.resolve()
    manifest_path = folder / "manifest.json"
    if not manifest_path.is_file():
        ap.error(f"manifest.json nao encontrado em {folder}")
    names = ("spi_jedec_id.bin", "rtc_bpr.bin", "mcu_peripheral_regs.bin", "bk4819_regs.bin")
    existing = [n for n in names if (folder / n).exists()]
    if existing:
        ap.error("arquivos de perifericos ja existem: " + ", ".join(existing))
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))

    ser = serial.Serial(port=None, baudrate=args.baud, timeout=0.2)
    if args.no_dtr:
        ser.dtr = False
        ser.rts = False
    ser.port = args.port
    ser.open()
    try:
        ping = proto.xfer(ser, proto.CMD_PING)
        if ping[:8] != proto.SIG:
            raise RuntimeError(f"assinatura inesperada: {ping[:8]!r}")
        try:
            jedec = proto.xfer(ser, 10, 0, 3)
        except IOError as exc:
            raise RuntimeError("loader atual nao suporta os comandos extras; gravar o HEX extradump antes") from exc
        if len(jedec) != 3:
            raise RuntimeError(f"JEDEC curto: {len(jedec)} bytes")
        save_region(folder, manifest, "spi_jedec_id.bin", jedec, "SPI JEDEC 0x9F", "JEDEC_ID",
                    "identificacao da flash SPI externa: fabricante/tipo/capacidade")

        bpr = proto.xfer(ser, 8, 0x40002850, 80)
        if len(bpr) != 80:
            raise RuntimeError(f"BPR curto: {len(bpr)} bytes")
        save_region(folder, manifest, "rtc_bpr.bin", bpr, "0x40002850..0x4000289F", "RTC_BPR32",
                    "20 registradores BPR do RTC, 32 bits little-endian")

        regs = mcu_registers()
        mmio = bytearray()
        for label, addr in regs:
            data = proto.xfer(ser, 11, addr, 4)
            if len(data) != 4:
                raise RuntimeError(f"registrador MCU curto em {label}: {len(data)} bytes")
            mmio += struct.pack("<I", addr) + data
        save_region(folder, manifest, "mcu_peripheral_regs.bin", bytes(mmio),
                    "pares (endereco,valor) de 32 bits", "MCU_REG32",
                    "registradores selecionados de GPIO, USART, SPI e CRM; snapshot sequencial")

        bk = bytearray()
        for first in range(0, 128, 16):
            data = proto.xfer(ser, 9, first, 16)
            if len(data) != 32:
                raise RuntimeError(f"BK4819 curto em 0x{first:02X}: {len(data)} bytes")
            bk += data
            print(f"BK4819 0x{first:02X}..0x{first+15:02X} lidos")
        save_region(folder, manifest, "bk4819_regs.bin", bytes(bk), "BK4819 reg 0x00..0x7F", "BK4819_READ",
                    "128 registradores BK4819; 16 bits little-endian por indice; captura sequencial")
    finally:
        ser.close()

    with (folder / "rtc_bpr.csv").open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(("indice", "endereco", "valor_hex"))
        for i in range(20):
            v = struct.unpack_from("<I", bpr, i * 4)[0]
            w.writerow((i, f"0x{0x40002850+4*i:08X}", f"0x{v:08X}"))
    with (folder / "bk4819_regs.csv").open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(("registrador", "valor_hex"))
        for i in range(128):
            v = struct.unpack_from("<H", bk, i * 2)[0]
            w.writerow((f"0x{i:02X}", f"0x{v:04X}"))
    with (folder / "mcu_peripheral_regs.csv").open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(("nome", "endereco", "valor_hex"))
        for i, (label, addr) in enumerate(regs):
            actual, value = struct.unpack_from("<II", mmio, i * 8)
            assert actual == addr
            w.writerow((label, f"0x{addr:08X}", f"0x{value:08X}"))
    print("JEDEC:", jedec.hex(" "))
    print("captura dos perifericos concluida; porta serial fechada")


if __name__ == "__main__":
    main()
