# User guide

## Offline validation

1. Open `Radtel_RT-1000_Universal_Uploader_EN.exe`.
2. Select the exact radio model.
3. Click **Browse…** and select an Intel HEX file.
4. Click **VALIDATE FIRMWARE**.

No COM port is opened during validation. Review the file SHA-256, record count, data size, address range, embedded version/date, warnings, and compatibility result.

## Dry run

Select a scenario and click **RUN SIMULATION / DRY RUN**. Normal mode builds all 246 packets and exercises progress and logging without opening a serial port. Other scenarios test simulated timeout/retry, unexpected response, and interruption handling.

## Real update

Real mode has not been validated on physical hardware. If you choose to use it:

1. use stable power and a known-good data cable;
2. select the correct COM port explicitly;
3. follow the original updater's bootloader instruction: hold PTT while powering on the radio;
4. verify the model, filename, and SHA-256 in the confirmation dialog;
5. do not disconnect power or data after the UPDATE stage starts.

Cancellation is unavailable during the critical stage because the recovered protocol provides no verified safe interruption mechanism.
