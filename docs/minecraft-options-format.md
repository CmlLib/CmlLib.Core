# Minecraft Java Edition `options.txt` compatibility

All 114 vanilla clients examined from 1.0 through 26.4 and 26.4.1-rc-3 write
one option per line, with a colon between the key and value. A single parser
can preserve these lines across versions. Interpreting or changing a value
requires knowing how the target client encodes that option.

## Reading and saving lines

Split each line at the **first colon**. Keep the key and the rest of the line
exactly as written, including case, whitespace, quotes and additional colons.
Decode a value only when an operation needs its type.

| Line in the file | Key | Raw value |
| --- | --- | --- |
| `lastServer:` | `lastServer` | Empty string |
| `lastServer:[2001:db8::1]:25565` | `lastServer` | `[2001:db8::1]:25565` |
| `fullscreenResolution:1920x1080@60:24` | `fullscreenResolution` | `1920x1080@60:24` |
| `soundDevice:"USB Audio"` | `soundDevice` | `"USB Audio"` (including quotes) |

### Editing an existing file in CmlLib

- Preserve unknown keys, blank lines, duplicate entries and their order.
- Preserve lines without a colon verbatim and skip them during lookups and
  updates. A line containing only `key` leaves the option undefined, while
  `key:` defines an empty value.
- Look up and update the last matching line with a colon. Append new keys.
- Reject CR and LF in keys and raw values. Colons are valid only in values.
  JSON strings can contain escaped line breaks.
- Write each entry on its own line and truncate the destination. A shorter
  replacement must leave no old lines behind.

These rules preserve line contents. Saving can change line endings and add
a final newline. CmlLib limits input to 1 MiB (1,048,576 bytes) by default.
Callers can set a different byte limit for each read. Files exactly at the
limit are accepted.

## Vanilla readers and character encodings

The table describes the vanilla clients. The release ranges refer to the
versions listed below.

| Releases | How the client reads the separator | Read encoding | Write encoding |
| --- | --- | --- | --- |
| 1.0–1.6.1 | Splits at every colon and reads the second field for `lastServer` | JVM default | JVM default |
| 1.6.2–1.9.4 | Still splits at every colon, but takes the full suffix for selected keys such as `lastServer` | JVM default | JVM default |
| 1.10–1.11.2 | Omits empty fields and limits the result to two fields | JVM default | JVM default |
| 1.12–1.14.4 | Omits empty fields and limits the result to two fields | JVM default | UTF-8 |
| 1.15–26.4 | Splits once at the first colon | UTF-8 | UTF-8 |

In 1.10–1.14.4, the reader skips `key:` because no value remains after
empty fields are omitted. It reads `key::two` as `two`. From 1.15 onward,
the reader retains the empty value in `key:` and the leading colon in
`key::two`, matching CmlLib.

CmlLib preserves the port in `lastServer:example.invalid:25565`.
A 1.0 client reads only `example.invalid` from that line. Preserving the
entire value allows a later client to read it.

Use UTF-8 by default and write without a byte order mark (BOM). For files
written with a legacy JVM default, select the original encoding explicitly.
For example, a Korean texture pack name in a CP949 file was corrupted when
read as UTF-8 and survived a CP949 read and write. In 1.12–1.14.4, the
vanilla reader and writer can use different encodings on the same machine.

## Value formats

Choose the format by **option and target version**. Spaces do not determine
whether a value needs quotes. The examples below are individual lines from
different formats.

| Option | Verified releases | Example and interpretation |
| --- | --- | --- |
| `version` | 1.10 onward | `version:1343` is the numeric data version for 1.12.2. Older files may omit this key. |
| `skin` | 1.0–1.6.4 | `skin:Sample Pack.zip` stores the name as plain text. |
| `resourcePacks` | 1.7.2 onward | `resourcePacks:["file/My Pack.zip","file/a,b.zip"]` is a JSON array of strings. |
| `incompatibleResourcePacks` | 1.8.8 onward | `incompatibleResourcePacks:[]` uses the same array format. |
| `key_key.forward` | 1.0–1.12.2 | `key_key.forward:17` stores an integer key code. |
| `key_key.forward` | 1.13 onward | `key_key.forward:key.keyboard.w` stores a key identifier. |
| `renderClouds` | 1.8 | The writer emits a boolean. The reader treats `fast` as `false`. |
| `renderClouds` | 1.8.1–1.18.2 | The writer explicitly emits `true`, `fast` or `false`. A boolean reader cannot cover all three. |
| `renderClouds` | 1.19 onward | The client uses the codec for the cloud mode option. |
| `soundDevice` | 1.18–1.18.2 | `soundDevice:USB Audio` stores plain text. |
| `soundDevice` | 1.19 onward | `soundDevice:"USB Audio"` stores a JSON string. Even a single word or an empty string requires quotes. |

- **Plain text** retains leading and trailing whitespace and literal quotes.
- **JSON strings** require JSON escaping and decoding. For example,
  `soundDevice:"USB A\u0026B \"DAC\""` decodes to `USB A&B "DAC"`.
  Removing outer quotes alone leaves escape sequences in the device name.
- **JSON arrays** preserve the order and contents of each string. Use a JSON
  parser so commas, quotes and backslashes inside names survive a round trip.
- **Numbers and booleans** use a period for the decimal separator, no digit
  grouping and lowercase `true` or `false`. Keep the representation
  independent of the machine's regional settings.

## Verified client versions

The [Mojang version manifest](https://piston-meta.mojang.com/mc/game/version_manifest_v2.json)
provided 104 entries classified as `release` and 10 additional entries
classified as `snapshot` for this check on 2026-12-16. The list includes
every release in that manifest from 1.0 through 26.4. Snapshot coverage is
limited to the ten IDs listed separately.

| Release series | Client IDs |
| --- | --- |
| 1.0 | 1.0 |
| 1.1 | 1.1 |
| 1.2 | 1.2.1, 1.2.2, 1.2.3, 1.2.4, 1.2.5 |
| 1.3 | 1.3.1, 1.3.2 |
| 1.4 | 1.4.2, 1.4.4, 1.4.5, 1.4.6, 1.4.7 |
| 1.5 | 1.5.1, 1.5.2 |
| 1.6 | 1.6.1, 1.6.2, 1.6.4 |
| 1.7 | 1.7.2, 1.7.3, 1.7.4, 1.7.5, 1.7.6, 1.7.7, 1.7.8, 1.7.9, 1.7.10 |
| 1.8 | 1.8, 1.8.1, 1.8.2, 1.8.3, 1.8.4, 1.8.5, 1.8.6, 1.8.7, 1.8.8, 1.8.9 |
| 1.9 | 1.9, 1.9.1, 1.9.2, 1.9.3, 1.9.4 |
| 1.10 | 1.10, 1.10.1, 1.10.2 |
| 1.11 | 1.11, 1.11.1, 1.11.2 |
| 1.12 | 1.12, 1.12.1, 1.12.2 |
| 1.13 | 1.13, 1.13.1, 1.13.2 |
| 1.14 | 1.14, 1.14.1, 1.14.2, 1.14.3, 1.14.4 |
| 1.15 | 1.15, 1.15.1, 1.15.2 |
| 1.16 | 1.16, 1.16.1, 1.16.2, 1.16.3, 1.16.4, 1.16.5 |
| 1.17 | 1.17, 1.17.1 |
| 1.18 | 1.18, 1.18.1, 1.18.2 |
| 1.19 | 1.19, 1.19.1, 1.19.2, 1.19.3, 1.19.4 |
| 1.20 | 1.20, 1.20.1, 1.20.2, 1.20.3, 1.20.4, 1.20.5, 1.20.6 |
| 1.21 | 1.21, 1.21.1, 1.21.2, 1.21.3, 1.21.4, 1.21.5, 1.21.6, 1.21.7, 1.21.8, 1.21.9, 1.21.10, 1.21.11 |
| 26 | 26.1, 26.1.1, 26.1.2, 26.2, 26.3, 26.4 |

The additional snapshot IDs were 1.3, 1.4, 1.4.1, 1.4.3, 1.5, 1.6, 1.6.3,
1.7, 1.7.1 and 26.4.1-rc-3.

### Verification method and limits

For each version, the client JAR was checked against the SHA-1 in Mojang's
version metadata. Inspection of the bytecode that references `options.txt`
identified the reader, writer, option names and value formats.

Tests used those keys with representative values, including samples produced
by Gson for escaped strings and arrays. Across the 114 versions, 7,376 entries
retained their raw values and line order after reading, saving and rereading.
A subset of 6,059 entries also passed numeric, boolean or array conversion
checks. Separate cases covered the two `soundDevice` formats and CP949.

The checks used constructed files. They did not launch each client, validate
every allowed value or test Minecraft's migration of options between versions.
