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
