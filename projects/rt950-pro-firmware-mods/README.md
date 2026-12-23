# RT-950 Pro — Firmware mods (airband + modes)

Community firmware build for the **Radtel RT-950 Pro** (factory **V0.30**), produced by static reverse engineering. It is delivered as **two patches** over the factory image. Each patch is a full flashable image in `.BTF` (flasher container) and `.bin` (raw image, 398,336 bytes, base `0x08003000`).

**Patch 1 + Patch 2's AIRTOG layer together form the final canonical build.** Flashing **Patch 2** gives everything (it already contains Patch 1 plus the AIRTOG airband-TX layer); **Patch 1** is the same build with airband TX and the AIRTOG indicator removed.

## Patches

| Patch | What it does |
|---|---|
| **Patch 1 — BASE** (`PATCH1_BASE_RX18-999_TXexcetoAIR`) | RX open **18–999 MHz** in AM/FM/SSB (airband RX included); TX open **18–999 MHz except the airband 108–136 MHz** (airband TX blocked); correct **FM / AM / SSB** mode labels on each VFO; SSB TX via reduced-carrier DSB-AM. **No AIRTOG, no airplane icon.** |
| **Patch 2 — AIRTOG** (`PATCH2_AIRTOG_airbandTX`) | Everything in Patch 1 **plus** the **AIRTOG** toggle: **power-on + `0`** enables airband (108–136 MHz) TX in all modes, shows an **airplane icon** in the status bar and an **AIR ON / OFF** splash, and the state persists across reboots. This is the **final canonical** image. |

> **Enabling airband TX (Patch 2 / AIRTOG):** turn the radio on while holding **`0`** (**power-on + `0`**) to toggle AIRTOG. When ON, airband (108–136 MHz) TX is enabled in all modes, the airplane icon appears and an **AIR ON / OFF** splash is shown; the state persists across reboots. Patch 1 has no airband TX and no toggle.

### Feature detail

- **Wide RX/TX 18–999 MHz.** The factory band limits are opened for RX/tuning and TX. In Patch 1 the airband (108–136 MHz) is the only TX-blocked range; in Patch 2 it is TX-enabled only while AIRTOG is ON.
- **Airband no longer forced to AM.** On 108–136 MHz the radio followed a forced-AM path; both patches make RX and TX follow the channel's real modulation (FM / AM / SSB).
- **VFO mode labels.** The factory display showed only "AM"; FM and SSB labels now appear above the frequency on each of the 3 VFOs, driven by the channel's real modulation.
- **SSB TX — reduced-carrier DSB-AM (honest).** The BK4829 cannot generate true single-sideband. SSB TX here is amplitude modulation with the carrier bias halved (≈ −6 dBc residual carrier). It is **double-sideband with residual carrier**, intelligible on an SSB receiver but not a clean SSB signal. The carrier cannot be fully suppressed without a phase arm, which this chip cannot do cleanly.
- **Airplane icon position (Patch 2).** The icon sits in the free slot to the **right of the Bluetooth icon** on the top bar (before the power-saving icon), so it does not overlap any existing icon (GPS, Crossband-Repeat, RPT-Speaker, Bluetooth, power-saving, battery) nor the GPS-locked clock.

## Files

| File | Size | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.BTF` | 399,360 B | `30ccb8e6cead0542d41abffc55c154904bcd0faddb32fd1d95a469a920006eaf` |
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.bin` | 398,336 B | `ea586663730f21c9a3696865f199d532ad41f20bb38b0546b4e948de5320c76a` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.BTF` | 399,360 B | `b8b5a8ea470b492dfe1aca5085f9d6e69372d80ddee9468ab5acf1cfd102e869` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.bin` | 398,336 B | `df4b9ccec6b2ef48028e75c8e8be0b52ea852ad97a5e868363cd5347e9b59e9a` |
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO.BTF` (= Patch 2) | 399,360 B | `b8b5a8ea470b492dfe1aca5085f9d6e69372d80ddee9468ab5acf1cfd102e869` |
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO.bin` (= Patch 2) | 398,336 B | `df4b9ccec6b2ef48028e75c8e8be0b52ea852ad97a5e868363cd5347e9b59e9a` |

The same `.BTF` files are attached to [**RT-950 Pro firmware mods**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v1) under Releases.

## Release v2 — AM/SSB TX fix and 9-mode builds

Newer builds are attached to the [**RT-950 Pro firmware mods v2**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v2) release. They keep the band behavior described above (RX 18–999 MHz; TX 18–999 MHz except the airband 108–136 MHz unless AIRTOG is on). The 9-mode images are larger than the two patches (`.bin` 401,408 or 402,432 bytes, same base `0x08003000`).

| Build | What it is |
|---|---|
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO_TXPWR_LMH_ALLEQ` | 3 modes (FM / AM / SSB) with the AM/SSB TX level fix. |
| `RT950_OEM_V0.30_v18_9MODOS_TXMODO_TXPWR_LMH_ALLEQ` | 9 modes (FM AM SSB WFM NFM BYP RAW CW FSK) with per-mode RX and TX and the AM/SSB TX level fix. |
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO` | **9-mode canonical build**: the Patch 2 canonical image plus the 9-mode layer (nine entries in the RX Modulation menu and mode labels on the VFO). Bench-tested on the owner's radio. It predates the AM/SSB TX level fix and the per-mode RX/TX rework of the `TXMODO_TXPWR_LMH_ALLEQ` build. Also committed in this folder. |

| File | Size | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO.BTF` | 402,432 B | `22be9f8d978b22b1d1165184cf456fe03e9debffb12c360f222b45d3425940c9` |
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO.bin` | 401,408 B | `000f5fece1e22b415936ce3137b80137618c84ed672d54c76a28765f80240d84` |

The SHA-256 of every v2 file is in `SHA256SUMS_v2.txt`, attached to the release.

## Release v3 — Improved AM TX (9-mode canonical)

The current **9-mode canonical** is `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO`, attached to the [**RT-950 Pro firmware mods v3**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v3) release. It keeps the band behavior and the nine modes (FM AM SSB WFM NFM BYP RAW CW FSK) of the earlier 9-mode builds, and replaces the shallow AM TX with a **genuinely modulated, deep AM**.

- **Deep AM TX via a software loop.** The BK4829 has no AM modulator, so stock AM TX is weak. This build runs a timer ISR that reads the microphone and **PWM-chops the PA** to modulate the carrier amplitude — real amplitude modulation. The resting carrier sits near the chop's practical ceiling (~84% duty) for power, the modulation depth is tuned so voice peaks swing deep without over-modulating, and the level follows the voice dynamically (a slow peak tracker) so the AM **"breathes"** between loud and soft, closer to the RT-1000 Pro's AM. A small PA-drive (APC) boost is applied as well.
- **SSB / DSB.** As before, the chip cannot do true single-sideband; the SSB (mode 2) path uses the same amplitude engine with the carrier bias halved (reduced-carrier DSB-AM, ≈ −6 dBc). Intelligible on an SSB receiver, not a clean SSB signal.
- **Band / modes / icon** are inherited from the earlier builds (RX 18–999 MHz; TX 18–999 MHz except the airband 108–136 MHz unless AIRTOG is on; per-VFO mode labels; airplane icon).

| File | Size | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO.BTF` | 403,456 B | `77756f4b8dc3f631c0d02b92e9ae643b139073cd033e138234e818135d3b7b66` |
| `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO.bin` | 402,432 B | `9c2ea78719da72072294d118935f864ff61cbfed12504f00536e0c8f5ed007fa` |

The AM TX depth/power and the mode behavior were **bench-tested on the owner's radio** (real, nuanced AM in AM and reduced-carrier DSB in SSB). The SHA-256 of every v3 file is in `SHA256SUMS_v3.txt`, attached to the release.

## Release v4 — Symmetric AM TX (z2 / z5)

Two new **functional AM-TX builds** that improve the *quality* of the modulation over v3. v3's AM parks the carrier near the chop ceiling (~84% duty) and modulates only downward — loud, but a one-sided (half-wave) envelope. v4 makes the AM **symmetric** (the envelope swings both above and below the carrier), which sounds cleaner on an AM receiver, and uses a **noise-shaped chop** that spreads the discrete 16 kHz chop spur into a lower, broad floor.

Both were **bench-tested functional** on the owner's radio. **`AM_z5_SIM60` is the recommended canonical AM build** — its higher carrier gives more average power while keeping the symmetric sound; `AM_z2_ACC1500_RADMOD` is the faithful RadMod port, kept as the cleaner, lower-power alternative.

- **`AM_z2_ACC1500_RADMOD`** — a port of the **ACC1500** AM technique from the **RadMod** firmware for this radio (credit for the ACC1500 algorithm goes to the RadMod author). The carrier sits at ~50% duty and the PA chop runs a first-order **error-feedback sigma-delta**: it accumulates the OFF time beyond a 1500-tick threshold and releases the OFF edge on a noise-shaped schedule, spreading the 16 kHz mirror. Classic symmetric AM — cleaner sound, lower average power.
- **`AM_z5_SIM60`** — the same ACC1500 engine with the carrier raised to **~60% duty**. 60% is the symmetry sweet spot: the sigma-delta's edge-skip lets the positive half rise toward ~100% while the negative half reaches the chop floor, so 60% is the midpoint of the usable range — the **highest carrier that still modulates symmetrically**. Keeps z2's symmetric sound but with noticeably more average power.

- **`AM_z6_SIM67_MAXPOT`** — the **maximum-power** build, carrier at ~67% duty. This is **above the symmetry ceiling**, so the modulation starts to bias to one side and the audio quality drops a little — an **acceptable trade for more power**. Pick this only if you want the loudest carrier and don't mind the slight loss of audio quality; otherwise z5 is the better all-round choice.

Both share the earlier builds' wide RX/TX and the software ISR PA-chop AM engine (the BK4829 has no AM modulator). The nine-mode canonical of v3 is unchanged; v4 is specifically about the AM-TX quality.

| File | Size | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_AM_z2_ACC1500_RADMOD.BTF` | 403,456 B | `867846230a804d51f23da13089a94520b54edbdb1e88b437ce8dc9c58d287b36` |
| `RT950_OEM_V0.30_AM_z2_ACC1500_RADMOD.bin` | 402,432 B | `e4cda8f0828bc7b14db611d897fc8f0b57eb9cc4484a1cbaffa8bb9c000f4594` |
| `RT950_OEM_V0.30_AM_z5_SIM60.BTF` | 403,456 B | `7883f41e591653454e36b7fa58d565aafc28e8b53d93543d3ca69afbaac008f3` |
| `RT950_OEM_V0.30_AM_z5_SIM60.bin` | 402,432 B | `814548af676e1834ce75fb6600fd7906ec8507577f88c49340d9c360ca58314b` |
| `RT950_OEM_V0.30_AM_z6_SIM67_MAXPOT.BTF` | 403,456 B | `cf7dc887ffed2a6c25e4c5f3f964000a35668918216ca75eeb87f5777e74ad37` |
| `RT950_OEM_V0.30_AM_z6_SIM67_MAXPOT.bin` | 402,432 B | `6a1ebd06fb57ef02250b5a5172a045fe3431c43a10e16fcf97e4855204c4694e` |

The SHA-256 of every v4 file is in `SHA256SUMS_v4.txt`, attached to the release.

## Validation (honest)

- **Anti-brick (emulation).** The boot path of every image is **byte-identical** to the known-good base image, verified by differential boot emulation. The mod lives entirely in a free flash region above the factory image; the boot/OEM path is untouched.
- **RF, audio and display are bench facts.** Wide RX/TX, the reduced-carrier SSB TX, the airband behaviour, the VFO labels and the airplane icon were confirmed on the owner's radio. Emulation only proves anti-brick and logic, never the signal on the antenna.
- Patch 1 and Patch 2 differ only in the AIRTOG layer; the SSB modulation and all other features are identical between them.

## How to flash

Use the RT-950 Pro flasher with the `.BTF` file. **Verify the SHA-256 before flashing.** Flashing is the responsibility of the person who flashes and transmits.

## Revert

Reflash the original factory firmware (**V0.30**). Nothing here is permanent.

## Disclaimer

Study / reverse-engineering project for owners of their own radio. Not affiliated with Radtel. No warranty. Transmitting outside your licence / authorised band is illegal in most countries — use is the sole responsibility of whoever flashes and transmits.
