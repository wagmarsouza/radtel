# Known limitations

- No physical radio was flashed during development.
- A board photograph identifies the RT-1000 Pro MCU as AT32F435CGT7 (1,024 KB internal Flash); other PCB revisions have not been identified.
- The original protocol does not identify the connected radio model.
- RT-1000 compatibility is based on Radtel's joint V1.23 distribution for RT-1000/RT-1000PRO, not electrical identification.
- No readback or post-write verification exists in the original updater.
- Erase and reboot may occur internally after UPDATE, but no separate commands were observed.
- The original closes after the last packet without waiting for a final ACK; this behavior is preserved.
- Real retransmission is disabled because command idempotence was not verified.
- The uploader accepts contiguous application data up to `0x0803FFFF`, the end of the original writer's 246-block image. Writes beyond that address have not been verified.
- No manufacturer recovery procedure for a failed RT-1000/RT-1000 Pro application update was found.
