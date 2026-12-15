# Performance measurements

Measurements are engineering observations, not guarantees. They were taken on the development machine from the Release build with all eight zones visible.

## Phase 1 baseline — 2026-10-18

| Build | Settle/sample | Working set | Private memory | CPU during sample | Result |
|---|---:|---:|---:|---:|---|
| WPF software shadow/transparent windows | 15 s / 10 s | 156.80 MB | 167.96 MB | 5.6406 CPU-s | Rejected |
| Native DWM composition | 10 s / 10 s | 145.17 MB | 93.09 MB | 1.5156 CPU-s | Improved, still above target |
| Correctly settled DWM baseline | 30 s / 30 s | 141.37 MB | 91.76 MB | 0 CPU-s | Idle CPU target met |
| Native tray, no WinForms/System.Drawing | 30 s / 30 s | 123.13 MB | 86.26 MB | 0 CPU-s | Retained Phase 1 result |
| Self-contained redesigned portable build | 30 s / 15 s | 126.29 MB | 85.93 MB | 0 CPU-s | Current release |
| Office-enabled UI, 16 zones | 15 s / 10 s | 134.93 MB | 90.02 MB | 0 CPU-s | Superseded by grouped UI |
| Grouped Office & PDF UI, 7 zones | 30 s / 10 s | 128.41 MB | 86.74 MB | 0 CPU-s | Current portable release |

The application remained responsive and stopped cleanly. The near-zero idle CPU target is met in the settled sample. Office and PDF actions are now grouped into one surface, reducing the active window count from sixteen to seven and lowering memory use. The optional Office engines are not running while FileFlow is idle.
