# Compatibility and patch scope

Only the following NIIMBOT 4.2.8 Windows x64 build is supported. A version label alone is insufficient: the installer validates the complete SHA-256 of both files.

| File | Original SHA-256 | Patched SHA-256 |
| --- | --- | --- |
| niimbot_netal.dll | a1e58941703079b450e4814a11fedcb90815ce82e99563894954fe57aa9ec62f | aab5dc5501c92a61f93ec8d4b48a3907025f76f4fbdf36283c30f30e8fc0e57d |
| data/app.so | a3b760b56884b27d4a7c39bfbaea9244bb56a78a8d5208d0a83d3e16b773b289 | e6073ca53b8f87ea783faf2f081bd10f5244fc47714923f1f55767a25d55149d |

## Implementation

The final patch replaces AZTEC (`codeType=34`) with DATA_MATRIX_24. PDF417 (`32`), automatic DATA_MATRIX (`33`), and QR_CODE (`31`) retain their original mappings.

- The Dart OneByteString at file offset `0x55c680` is renamed within its existing allocation, with updated length and Dart string hash.
- Native RVA `0x97c61` maps the former AZTEC case to Zint Data Matrix symbology 71.
- A small `.dm24` executable section is added. The encoder call at RVA `0x363d6` is redirected through a thunk that checks `r13d == 34`, sets option_2 to 8 (24x24), sets option_1 to -1 (ECC200), and tail-calls the original encoder. Other types pass through.
- The AZTEC menu slot keeps its square resize control.
- For codeType 34 and correctLevel 2 or 3, the native thunk swaps the symbol's foreground/background hex colors before encoding. Levels 0–1 and other types are unchanged.
- The Dart correction-level builder uses a leaf trampoline to replace the High label with 反色 and the Quartile label with 反色+边框 only for codeType 34. Both current editor call paths are checked; QR_CODE remains unchanged.
- The two strings are added to the isolate read-only data image. Following ELF metadata is relocated with updated dynamic pointers, section/symbol sizes and EH frame references. Executable mapping and Windows unwind records cover the added leaf code. No Dart allocation or runtime call is made inside the trampoline.

A native regression test renders 3, 4, 6, and 12 mm symbols at 24 pixels/mm. Each fixed symbol has 23 top-edge transitions (24 alternating modules) and decodes to `123456789`; the automatic counterpart remains 12x12. This is a raster/decoder test, not a physical print test.

## Restoration

The installer reconstructs and verifies the factory files, including the original PE length. Unknown modifications are refused. No template database migration is performed. Existing AZTEC elements use the fixed matrix behavior while the patch is installed; on unpatched machines, fixed-matrix templates are interpreted as AZTEC.

Original NIIMBOT executables, DLLs, Dart snapshots, fonts, and databases are not distributed.

## Editor validation

The AZTEC-slot patch was tested in the official editor: a 96x96-pixel fixed matrix was manually reduced to approximately 64x64 pixels and independently decoded with its original content. A synthetic JCPS containing 3, 4, 6, and 12 mm elements imported successfully. Native high-resolution rasters decode at all four sizes; low-resolution editor previews of very small symbols can lose module detail and should not be treated as print verification. Physical printer output remains untested.

## Inversion validation

Native renders at correction levels 0, 1, 2 and 3 decode to the same payload. Levels 0–1 are unchanged; the 576 module-center samples at level 3 are exact logical complements. The official editor displays 反色 for DATA_MATRIX_24 and 高 for QR_CODE. Paired-file installation, upgrades from recognized builds and exact factory restoration are tested using private copies of the user's original files.

## Framed inversion

For correction level 2, the encoder adds black quiet space, compacts the RGB buffer to an overall 29x28 module canvas, and paints a white frame: 2 modules on the left, 1 on the other three sides, with a 1-module black gap around the 24x24 core. Only the bitmap is decorated; encoded rows and columns remain 24x24. All 576 sampled core modules are inverse complements of the normal symbol. Native and official-editor screen outputs decode to the original payload. The displayed frame follows the element's outer-box scaling; physical print output remains untested.
