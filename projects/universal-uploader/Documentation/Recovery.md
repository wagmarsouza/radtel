# Recuperação e falhas

Não foi encontrado um procedimento oficial específico de recuperação pós-falha para RT-1000/RT-1000 Pro nos arquivos fornecidos ou na página oficial de downloads consultada em 24/11/2026.

A única sequência comprovada na interface original é:

1. conectar o cabo de dados e selecionar a porta;
2. manter PTT pressionado;
3. ligar o rádio;
4. iniciar a atualização.

Ela é documentada como entrada normal no bootloader, não como garantia de recuperação de um rádio parcialmente gravado.

Em caso de falha real:

- preserve o log e o SHA-256 do arquivo;
- não tente comandos manuais ou retransmissões especulativas;
- tente novamente apenas se o rádio ainda entrar no modo documentado acima e a causa externa (cabo/energia/porta) tiver sido corrigida;
- para rádio que não entra no modo de atualização, procure o suporte da Radtel: <https://www.radtels.com/pages/software-download>.

O projeto não implementa bypass de bootloader, SWD/JTAG, downgrade forçado ou desativação de autenticação.
