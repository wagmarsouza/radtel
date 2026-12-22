#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Dump AUTOSSUFICIENTE do RT-1000 Pro pelo FONTLOADER (modo-manutencao serial).
Porte fiel do dump_tudo_serial.py / dump_font_standalone.py do RT-950 Pro.
Requer: python + pyserial  (pip install pyserial)

O radio precisa estar rodando o fontloader_rt1000.hex e ter sido ligado SEGURANDO
UMA TECLA (o combo que entra no modo-manutencao). Feche o UniversalUploader antes.

Uso:
  Dump de TUDO (gera pasta dump_rt1000_AAAAMMDD_HHMMSS/ com manifest):
      python -I dump_rt1000_serial.py COM3
  Uma regiao so (flash interna):
      python -I dump_rt1000_serial.py COM3 --mem  --addr 0x08000000 --len 0x40000 --out flash_interna.bin
  Uma regiao so (flash SPI externa):
      python -I dump_rt1000_serial.py COM3 --dump --addr 0 --len 0x100000 --out spi_externa.bin

Protocolo (identico ao 950, CRC16-CCITT/XMODEM):
  req  PC->radio : AA|CMD|ADDR(4LE)|LEN(4LE)|CRC16(2BE)|55   CRC sobre [CMD,ADDR,LEN]
  resp radio->PC : AA|STATUS|RLEN(2BE)|DADOS|CRC16(2BE)|55   CRC sobre [STATUS,RLEN,DADOS]
  CMDs: PING1  DUMP2(flash SPI externa)  MEMREAD7(leitura direta)  EXIT6
"""
import sys, struct, time, argparse, hashlib, json
from datetime import datetime
from pathlib import Path
try:
    import serial
except ImportError:
    sys.exit("instale pyserial:  python -m pip install pyserial")

HDR=0xAA; END=0x55
CMD_PING, CMD_DUMP, CMD_EXIT, CMD_MEMREAD = 1, 2, 6, 7
SIG=b'RT1KPRO1'
CHUNK=4096

def crc16(buf):
    crc=0
    for b in buf:
        crc^=b<<8
        for _ in range(8):
            crc=((crc<<1)^0x1021) if (crc&0x8000) else (crc<<1)
            crc&=0xFFFF
    return crc

def build(cmd, addr=0, length=0):
    body=bytes([cmd])+struct.pack('<I',addr)+struct.pack('<I',length)
    return bytes([HDR])+body+struct.pack('>H',crc16(body))+bytes([END])

def readn(ser, n, timeout=5.0):
    end=time.time()+timeout; buf=b''
    while len(buf)<n and time.time()<end:
        c=ser.read(n-len(buf))
        if c: buf+=c
    if len(buf)<n: raise TimeoutError('timeout %d/%d bytes'%(len(buf),n))
    return buf

def xfer(ser, cmd, addr=0, length=0):
    ser.reset_input_buffer(); ser.write(build(cmd,addr,length))
    if readn(ser,1)!=bytes([HDR]): raise IOError('sem HDR na resposta')
    st=readn(ser,1)[0]; rl=struct.unpack('>H',readn(ser,2))[0]
    rd=readn(ser,rl) if rl else b''
    rc=struct.unpack('>H',readn(ser,2))[0]
    if readn(ser,1)!=bytes([END]): raise IOError('sem END na resposta')
    if crc16(bytes([st])+struct.pack('>H',rl)+rd)!=rc: raise IOError('CRC da resposta invalido')
    if st!=0: raise IOError('status de erro 0x%02X'%st)
    return rd

def do_ping(ser):
    d=xfer(ser, CMD_PING)
    if d[:8]!=SIG:
        raise SystemExit('assinatura inesperada %r -- o radio esta no fontloader? (ligou segurando a tecla?)'%d[:8])
    cap=struct.unpack('<I',d[8:12])[0] if len(d)>=12 else 0
    print('PING ok. assinatura=%s  CAP flash externa=0x%X (%.2f MB)'%(d[:8].decode(),cap,cap/1048576))
    return cap

def read_region(ser, cmd, addr, length, chunk=CHUNK, digest=None, out=None):
    off=0; buf=bytearray()
    while off<length:
        n=min(chunk, length-off)
        rd=xfer(ser, cmd, addr+off, n)
        if len(rd)!=n: raise IOError('bloco curto %d!=%d @0x%X'%(len(rd),n,addr+off))
        if out is not None: out.write(rd)
        else: buf+=rd
        if digest is not None: digest.update(rd)
        off+=n
        print('\r  %3d%% (0x%X/0x%X)'%(100*off//length, off, length), end='', flush=True)
    print()
    return bytes(buf)

def capture(ser, folder, manifest, name, cmd, addr, size):
    target=folder/name; partial=folder/(name+'.partial')
    entry=dict(address='0x%08X'%addr, expected_bytes=size,
               command={CMD_DUMP:'DUMP',CMD_MEMREAD:'MEMREAD'}.get(cmd,str(cmd)), status='in_progress')
    manifest['regions'][name]=entry; save_manifest(folder,manifest)
    digest=hashlib.sha256()
    print('%s: 0x%08X, %d bytes'%(name,addr,size))
    try:
        with partial.open('wb') as out:
            read_region(ser, cmd, addr, size, digest=digest, out=out)
        partial.replace(target)
        entry.update(status='complete', bytes=size, sha256=digest.hexdigest())
    except Exception as exc:
        entry.update(status='incomplete', error='%s: %s'%(type(exc).__name__,exc))
        save_manifest(folder,manifest); raise
    save_manifest(folder,manifest)

def save_manifest(folder, manifest):
    tmp=folder/'manifest.json.tmp'
    tmp.write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
    tmp.replace(folder/'manifest.json')

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('port')
    ap.add_argument('--out', help='arquivo de saida (modo regiao unica)')
    ap.add_argument('--addr', type=lambda x:int(x,0), default=0)
    ap.add_argument('--len', dest='length', type=lambda x:int(x,0), default=None)
    ap.add_argument('--chunk', type=lambda x:int(x,0), default=CHUNK)
    ap.add_argument('--mem', action='store_true', help='MEMREAD (leitura direta) regiao unica')
    ap.add_argument('--dump', action='store_true', help='DUMP (flash SPI externa) regiao unica')
    # tamanhos das regioes do dump completo (AT32F423RCT7: 256 KB flash, ~48 KB RAM)
    ap.add_argument('--flash', type=lambda x:int(x,0), default=0x40000, help='tam. flash interna (default 256 KB)')
    ap.add_argument('--ram',   type=lambda x:int(x,0), default=0xC000,  help='tam. RAM (default 48 KB)')
    ap.add_argument('--no-dtr', action='store_true', help='abre a porta com DTR/RTS desligados (cabo que reseta/segura o radio)')
    ap.add_argument('--probe', action='store_true', help='diagnostico: manda PING e mostra os bytes crus recebidos em 3 s')
    ap.add_argument('--listen', type=float, metavar='SEG', help='escuta passiva por SEG segundos; nao transmite')
    ap.add_argument('--baud', type=int, default=115200, help='taxa serial (default 115200)')
    a=ap.parse_args()

    ser=serial.Serial(port=None, baudrate=a.baud, timeout=0.2)
    if a.no_dtr:
        ser.dtr=False; ser.rts=False
    ser.port=a.port
    ser.open()
    ser.reset_input_buffer()

    if a.listen is not None:
        if a.listen<=0: raise SystemExit('--listen exige segundos positivos')
        print('Escuta passiva %s @ %d por %.1f s. Ligue o radio segurando uma tecla agora.'%(a.port,a.baud,a.listen))
        end=time.monotonic()+a.listen; got=bytearray()
        while time.monotonic()<end:
            c=ser.read(256)
            if c: got+=c
        print('recebidos %d bytes; primeiros 64: %s'%(len(got),bytes(got[:64]).hex(' ')))
        print('marcadores U6 completos: %d; RT1K completos: %d'%(got.count(b'U6\r\n'),got.count(b'RT1K\r\n')))
        ser.close(); return 0

    # ---- diagnostico cru ----
    if a.probe:
        import time
        print("DTR=%s RTS=%s. Mandando PING e escutando 3 s..." % (ser.dtr, ser.rts))
        ser.reset_input_buffer(); ser.write(build(CMD_PING))
        t=time.time(); got=bytearray()
        while time.time()-t < 3.0:
            c=ser.read(256)
            if c: got+=c
        print("recebidos %d bytes: %s" % (len(got), got.hex(' ')))
        print("  (esperado comecar com aa 00 00 0c 52 54 31 4b 50 52 4f 31 = RT1KPRO1)" if got else "  NADA recebido.")
        ser.close(); return 0

    # ---- modo regiao unica ----
    if a.mem or a.dump:
        cap=do_ping(ser)
        cmd=CMD_MEMREAD if a.mem else CMD_DUMP
        length=a.length if a.length is not None else (cap if a.dump else None)
        if length is None: raise SystemExit('--mem exige --len')
        outp=a.out or ('regiao_0x%08X.bin'%a.addr)
        print('lendo 0x%X bytes de 0x%08X (%s) -> %s'%(length,a.addr,'MEMREAD' if a.mem else 'DUMP',outp))
        with open(outp,'wb') as f:
            read_region(ser, cmd, a.addr, length, chunk=a.chunk, out=f)
        print('OK: %s'%outp); return 0

    # ---- dump completo ----
    cap=do_ping(ser)
    folder=Path(a.out) if a.out else Path('dump_rt1000_'+datetime.now().strftime('%Y%m%d_%H%M%S'))
    if folder.exists(): raise SystemExit('pasta ja existe: %s'%folder)
    folder.mkdir(parents=True)
    manifest=dict(loader=SIG.decode(), port=a.port, baud=a.baud,
                  spi_capacity_hint=cap, regions={},
                  scope='flash interna, flash SPI externa, RAM/SRAM, option bytes (best-effort)')
    save_manifest(folder,manifest)
    print('Salvando em', folder)

    capture(ser, folder, manifest, 'flash_interna_mcu.bin', CMD_MEMREAD, 0x08000000, a.flash)
    capture(ser, folder, manifest, 'chip_spi_externo.bin',  CMD_DUMP,    0x00000000, cap)
    capture(ser, folder, manifest, 'ram.bin',               CMD_MEMREAD, 0x20000000, a.ram)
    try:
        capture(ser, folder, manifest, 'option_bytes.bin',  CMD_MEMREAD, 0x1FFFC000, 0x400)
    except Exception as e:
        print('  (option bytes best-effort falhou: %s)'%e)

    manifest['status']='complete'; save_manifest(folder,manifest)
    print('COMPLETO:', folder)
    print('>>> GUARDE a pasta inteira; mande flash_interna_mcu.bin + ram.bin (sao os do PTBR). <<<')
    return 0

if __name__=='__main__':
    sys.exit(main())
