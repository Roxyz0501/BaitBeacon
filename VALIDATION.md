# Bait Beacon 1.0.0.6 command and listing checks

The Release build for Dalamud API 15 completed with no warnings or errors. All 106 offline checks passed, including saved lists, mooch routes, settings recovery, command text, translations and the bilingual manifest. The three shared C# files match the canonical templates byte for byte.

A local headless test ran Plugin.Draw with Dalamud's ImGui and four Noto Sans CJK faces for 233 frames. It checked the order and stable IDs of all six tabs, selected each of the seven languages through the language selector and compared the rendered description with the command help. All required command glyphs were present. The single registered command has no argument branches. Its table showed one row with three columns. Seven simulated clicks on the copy symbol each sent exactly `/baitbeacon` to an isolated clipboard callback. No command was dispatched.

The test used stand-ins for game services and dependency status. It did not use the system clipboard or a live game client. In-game layout and OS clipboard integration remain unverified.

The packaged manifest matched the source and release metadata for both listing strings. The ZIP contained the DLL, dependency manifest, plugin manifest, LICENSE and NOTICE. The embedded bait data matched the source file.

# Bait Beacon 1.0.0.5 performance checks

Compared with 1.0.0.4 at 7dbb0b5. Windows x64, .NET 10 Release, synthetic inputs, no live client. These figures measure isolated work, not total game latency or FPS.

## Lists and bait

Each row is a median of five batches after 20 warmup operations. Stopwatch elapsed times vary with machine load. Bytes are managed allocations on the calling thread, measured with GC.GetAllocatedBytesForCurrentThread.

| Work per batch | Old ms | New ms | Old bytes | New bytes |
| --- | ---: | ---: | ---: | ---: |
| 1,200 unchanged metadata polls | 275.00 | 76.22 | 230,400 | 0 |
| 30 forced reads and parses | 107.33 | 38.48 | 23,596,784 | 4,230,240 |
| 1,000 selection refreshes with identical effective IDs | 27.01 | 2.40 | 9,208,000 | 0 |
| 3,600 unchanged frames of row preparation | 29.81 | 0.40 | 26,553,600 | 0 |

The two readers used the same 61,391-byte file with 100 lists, 104 input IDs per list and 101 effective IDs. Results serialized identically. Each reader read the body once at startup, zero times on unchanged checks and once per explicit reload. The three-second interval, 8 MiB limit and forced reread are retained. Input writes and external network requests are zero. The reader runs synchronously on the plugin thread. UI navigation does not initiate further reads.

The selection benchmark compares the earlier first-match lookup and catalog resolution to selecting the last list across alternating snapshots with distinct arrays. After the initial selection the rod predicate ran 101,000 vs zero times per batch. Only the current selection is retained. Changes to enabled IDs, missing selections and switching to different contents invalidate the result. No change to fishing recipes or traversal.

For row preparation, the prior sorting, lookup and formatting loop and the new BaitRows class used synthetic item names, 20 bait, four unknown fish, Japanese labels and a constant quantity of ten. Total rendered string lengths matched. New names were resolved 24 times on first preparation and zero times on subsequent unchanged frames. This excludes inventory reads, game sheets, ImGui and unrelated window allocations. Language, culture or result changes rebuild rows. Quantity changes replace the corresponding line. The displayed list still checks all four player bags per frame when it has bait.

## Inventory overlays

Offline stubs executed the previous and current overlay code for 3,600 simulated frames per scenario at 60 Hz after 100 warmup frames. Counts cover calls from overlay drawing only.

| Scenario | Old | New |
| --- | ---: | ---: |
| Closed, parent addon lookups | 18,000 | 3,000 |
| Closed, inventory and order manager lookups combined | 7,200 | 0 |
| Closed, slot reads | 0 | 0 |
| Normal or retainer page 7, container lookups | 126,000 | 3,600 |
| Large or premium saddlebag, container lookups | 252,000 | 7,200 |
| Expanded, container lookups | 504,000 | 14,400 |
| Expanded, slot reads | 504,000 | 504,000 |
| Expanded, markers | 14,400 | 14,400 |
| Expanded, managed bytes in overlay loop | 806,400 | 0 |

The fixture used 35 slots per physical page and one bait stack per page. The number of containers accessed depends on sort order. Marker positions and counts agreed across 23 changing frames covering movement, cross-page sorting, reloads, simultaneous windows and toggles. Disabled highlighting made zero queries. Setup/show notifications wake the next draw. When all relevant windows are closed, a missed event falls back to the first draw at or after 100 ms since the last probe. A simulated missing notification recovered at the 100 ms boundary. No native pointer survives the draw.

## Release checks

- 94 offline checks passed, including 13 new discovery, selection, language and row checks. A non-incremental Release build produced zero warnings and errors.
- Synthetic eight-hour unchanged configuration test measured zero writes. 600 edits coalesced to one save of 156 logical bytes with a 148-byte prior backup. Locking, corrupt input, recovery, bounded retries, concurrent saves and shutdown tests passed. Physical SSD writes were not measured.
- SHA-256 comparisons matched for all four template files, both in-project shared files, six untouched configuration, failure, localization and font files, and three embedded UI regions. The shared C# copies match their originals byte for byte.
- ZIP contains the DLL, dependency JSON, manifest, LICENSE and NOTICE. Version, author, URLs, API level and embedded bait data checked. No dependency changes.
- Live game rendering and lifecycle event timing, real sorting and inventory changes, font atlas and end-to-end performance remain unverified.
