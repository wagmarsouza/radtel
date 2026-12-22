#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Compila o fontloader_rt1000.c (porte do fontloader.c do 950) na cave da imagem
combo, injeta o blob e corrige o hook do keyscan (0x08024426: bl keyscan -> bl shim).
Gera .bin + .hex (formato de fabrica) e confere round-trip.

Variantes:
  loader = protocolo bidirecional (PING/DUMP/MEMREAD/EXIT) estilo 950.
  --diag = TX-only ("RT1K" em loop) p/ isolar a transmissao.

So analise estatica: NAO grava/transmite/executa. Operador grava e roda.
Uso: python -I build_fontloader_rt1000.py [--diag] [--out NOME]
"""
import struct, argparse, hashlib, subprocess, sys, tempfile, os
from pathlib import Path
from keystone import Ks, KS_ARCH_ARM, KS_MODE_THUMB

BASE=0x08002800; SIZE=251904; START_LINEAR=0x080029E1
CAVE=0x0803EAC8; CAVE_END=0x08040000
HOOK_AT=0x08024426; HOOK_STOCK=bytes.fromhex("e3f775fb")  # bl 0x08007b14 (keyscan)
ROOT=Path(__file__).resolve().parents[2]
COMBO=ROOT/"Firmware/00_ACTIVE/recon/modes11_combo.bin"
RECON=ROOT/"Firmware/00_ACTIVE/recon"
CSRC=RECON/"fontloader_rt1000.c"
if (Path(__file__).resolve().parent/"modes11_combo.bin").exists():
    RECON=Path(__file__).resolve().parent
    COMBO=RECON/"modes11_combo.bin"
    CSRC=RECON/"fontloader_rt1000_extradump.c"
GCC="arm-none-eabi-gcc"; OBJCOPY="arm-none-eabi-objcopy"; NM="arm-none-eabi-nm"

ks=Ks(KS_ARCH_ARM,KS_MODE_THUMB)
def asm(s,a): return bytes(ks.asm(s,a)[0])

LD_TMPL="""ENTRY(shim)
MEMORY {{ CAVE (rx) : ORIGIN = 0x{cave:08X}, LENGTH = 0x{length:X} }}
SECTIONS {{
  .text 0x{cave:08X} : {{ *(.text.shim) *(.text*) *(.rodata*) *(.rodata) }} > CAVE
  /DISCARD/ : {{ *(.ARM.exidx*) *(.comment) *(.note*) }}
}}
"""

def build_blob(diag, uart6=False, source=CSRC):
    with tempfile.TemporaryDirectory() as td:
        td=Path(td)
        ld=td/"cave.ld"; ld.write_text(LD_TMPL.format(cave=CAVE,length=CAVE_END-CAVE))
        elf=td/"fl.elf"; blob=td/"fl.bin"
        cmd=[GCC,"-mcpu=cortex-m4","-mthumb","-Os","-ffreestanding","-fno-builtin",
             "-fno-common","-fomit-frame-pointer","-mno-unaligned-access","-std=c11",
             "-Wall","-nostdlib","-Wl,--build-id=none","-Wl,-T",str(ld),
             "-o",str(elf),str(source)]
        if diag: cmd.insert(1,"-DDIAG")
        if uart6: cmd.insert(1,"-DUART6")
        r=subprocess.run(cmd,capture_output=True,text=True)
        if r.returncode!=0:
            sys.stderr.write(r.stdout+r.stderr); raise SystemExit("gcc falhou")
        if r.stderr.strip(): sys.stderr.write("[gcc avisos]\n"+r.stderr)
        subprocess.run([OBJCOPY,"-O","binary","--only-section=.text",
                        "--only-section=.rodata",str(elf),str(blob)],check=True)
        data=blob.read_bytes()
        # endereco de shim
        nm=subprocess.run([NM,str(elf)],capture_output=True,text=True,check=True).stdout
        shim=None
        for line in nm.splitlines():
            parts=line.split()
            if len(parts)==3 and parts[2]=="shim": shim=int(parts[0],16)
        if shim is None: raise SystemExit("simbolo shim nao encontrado")
        return data, shim

def gen_hex(img):
    out=[]; ext=-1
    for a in range(BASE,BASE+len(img),16):
        up=(a>>16)&0xFFFF
        if up!=ext:
            ext=up; d=bytes([0x02,0,0,0x04,(up>>8)&0xFF,up&0xFF]); out.append(":"+d.hex().upper()+f"{(-sum(d))&0xFF:02X}")
        lo=a&0xFFFF; ch=img[a-BASE:a-BASE+16]; d=bytes([len(ch),(lo>>8)&0xFF,lo&0xFF,0x00])+ch
        out.append(":"+d.hex().upper()+f"{(-sum(d))&0xFF:02X}")
    sd=bytes([0x04,0,0,0x05])+START_LINEAR.to_bytes(4,"big"); out.append(":"+sd.hex().upper()+f"{(-sum(sd))&0xFF:02X}")
    out.append(":00000001FF"); return "\n".join(out)+"\n"

def parse_ihex(text):
    mem={}; ext=0
    for line in text.splitlines():
        line=line.strip()
        if not line: continue
        raw=bytes.fromhex(line[1:]); n=raw[0]; addr=(raw[1]<<8)|raw[2]; rt=raw[3]; data=raw[4:4+n]
        assert (sum(raw)&0xFF)==0
        if rt==0x00:
            for i,b in enumerate(data): mem[ext+addr+i]=b
        elif rt==0x01: break
        elif rt==0x04: ext=((data[0]<<8)|data[1])<<16
    return mem

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--diag",action="store_true",help="TX-only (RT1K na USART2; U6 na USART6)")
    ap.add_argument("--uart6",action="store_true",help="usar canal CPS/PC USART6 em 115200")
    ap.add_argument("--source",default=str(CSRC),help="fonte C do loader (default: fonte base)")
    ap.add_argument("--out",default=None)
    ap.add_argument("--outdir",default=str(RECON))
    a=ap.parse_args()
    out=a.out or ("diag_fontloader_rt1000" if a.diag else "fontloader_rt1000")

    img=bytearray(COMBO.read_bytes()); assert len(img)==SIZE, "combo base inesperada"
    blob,shim=build_blob(a.diag,a.uart6,Path(a.source))
    end=CAVE+len(blob)
    assert end<=CAVE_END, "blob estoura a cave: 0x%08X > 0x%08X"%(end,CAVE_END)
    # cave precisa estar livre (0xFF)
    assert all(b==0xFF for b in img[CAVE-BASE:end-BASE]), "cave nao esta livre (0xFF) na base"
    img[CAVE-BASE:end-BASE]=blob
    # hook
    assert bytes(COMBO.read_bytes()[HOOK_AT-BASE:HOOK_AT-BASE+4])==HOOK_STOCK,"bytes do hook != bl keyscan"
    img[HOOK_AT-BASE:HOOK_AT-BASE+4]=asm(f"bl #{shim & ~1}",HOOK_AT)
    assert len(img)==SIZE

    outdir=Path(a.outdir); binp=outdir/(out+".bin"); hexp=outdir/(out+".hex")
    binp.write_bytes(bytes(img))
    hx=gen_hex(bytes(img)); hexp.write_bytes(hx.encode("ascii"))
    mem=parse_ihex(hx); recon=bytes(mem[x] for x in range(BASE,BASE+SIZE)); rt=(recon==bytes(img))
    print(f"[{'DIAG' if a.diag else 'LOADER'}] shim@{shim:#010x}  blob={len(blob)}B  cave_end={end:#010x}  livre={CAVE_END-end}B")
    print(f".bin={binp.name} .hex={hexp.name} size={len(img)} sha256={hashlib.sha256(img).hexdigest()}")
    print(f"hex LF-only={chr(13) not in hx}  round-trip={rt}  hook@{HOOK_AT:#x}: {HOOK_STOCK.hex()} -> {img[HOOK_AT-BASE:HOOK_AT-BASE+4].hex()}")
    return 0 if rt else 1

if __name__=="__main__":
    sys.exit(main())
