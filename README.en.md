# niimbot-tools

Unofficial Windows utilities for **NIIMBOT 4.2.8 x64**:

- **Data Matrix patch installer:** replaces the AZTEC menu entry with
  `DATA_MATRIX_24`, while leaving the original `DATA_MATRIX` automatic sizing
  behavior available. Includes exact-file hash checks, backups, paired-file
  rollback, and restoration to the original application files.
- **JCPS exporter:** browse saved templates, preview cached thumbnails, search,
  select, and export JCPS ZIP/JSON files. Reads an Isar database copy in a separate
  process, rather than writing to the original database.

Download the two standalone Windows EXEs from [Releases](https://github.com/tbc0309/niimbot-tools/releases).
Requires Windows x64, .NET Framework 4.8, and a matching NIIMBOT installation.
The user interfaces are currently in Chinese.

**Important:** the patch repurposes AZTEC's `codeType=34`. Templates containing
`DATA_MATRIX_24` will appear as AZTEC on unpatched installations. Original AZTEC
templates also change behavior on patched installations. Unsupported file hashes
are rejected, even if the product version reads 4.2.8. Patching invalidates the
application file's original signature.


Resource sidecars preserve available local references and files; they do not
guarantee portable resource rebinding or reconstruction of arbitrary Excel-bound
templates. Preview thumbnails are not live barcode rendering.

## Inverted Data Matrix

For DATA_MATRIX_24, choose **反色** (the last correction-level option) for inverted modules. Choose **反色+边框** (the third option) for a black frame directly surrounding the inverted code with a double-width left edge. Low and medium remain normal. QR_CODE retains its original High correction level. Inversion is stored as `correctLevel=3`, framed inversion as `correctLevel=2` and preserved in JCPS exports.

## Screenshots

Demo templates are shown with actual local paths; the Windows username is masked.

![Data Matrix patch installer](docs/images/patch-installer.jpg)

![JCPS template exporter](docs/images/jcps-exporter.jpg)

Build on Windows without NuGet:

```powershell
.\build.ps1
.\test.ps1
```

The repository includes synthetic automated tests, not proprietary binaries or
real user templates. See the [Chinese README](README.md), [compatibility notes](docs/compatibility.md),
and [testing guide](docs/testing.md) for the verified scope and limitations.

MIT licensed original project code. Independent from NIIMBOT; see [NOTICE.md](NOTICE.md).
