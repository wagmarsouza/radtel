# Known limitations

- No physical radio was flashed during development.
- The exact MCU and PCB revisions were not identified.
- The original protocol does not identify the connected radio model.
- RT-1000 compatibility is based on Radtel's joint V1.23 distribution for RT-1000/RT-1000PRO, not electrical identification.
- No readback or post-write verification exists in the original updater.
- Erase and reboot may occur internally after UPDATE, but no separate commands were observed.
- The original closes after the last packet without waiting for a final ACK; this behavior is preserved.
- Real retransmission is disabled because command idempotence was not verified.
- The safety policy intentionally blocks firmware with a different data footprint, even if it might be legitimate.
- No manufacturer recovery procedure for a failed RT-1000/RT-1000 Pro application update was found.
