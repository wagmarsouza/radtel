# Manual do usuário

## 1. Validação offline

1. Abra `Radtel_RT-1000_Universal_Uploader_PT-BR.exe` para português ou `Radtel_RT-1000_Universal_Uploader_EN.exe` para inglês.
2. Selecione o modelo correto.
3. Clique em **Procurar arquivo…** e escolha o Intel HEX.
4. Clique em **VALIDAR FIRMWARE**.

Nenhuma porta COM é aberta nesta etapa. Confira nome, tamanho, SHA-256, registros, bytes efetivos, endereços, segmentos, versão/data internas e todos os avisos.

## 2. Simulação / Dry Run

Escolha um cenário e clique em **EXECUTAR SIMULAÇÃO / DRY RUN**. O modo normal monta os 246 pacotes, calcula os checksums, percorre a máquina de estados e testa progresso/log. Os outros cenários testam timeout/retransmissão simulada, resposta inesperada e interrupção. Nenhuma porta é aberta.

## 3. Atualização real

Use somente após validação e dry run:

1. Conecte o cabo de dados.
2. Selecione explicitamente a porta COM correta; a descrição PnP é mostrada quando o Windows a fornece.
3. Siga a instrução encontrada na interface original: mantenha PTT pressionado e ligue o rádio para entrar no modo de atualização.
4. Clique em **INICIAR ATUALIZAÇÃO REAL**.
5. Confira modelo, arquivo e SHA-256 no diálogo e confirme.
6. Não desligue o rádio, remova o cabo ou feche o programa durante a etapa crítica.

O programa não oferece cancelamento após enviar UPDATE porque o protocolo original não demonstra interrupção segura.

## Indicadores

- **Estado**: portas detectadas/abertura/resultado.
- **Progresso**: porcentagem e bytes sobre 251.904.
- **Etapa atual**: estado, tempo decorrido e estimativa.
- **Log**: frames de controle, blocos amostrados, erros, timeouts e resultado.

Use **Copiar log** ou **Exportar log…** para preservar o diagnóstico.

## Compatibilidade

A política aceita dados contínuos desde `0x08002800` até no máximo `0x0803FFFF` (251.904 bytes). O gravador envia sempre 246 blocos de 1.024 bytes; a parte não representada no HEX é preenchida com zeros, como no original. O arquivo V1.23 de referência termina em `0x0803E3DB`, deixando 7.204 bytes utilizáveis na imagem enviada. A Radtel publica V1.23 conjuntamente para RT-1000 e RT-1000PRO em <https://www.radtels.com/pages/software-download>.

Arquivos com lacunas, dados fora dessa faixa ou vetores iniciais inválidos podem ser simulados e são bloqueados no modo real. Uma foto da placa identificou o MCU como Artery AT32F435CGT7, que possui 1.024 KB de flash interna segundo o [datasheet do fabricante](https://www.arterychip.com/download/DS/DS_AT32F435_437_V2.12_EN.pdf). A capacidade do bootloader do rádio para gravar além de `0x0803FFFF` ainda não foi comprovada; o programa permanece limitado à imagem de 246 blocos já observada.
