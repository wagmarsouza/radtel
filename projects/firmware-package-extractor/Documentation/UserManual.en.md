# User manual — Firmware Package Extractor

## Extract an Intel HEX file

1. Click **Browse package** and select the EXE.
2. Click **ANALYZE PACKAGE**. The file is read only and is never executed.
3. Select a candidate and review its validity, address range, and SHA-256.
4. Click **EXTRACT HEX** and choose a destination.
5. The application writes the HEX, a provenance report, and a JSON manifest.

Invalid candidates receive an `_INVALID` suffix and are never presented as usable firmware.

## Compare with another HEX

Select a candidate, click **Select reference HEX**, then **COMPARE**. Comparison uses addressed memory bytes, so text formatting alone does not count as a firmware difference.

## Convert HEX to BIN

Click **HEX → BIN**, select a valid HEX, and keep the recommended `0xFF` erased-flash fill. The advanced `0x00` option uses zero fill. If the HEX contains no gaps, this choice does not change the output.

## Convert BIN to HEX

Click **BIN → HEX** and select a BIN file. For RT-1000/RT-1000 Pro, keep the recommended `0x08002800` profile. A custom address is available as an advanced option. The resulting range is shown first and the generated HEX is validated automatically before it is saved.

## Warning

Extraction and conversion do not prove hardware compatibility. Preserve original files and their hashes.
