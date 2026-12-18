# TimmyTask Classic — release-candidate QA
18 December 2026 | Same Windows desktop | **Release validation record**

## Build and UI
This candidate is the user's original 265 x 82-pixel Windows toolbar at the
tested display scale, not the redesigned preview. Its original artwork,
animations, labels and Preferences layout remain unchanged; native drag,
Preferences placement and the original cat window icons are preserved.

Portable executable: dist/TimmyTask.exe (12,028,978 bytes). Source: macro_tool.pyw.
The results below describe the tested engine build. A separate distribution build adds licence texts and a licence-viewing command without changing the engine or normal UI; no additional desktop replay trials were run for that packaging revision.

## Same-machine comparison with TinyTask 1.77
Three alternating launches of each portable executable. Startup is time
to first visible top-level window. Resource figures are medians of three
5-second idle samples following a 1-second settle. Working set and private
memory include the whole process tree.

| Measurement | TimmyTask | TinyTask 1.77 | Lower is better |
|---|---:|---:|---|
| Portable EXE size | 12,028,978 bytes | 36,352 bytes | TinyTask |
| Startup | 1,699.21 ms | 70.87 ms | TinyTask |
| Working set | 49.367 MiB | 14.035 MiB | TinyTask |
| Private memory | 20.305 MiB | 2.145 MiB | TinyTask |
| Idle CPU time per wall-second | 3.118 ms | 6.236 ms | TimmyTask (short, noisy sample) |
| Median relative replay timing error | 7.359 ms | 58.965 ms | TimmyTask |
| Exact real-input replay | 3/3 | 3/3 | Tie |

Both applications recorded an identical controlled click and eight-character
typing workload. Each replay reproduced the full 18-action sequence. Timing
error is the mean absolute deviation of individual received-event timestamps
relative to the first received event, then the median of three replays.
TimmyTask's observed timing error was 87.52% lower in this one workload.
The initial failed TinyTask hotkey trial was discarded because its configurable
hotkeys were not confirmed; the successful trials used its actual toolbar.

TimmyTask has a high-resolution Windows scheduler, local queue of five
recordings, customizable speed/repeats/hotkeys, and original animated toolbar.
TinyTask's published advantages include tiny portable footprint and
macro-to-EXE compilation. Reference: https://tinytask.net/ and
https://www.tinytask.net/support.html. No universal superiority is claimed.

## Stress and regression results
- 13/13 final automated engine tests passed. 250,000 mixed events saved and loaded
  exactly, 343,380-byte native file, 913.06 ms save and 348.12 ms load.
- 250,000 synthetic events dispatched with Windows input intercepted:
  509,573 events/s. This is an engine test, not real desktop injection throughput.
- 500 Hz real-clock scheduler: mean absolute relative timing error 0.3694 ms,
  95th percentile 0.6661 ms, worst 1.1219 ms in that run.
- 40/40 cancellation trials released held inputs; median 9.83 ms, max 10.196 ms.
  Earlier baseline canceled faster on long waits, but timing was less precise.
- 0.5x, 1x, 2x, 5x speed test within tolerance; queue repeat count and all five mouse buttons,
  vertical/horizontal wheel, extended keyboard input tested.
- Malformed-file cases rejected 11/11; granular wheel and extended-key JSON
  round trip fixed; bounded decompression; zero-duration continuous-loop flood
  fixed; blocked input and hook-start failure handled.
- Real TinyTask 1.77 recording file: 360 bytes; parsed all 18 expected events
  (16 correct keyboard events, two mouse click events, duration 0.719s).
- Original UI tests: save/open/clear, theme, pin, scaling, speed, loop, queue
  limits/removal, sleep, reset, toolbar hit zones, 12 Preferences open/close
  cycles, upper/middle/lower placement, cat icons after minimize/restore.
- Prior actual Windows drag regression: 300/300 positions immediate; repeated
  drag, negative X coordinates, exact release, unchanged dimensions/style/icons.

## Changes and remaining verification
No interface redesign. Engine now rejects malformed native recordings and
bounded file size, count and duration (64 MiB, one million events, 24 hours),
preserves precise scroll/key metadata, writes atomically and avoids manual
working-set eviction after opening/saving. If Windows blocks input, replay
stops; hook installation failure no longer claims a recording started.

The controlled real replay trials tested the timing-engine candidate before the
final blocked-input error-reporting hardening; final code passed all regression
checks and was packaged and measured for resources. Only one Windows PC and one
short real workload were measured; do not present timing or CPU percentages as
universal guarantees. Windows 10/clean VM, longer real-workload and elevated
application tests remain recommended before public release. Unsigned builds
may trigger Windows SmartScreen. The distribution package includes dependency licence notices.

Raw records: stress-final.json, live-comparison.json, resource-comparison.json,
tiny-compatibility.json, tiny-generated-qa.rec. Test scripts retained here.
