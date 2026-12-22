/* fontloader_rt1000_extradump.c - variante de captura de perifericos.
 * CMD8: 20 BPR do RTC (80 bytes, leituras alinhadas de 32 bits).
 * CMD9: registradores 0x00..0x7F do BK4819 (2 bytes LE por registrador).
 * CMD10: JEDEC ID de 3 bytes da flash SPI externa.
 * CMD11: leitura de 32 bits de registradores MCU selecionados, sem escrever neles.
 *
 * Porte FIEL do fontloader.c do RT-950 Pro (mesma familia Artery AT32).
 * Variantes de diagnostico: USART2 original ou USART6 (canal CPS/PC).
 * A flash externa W25Qxx e lida pela leaf ext_read. A variante UART6
 * usa a init de fabrica 0x08026f44 com baud 115200 explicito.
 *
 * Protocolo IDENTICO ao 950 (CRC16-CCITT/XMODEM):
 *   req  PC->radio : 0xAA|CMD|ADDR(4LE)|LEN(4LE)|PAYLOAD(so PROG)|CRC16(2BE)|0x55
 *                    CRC sobre [CMD,ADDR,LEN,PAYLOAD].
 *   resp radio->PC : 0xAA|STATUS(1)|RLEN(2BE)|RDATA|CRC16(2BE)|0x55
 *                    CRC sobre [STATUS,RLEN,RDATA].
 *   CMDs: PING1  DUMP2(flash SPI externa)  EXIT6  MEMREAD7(leitura direta).
 *   READ-ONLY: ERASE3/PROG4/VERIFY5 nao implementados -> status 0xFF.
 *
 * Gatilho: TECLA segurada ao ligar. Hook em 0x08024426 (bl keyscan) -> bl shim,
 * no corpo do super-loop (roda toda volta; fora de qualquer gate de prologo).
 * Sem tecla -> boot normal. Com tecla -> sobe USART2 e entra no maint_loop.
 *
 * -DDIAG  : em vez do protocolo, despeja um marcador em loop (prova de TX).
 */
typedef unsigned char  u8;
typedef unsigned short u16;
typedef unsigned int   u32;

/* ---- registradores USART2 (porta do cabo) ---- */
#define U2_STS     (*(volatile u16*)0x40004400u)   /* +0x00 status  */
#define U2_DT      (*(volatile u16*)0x40004404u)   /* +0x04 dado    */
#define U2_CTRL1   (*(volatile u16*)0x4000440Cu)   /* +0x0C controle*/
#define CRM_APB1EN (*(volatile u32*)0x4002101Cu)   /* CRM APB1 clock enable */
#define USART2_EN  (1u << 17)   /* bit USART2 no APB1EN (UART4=19 no 950; USART2=17) */
#define U6_STS     (*(volatile u16*)0x40011400u)
#define U6_DT      (*(volatile u16*)0x40011404u)
#define U6_CTRL1   (*(volatile u16*)0x4001140Cu)
#define CRM_APB2EN (*(volatile u32*)0x40021018u)
#define USART6_EN  (1u << 5)
#define CTRL1_TEN     (1u << 3)    /* transmitter enable  */
#define CTRL1_RDBFIE  (1u << 5)    /* RX interrupt enable (DESLIGAR p/ polling) */
#define CTRL1_UEN     (1u << 13)   /* USART enable        */
#define TX_RDY 0x80u   /* STS bit7 = TDBE (tx vazio)     */
#define RX_RDY 0x20u   /* STS bit5 = RDBF (dado recebido)*/

/* baud configurado para a USART2 pelo firmware (tabela 0x08013de0) */
#define CLOCK_MEAS (*(volatile u32*)0x20001178u)
/* struct de tecla do keyscan: 0xFF = nenhuma tecla */
#define KEYCODE    (*(volatile u8*)0x200010bdu)

/* ---- rotinas do firmware (ponteiro Thumb: LSB=1) ---- */
#define keyscan  ((void(*)(void))0x08007b15u)                      /* varre teclado */
#define u2init   ((void(*)(u32 baud))0x08026f09u)                  /* baud+REN+UEN (TEN=0,RDBFIE=1) */
#define u6init   ((void(*)(u32 baud))0x08026f45u)                  /* CPS/PC serial: USART6 */
#define ext_read ((void(*)(void* dst,u32 addr,u32 len))0x080284C1u)/* le flash SPI externa */
#define spi_xchg ((u32(*)(u32 out))0x080281c5u)                    /* troca 1 byte no SPI ext */
#define bk_read  ((u32(*)(u32 reg))0x0801fcf1u)                    /* leitura 3-wire BK4819 */
#define CS_ASSERT   (*(volatile u32*)0x40020428u)                  /* CS flash ext: assert  */
#define CS_DEASSERT (*(volatile u32*)0x40020418u)                  /* CS flash ext: deassert*/
#define CS_BIT 0x1000u
/* GPIO set/clear que o APP escreve ANTES de todo init da USART2 (callers 0x0800FA2E /
 * 0x080132F4): str 0x200 ; str 1 em 0x40020418. Habilita o pino/transceiver do cabo.
 * Sem isto o TX fica flutuando -> 0 bytes (observado na bancada). */
#define SERIAL_GPIO_PRE (*(volatile u32*)0x40020418u)
/* Pino do cabo CPS/PC (USART6): o caller de boot 0x080035F0 faz `str 0x2000` em
 * GPIOA+0x18 (0x40020018) ANTES de `bl 0x08026f44` -> habilita PA13 (TX/transceiver
 * do cabo). Sem isto, o TX da USART6 fica flutuando -> 0 bytes. */
#define SERIAL6_GPIO_PRE (*(volatile u32*)0x40020018u)
#define SERIAL6_PA13     0x2000u

#define CAP_MIN 0x10u   /* 1<<16 = 64 KB   */
#define CAP_MAX 0x18u   /* 1<<24 = 16 MB (clamp) */

/* ---- primitivas serial (polling, igual 950) ---- */
#ifdef UART6
static u8 rxb(void){ while(!(U6_STS & RX_RDY)){} return (u8)U6_DT; }
static void txb(u8 b){ while(!(U6_STS & TX_RDY)){} U6_DT = b; }
#else
static u8 rxb(void){ while(!(U2_STS & RX_RDY)){} return (u8)U2_DT; }
static void txb(u8 b){ while(!(U2_STS & TX_RDY)){} U2_DT = b; }
#endif

/* ---- CRC16 CCITT/XMODEM (poly 0x1021, init passado) ---- */
static u16 crc16(u16 crc, const u8* p, u32 n){
    while(n--){ crc ^= (u16)(*p++) << 8;
        for(int i=0;i<8;i++) crc = (crc & 0x8000) ? (u16)((crc<<1)^0x1021) : (u16)(crc<<1);
    }
    return crc;
}

/* ---- resposta: streaming com CRC incremental ---- */
static void tx_hdr(u8 status, u16 rlen, u16* crc){
    u8 h[3]; h[0]=status; h[1]=(u8)(rlen>>8); h[2]=(u8)rlen;
    txb(0xAA); txb(h[0]); txb(h[1]); txb(h[2]);
    *crc = crc16(0, h, 3);
}
static void tx_data(const u8* p, u32 n, u16* crc){
    *crc = crc16(*crc, p, n);
    while(n--) txb(*p++);
}
static void tx_end(u16 crc){ txb((u8)(crc>>8)); txb((u8)crc); txb(0x55); }
static void resp_status(u8 status){ u16 c; tx_hdr(status,0,&c); tx_end(c); }

/* Whitelist de registradores cuja simples leitura nao consome o dado RX nem
 * inicia transferencias. Exclui DT/DR, flags clear-on-read e enderecos vagos. */
static int mmio32_allowed(u32 addr){
    u32 base=addr & 0xFFFFFC00u, off=addr & 0x3FFu;
    if(base==0x40020000u || base==0x40020400u || base==0x40020800u ||
       base==0x40020C00u || base==0x40021400u)
        return off==0x00u || off==0x04u || off==0x08u || off==0x0Cu ||
               off==0x10u || off==0x14u || off==0x20u || off==0x24u;
    if(base==0x40004400u || base==0x40011400u)
        return off==0x00u || off==0x08u || off==0x0Cu ||
               off==0x10u || off==0x14u;
    if(base==0x40003800u || base==0x40003C00u)
        return off==0x00u || off==0x04u || off==0x08u;
    if(base==0x40021000u)
        return off==0x18u || off==0x1Cu;
    return 0;
}

/* ---- JEDEC ID da flash externa (p/ dica de capacidade no PING) ---- */
static u8 jedec_cap(void){
    u8 cap;
    CS_ASSERT = CS_BIT;
    (void)spi_xchg(0x9f);
    (void)spi_xchg(0);       /* mfr  */
    (void)spi_xchg(0);       /* type */
    cap = (u8)spi_xchg(0);   /* capacidade (log2 do tamanho) */
    CS_DEASSERT = CS_BIT;
    if(cap < CAP_MIN || cap > CAP_MAX) cap = CAP_MAX;
    return cap;
}

/* ---- handler de um comando ---- */
static void handle(u8 cmd, u32 addr, u32 len){
    u8 buf[64]; u16 crc; u32 off, n, i;
    switch(cmd){
    case 1: {  /* PING -> SIG(8) + CAP(4LE) */
        static const u8 sig[8] = {'R','T','1','K','P','R','O','1'};
        u8 d[12]; u32 cap = 1u << jedec_cap();
        for(i=0;i<8;i++) d[i]=sig[i];
        d[8]=(u8)cap; d[9]=(u8)(cap>>8); d[10]=(u8)(cap>>16); d[11]=(u8)(cap>>24);
        tx_hdr(0,12,&crc); tx_data(d,12,&crc); tx_end(crc);
        break; }
    case 2: {  /* DUMP addr,len  -> flash SPI externa (stream em pedacos de 64) */
        tx_hdr(0,(u16)len,&crc);
        off=0; while(off<len){ n=len-off; if(n>sizeof(buf)) n=sizeof(buf);
            ext_read(buf, addr+off, n); tx_data(buf,n,&crc); off+=n; }
        tx_end(crc); break; }
    case 7: {  /* MEMREAD addr,len -> leitura DIRETA (flash interna/RAM/perifericos) */
        tx_hdr(0,(u16)len,&crc);
        off=0; while(off<len){ n=len-off; if(n>sizeof(buf)) n=sizeof(buf);
            const volatile u8* s=(const volatile u8*)(addr+off);
            for(i=0;i<n;i++) buf[i]=s[i];
            tx_data(buf,n,&crc); off+=n; }
        tx_end(crc); break; }
    case 8: {  /* RTC BPR0..BPR19, 20 palavras de 32 bits */
        if(addr!=0x40002850u || len!=80u){ resp_status(0xFC); break; }
        tx_hdr(0,80,&crc);
        for(i=0;i<20;i++){
            u32 v=*(volatile u32*)(0x40002850u+4u*i);
            u8 b[4]={(u8)v,(u8)(v>>8),(u8)(v>>16),(u8)(v>>24)};
            tx_data(b,4,&crc);
        }
        tx_end(crc); break; }
    case 9: {  /* BK4819: addr = primeiro reg, len = numero de regs */
        if(addr>0x7fu || len==0u || len>128u-addr){ resp_status(0xFC); break; }
        tx_hdr(0,(u16)(len*2u),&crc);
        for(i=0;i<len;i++){
            u32 v=bk_read(addr+i);
            u8 b[2]={(u8)v,(u8)(v>>8)};
            tx_data(b,2,&crc);
        }
        tx_end(crc); break; }
    case 10: { /* JEDEC ID da flash externa, sem escrita na flash */
        if(addr!=0u || len!=3u){ resp_status(0xFC); break; }
        u8 id[3];
        CS_ASSERT=CS_BIT;
        (void)spi_xchg(0x9fu);
        for(i=0;i<3;i++) id[i]=(u8)spi_xchg(0);
        CS_DEASSERT=CS_BIT;
        tx_hdr(0,3,&crc); tx_data(id,3,&crc); tx_end(crc); break; }
    case 11: { /* registro MCU de 32 bits, whitelist e um por frame */
        if(len!=4u || !mmio32_allowed(addr)){ resp_status(0xFC); break; }
        u32 v=*(volatile u32*)addr;
        u8 b[4]={(u8)v,(u8)(v>>8),(u8)(v>>16),(u8)(v>>24)};
        tx_hdr(0,4,&crc); tx_data(b,4,&crc); tx_end(crc); break; }
    default:   /* ERASE/PROG/VERIFY/desconhecido: ferramenta e read-only */
        resp_status(0xFF); break;
    }
}

/* ---- loop principal do modo-manutencao ---- */
static void maint_loop(void){
    u8 pay[260];
    for(;;){
        if(rxb()!=0xAA) continue;            /* sincroniza no HDR */
        u8 cmd=rxb();
        u8 a[4],l[4]; int i;
        for(i=0;i<4;i++) a[i]=rxb();
        for(i=0;i<4;i++) l[i]=rxb();
        u32 addr=a[0]|((u32)a[1]<<8)|((u32)a[2]<<16)|((u32)a[3]<<24);
        u32 len =l[0]|((u32)l[1]<<8)|((u32)l[2]<<16)|((u32)l[3]<<24);
        u32 plen=(cmd==4)?len:0;             /* so PROG carrega payload */
        if(plen>sizeof(pay)){ for(u32 k=0;k<plen+3;k++)(void)rxb(); resp_status(0xFE); continue; }
        for(u32 k=0;k<plen;k++) pay[k]=rxb();
        u8 ch=rxb(), cl=rxb(); u16 rcrc=((u16)ch<<8)|cl; u8 end=rxb();
        u8 hb[9]; hb[0]=cmd; for(i=0;i<4;i++) hb[1+i]=a[i]; for(i=0;i<4;i++) hb[5+i]=l[i];
        u16 cc=crc16(0,hb,9); cc=crc16(cc,pay,plen);
        if(end!=0x55 || cc!=rcrc){ resp_status(0xFD); continue; }
        if(cmd==6){ resp_status(0); return; } /* EXIT: volta a bootar */
        handle(cmd, addr, len);
    }
}

/* ---- subida da USART2 (copia do cable_uart_init do 950) ---- */
static void uart_up(void){
#ifdef UART6
    CRM_APB2EN |= USART6_EN;        /* clock USART6 (idempotente)            */
    SERIAL6_GPIO_PRE = SERIAL6_PA13;/* habilita PA13 (pino/transceiver do cabo), como o caller de boot 0x080035F0 */
    u6init(115200u);                /* init de fabrica da USART6 @115200      */
    U6_CTRL1 |= CTRL1_TEN;          /* liga o transmissor                     */
    U6_CTRL1 &= (u16)~CTRL1_RDBFIE; /* DESLIGA IRQ de RX                      */
    (void)U6_STS; (void)U6_DT;
#else
    CRM_APB1EN |= USART2_EN;        /* garante o clock (idempotente)        */
    SERIAL_GPIO_PRE = 0x200;        /* preambulo do app: habilita pino/transceiver do cabo */
    SERIAL_GPIO_PRE = 1;            /* (str 0x200 ; str 1 em 0x40020418, como os callers) */
    u2init(CLOCK_MEAS);             /* taxa em baud escolhida pelo firmware */
    U2_CTRL1 |= CTRL1_TEN;          /* liga o transmissor                   */
    U2_CTRL1 &= (u16)~CTRL1_RDBFIE; /* DESLIGA IRQ de RX (senao o ISR come os bytes) */
    (void)U2_STS; (void)U2_DT;      /* descarta estado anterior             */
#endif
}

/* ---- entrada do hook (substitui o `bl keyscan` em 0x08024426) ---- */
void shim(void){
    keyscan();                      /* preserva o efeito original do call   */
    if(KEYCODE==0xFF) return;       /* sem tecla segurada -> boot normal     */
    uart_up();
#ifdef DIAG
#ifdef UART6
    for(;;){ const char* s="U6\r\n"; while(*s) txb((u8)*s++);
             for(volatile u32 i=0;i<800000u;i++){} }
#else
    for(;;){ const char* s="RT1K\r\n"; while(*s) txb((u8)*s++);
             for(volatile u32 i=0;i<800000u;i++){} }
#endif
#else
    maint_loop();
#endif
}
