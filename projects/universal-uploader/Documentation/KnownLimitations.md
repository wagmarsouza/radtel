# Limitações conhecidas e riscos residuais

- Nenhuma gravação física foi realizada; testes offline não comprovam funcionamento em hardware real.
- Uma fotografia da placa identifica o MCU deste RT-1000 Pro como AT32F435CGT7 (1.024 KB de flash interna); outras revisões de placa não foram identificadas.
- O protocolo original não possui comando de identificação de modelo; a seleção é responsabilidade explícita do usuário.
- A compatibilidade RT-1000 baseia-se na distribuição conjunta oficial do V1.23 para RT-1000/RT-1000PRO, não em identificação elétrica do rádio conectado.
- Não há verify/readback pós-gravação no uploader original.
- Não há erase ou reboot explícitos no código; podem ocorrer internamente após UPDATE, mas isso não foi provado.
- O original fecha após enviar o último bloco sem aguardar ACK final; o novo aplicativo preserva esse comportamento.
- O timeout de quatro segundos é proteção nova para evitar espera infinita; não houve teste em hardware para calibrá-lo.
- Retransmissão real é desabilitada porque a idempotência não foi comprovada.
- O registro Intel HEX tipo 05 é validado quando existe, mas não é usado na imagem serial, como no original.
- A política aceita dados contínuos desde `0x08002800` até `0x0803FFFF`, limite da imagem de 246 blocos enviada pelo gravador original. Não há comprovação de escrita acima de `0x0803FFFF`.
- Não há mecanismo de recuperação comprovado após corrupção de bootloader/aplicação.
