# Verified serial protocol

These facts were recovered statically from the original managed updater. Unknown behavior is not inferred.

## Serial configuration

- 115200 baud
- 8 data bits, no parity, 1 stop bit
- DTR enabled after explicit port selection

## Fixed frames

- CONNECT: `39 33 05 10 28`
- UPDATE: `39 33 05 55 6D`
- END (`39 33 05 EE 06`) is declared but not used by the observed flow.

## Sequence

1. Send CONNECT and wait for `0x06`.
2. Repeat until three CONNECT exchanges have been acknowledged.
3. Send UPDATE and wait for `0x06`.
4. Send 246 packets of 1,028 bytes.
5. Wait for `0x06` after the first 245 packets.
6. The original closes after transmitting packet 246 without waiting for a final ACK.

## Data packet

| Offset | Length | Value |
|---:|---:|---|
| 0 | 1 | `0x57` |
| 1 | 1 | high byte of the 16-bit sequential offset |
| 2 | 1 | low byte of the sequential offset |
| 3 | 1024 | firmware image data |
| 1027 | 1 | checksum |

Checksum: modulo-256 sum of bytes 0–1026, plus `0x52`, plus `0x54`, plus `1`.

The real implementation adds only a four-second abort timeout. It does not retry critical commands because idempotence was not verified.
