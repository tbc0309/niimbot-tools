# Compatibility and patch scope

Only the following NIIMBOT 4.2.8 Windows x64 build is supported. A version label alone is insufficient: the installer validates the complete SHA-256 of both files.

| File | Original SHA-256 | Patched SHA-256 |
| --- | --- | --- |
| niimbot_netal.dll | a1e58941703079b450e4814a11fedcb90815ce82e99563894954fe57aa9ec62f | 4a6fa379a2de4ee5ffbd53b2483dc0d2a7227b00a77fd0d44fab13f8ff52f020 |
| data/app.so | a3b760b56884b27d4a7c39bfbaea9244bb56a78a8d5208d0a83d3e16b773b289 | 35dccd44d11d3a36f046911b50dc58f11928c9c07e193d3371391e59888235d7 |

## Implementation

The final patch replaces AZTEC (`codeType=34`) with DATA_MATRIX_24. PDF417 (`32`), automatic DATA_MATRIX (`33`), and QR_CODE (`31`) retain their original mappings.

- The Dart OneByteString at file offset `0x55c680` is renamed within its existing allocation, with updated length and Dart string hash.
- Native RVA `0x97c61` maps the former AZTEC case to Zint Data Matrix symbology 71.
- A small `.dm24` executable section is added. The encoder call at RVA `0x363d6` is redirected through a thunk that checks `r13d == 34`, sets option_2 to 8 (24x24), sets option_1 to -1 (ECC200), and tail-calls the original encoder. Other types pass through.
- No Flutter instruction patch is included. The AZTEC menu slot keeps its square resize control.

A native regression test renders 3, 4, 6, and 12 mm symbols at 24 pixels/mm. Each fixed symbol has 23 top-edge transitions (24 alternating modules) and decodes to `123456789`; the automatic counterpart remains 12x12. This is a raster/decoder test, not a physical print test.

## Restoration

The installer reconstructs and verifies the factory files, including the original PE length. Unknown modifications are refused. No template database migration is performed. Existing AZTEC elements use the fixed matrix behavior while the patch is installed; on unpatched machines, fixed-matrix templates are interpreted as AZTEC.

Original NIIMBOT executables, DLLs, Dart snapshots, fonts, and databases are not distributed.

## Editor validation

The AZTEC-slot patch was tested in the official editor: a 96x96-pixel fixed matrix was manually reduced to approximately 64x64 pixels and independently decoded with its original content. A synthetic JCPS containing 3, 4, 6, and 12 mm elements imported successfully. Native high-resolution rasters decode at all four sizes; low-resolution editor previews of very small symbols can lose module detail and should not be treated as print verification. Physical printer output remains untested.
