# Manual do usuário — Firmware Package Extractor

## Extrair um HEX

1. Clique em **Selecionar pacote** e escolha o EXE.
2. Clique em **ANALISAR PACOTE**. O arquivo é somente lido; nunca é executado.
3. Selecione um candidato da lista e confira integridade, endereço e SHA-256.
4. Clique em **EXTRAIR HEX** e escolha o destino.
5. O aplicativo grava o HEX, um relatório de procedência e um manifesto JSON.

Um candidato inválido recebe o sufixo `_INVALID` e nunca é apresentado como firmware utilizável.

## Comparar com outro HEX

Selecione um candidato, clique em **Selecionar HEX de referência** e depois em **COMPARAR**. A comparação considera os bytes por endereço, ignorando diferenças meramente textuais.

## Converter HEX para BIN

Clique em **HEX → BIN**, selecione um HEX válido e mantenha a opção recomendada `0xFF` para representar flash apagada. A opção avançada `0x00` reproduz preenchimento com zeros. Se não existirem lacunas, a escolha não altera o resultado.

## Converter BIN para HEX

Clique em **BIN → HEX** e selecione o BIN. Para RT-1000/RT-1000 Pro, mantenha o perfil recomendado `0x08002800`. O endereço personalizado aparece como opção avançada. O intervalo final é mostrado antes da geração e o HEX é validado automaticamente antes de ser salvo.

## Aviso

Extração e conversão não comprovam compatibilidade com hardware. Preserve os arquivos originais e seus hashes.
