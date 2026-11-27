# Changelog

## 1.2.0 — 2026-11-27

- Reorganização do uploader dentro do repositório compartilhado de ferramentas Radtel.
- Inclusão das compilações completas em português do Brasil e inglês.
- Inclusão de comandos combinados de compilação, checksums e testes.
- Confirmação de 17/17 testes em cada idioma e inspeção visual das duas interfaces.

## 1.0.0 — 2026-11-24

- Análise estática e descompilação do uploader original.
- Extração normalizada do firmware Intel HEX embutido.
- Parser robusto para registros Intel HEX 00, 01, 02, 03, 04 e 05.
- Verificação de checksum, EOF, sobreposição, duplicatas, lacunas e limites.
- Interface WinForms com enumeração COM sem abertura automática.
- Detecção de versão e data a partir do conteúdo do firmware.
- Política de mapa de memória baseada no uploader e firmware oficiais.
- Simulador com sucesso, timeout/retransmissão simulada, resposta inesperada e interrupção.
- Preservação dos frames, checksum, blocos e sequência do protocolo original.
- Log em tempo real, cópia/exportação e progresso com tempo decorrido/estimado.
- 17 testes automatizados aprovados.
- Teste visual no Windows 11 aprovado; nenhuma comunicação física executada.
