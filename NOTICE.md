# Third-party notices

`niimbot-tools` is an independent community project. It is not affiliated with,
endorsed by, or an official product of NIIMBOT / 精臣.

The MIT license covers this project's original source code and documentation.
NIIMBOT software, trademarks, fonts, native libraries, and user template content
remain subject to their respective rights and licenses. They are not bundled in
this repository or its release packages.

The patch resource contains version-specific hashes and a small reversible byte
delta, not complete NIIMBOT executable files. The user must supply their own
compatible installation.

The JCPS exporter interoperates with the Isar native API provided by the user's
installation; `isar.dll` is not distributed by this project. API references:

- [Isar native bindings, 3.1.0+1](https://github.com/isar/isar/blob/3.1.0%2B1/packages/isar/lib/src/native/bindings.dart)
- [Isar source and license](https://github.com/isar/isar)
- [Zint source](https://github.com/zint/zint) — the installed application's native
  encoder was identified as using Zint; no Zint binary or source implementation
  is bundled here.
