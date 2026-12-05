# AGENTS.md — WW1 Countryball Grand Strategy (1914)

Panduan kerja khusus proyek **`c:\Users\HP\WW1`** untuk setiap coding agent yang bekerja di workspace ini.

---

## 1. Identitas & Aturan Inti Proyek

- **Engine**: Unity 6 (`6000.6.9f1`), **2D Universal Render Pipeline (URP 17.6)** menggunakan `Assets/Settings/Renderer2D.asset` melalui `Assets/Settings/UniversalRP.asset`.
- **Visi Gameplay**:
  - **World Map (2D)**: Grand Strategy Conquest era Juli 1914 (290 provinsi berbasis data geografis Natural Earth) dengan inspirasi kedalaman map/conquest dari *European War 6: 1914* (ekonomi provinsi, infrastruktur, jenderal historis, diplomasi praktis, tech tree, formable nations).
  - **Combat (2D Real-Time)**: Sistem hybrid — *Auto-Resolve* cepat (`CombatResolver.cs`) untuk sapu bersih, serta *Trench Battle* real-time (`TrenchBattleEngine.cs`) bergaya *Stick War: Legacy* + *Warfare 1917* (3 garis parit, stance Garrison/Defend/Attack, kontrol manual 1 unit, counter antar-unit, pasukan ditarik langsung dari stok negara).
- **Arsitektur Data & Modding**:
  - Seluruh data kampanye bersifat data-driven JSON di `Assets/StreamingAssets/Data/` (`provinces.json`, `countries.json`, `generals.json`, `tech_tree.json`, `formables.json`, `combat_config.json`, `name_pools.json`).
  - Sistem mod di `Mods/` (`ModManager.cs`) dapat menimpa file JSON di atas tanpa mengubah kode C#.
- **Aturan Lisensi Aset (Wajib)**:
  - Seluruh aset visual, audio, dan data geografis wajib berlisensi **CC0 / Public Domain / Royalty-Free**.
  - Aset prosedural dibuat lewat skrip Python di `Tools/AssetGenerators/`. Setiap penambahan aset baru wajib dicatat di `Assets/CREDITS_AND_LICENSES.txt`.
- **Scene & Build**:
  - Scene aktif: `Assets/Scenes/MainMenu.unity` dan `Assets/Scenes/WorldMap.unity`.
  - Rebuild scene & asset bank lewat menu Unity `WW1 Strategy/Build Phase 2 Scenes & Asset Bank` (`Assets/Scripts/Editor/WW1SceneBuilder.cs`).

---

## 2. Daftar Lengkap Plugin Terpasang (`C:\Users\HP\.gemini\config\plugins\`)

Selalu periksa plugin yang relevan sebelum merancang, menulis kode, atau memodifikasi UI/aset:

### Game Development
- `unity` — Plugin resmi Unity (33 skill via `using-unity`: gameplay, UI, URP, audio, build, Unity CLI/pipeline, optimasi).
- `gamedev-skills` — Skill desain & arsitektur game lintas engine (Unity C#, AI, save system, game feel, camera, input, UI/UX, audio, shader, publish).

### Software Engineering & Workflow
- `superpowers` — Disiplin engineering (cek plugin, alignment kebutuhan, rencana terstruktur, TDD, debugging tanpa tebak-tebakan, verifikasi build).
- `karpathy-guidelines` — Berpikir sebelum coding, kesederhanaan, perubahan bedah (*surgical changes*), dan eksekusi terukur.
- `agency-agents` — Indeks 283 persona spesialis lintas divisi (engineering, design, product, testing, dll.).
- `replica-skill` — Alur kerja analisis dan pembangunan ulang aplikasi bertahap.

### UI/UX, Desain & Copywriting
- `ux-honeycomb-design` — UX Honeycomb, 10 Usability Heuristics Nielsen, Laws of UX, Gestalt, grid 8pt/4dp.
- `anti-ai-slop-ui` — Standar UI/UX bebas klise visual AI, semantic layout, dan kelengkapan state komponen.
- `antislop` — Filter anti-slop untuk UI, copywriting, aksesibilitas, layout mobile, dan kebersihan komentar kode.
- `ui-forge` — Desain & audit antarmuka yang khas sesuai karakter produk.
- `humanizer` — Penulisan teks, UI copy, dokumentasi, dan commit message yang natural dan langsung.
- `figma` — Integrasi desain, motion, shader, dan Code Connect dengan Figma.

### Media, Produktivitas & Keamanan
- `kling-ai` — Pembuatan prompt & generasi gambar/video via Kling AI MCP.
- `gdocs`, `gdrive`, `gsheets` — Integrasi Google Docs, Drive, dan Sheets.
- `cybersecurity-skills` — Skill audit keamanan defensif (OWASP, API, mobile, recon, threat modeling, secrets/dependency audit).
- `claude-bughunter` — Skill bug hunting, red team, dan validasi temuan keamanan.

---

## 3. Skill Spesifik yang Paling Relevan untuk Proyek `WW1`

Baca `SKILL.md` (atau file referensi di `using-unity`) sebelum mengerjakan domain di bawah ini:

| Domain Tugas di `WW1` | Skill yang Wajib Dipakai | Sumber Plugin |
| :--- | :--- | :--- |
| Semua tugas Unity (index utama) | `using-unity` (`unity-cli`, `unity-pipeline`, `unity-package-management`) | `unity` |
| C# MonoBehaviour, `.meta`/GUID, test CLI | `unity-csharp-scripting`, `unity-scriptableobjects` | `gamedev-skills` |
| Core loop, polish, win/loss, feel keseluruhan | `craft-game-floors` | `unity` |
| Strategic AI peta dunia & AI parit | `game-ai`, `ai-behavior-trees-utility-ai` | `gamedev-skills` |
| Save / Load kampanye JSON & migrasi versi | `save-systems` | `gamedev-skills` |
| Juice *Trench Battle* (shake artileri, hit-stop, knockback) | `game-feel` | `gamedev-skills` |
| HUD Peta Dunia & Tactical Clash UI | `create-ui`, `optimize-text-mesh-pro`, `game-ui-ux`, `ux-honeycomb-design`, `anti-ai-slop-ui` | `unity`, `gamedev-skills`, `ux-honeycomb-design`, `anti-ai-slop-ui` |
| Kamera pan/zoom 2D peta dunia | `camera-systems` | `gamedev-skills` |
| Input System & kontrol manual unit | `unity-input-system`, `input-systems` | `gamedev-skills` |
| Audio Mixer, volume BGM/SFX, variasi tembakan | `audio-design`, `optimize-audio`, `route-audio-to-mixer-groups` | `gamedev-skills`, `unity` |
| Sprite Countryball, Atlas & lisensi CC0 | `create-game-assets`, `manage-sprite-atlas`, `sprite-editor` | `gamedev-skills`, `unity` |
| Shader `WorldMapOverlay.shader` & efek visual | `shader-programming` | `gamedev-skills` |
| Animasi unit / UI | `unity-animation` | `gamedev-skills` |
| Lokalisasi bahasa (ID / EN) | `localize-unity-project` | `unity` |
| Optimasi FPS & ukuran build | `performance-optimization`, `unity-build-pipeline`, `unity-build-size` | `gamedev-skills` |
| Dokumentasi GDD & rilis Steam/itch | `game-docs`, `steam-publish`, `itch-publish` | `gamedev-skills` |
| Disiplin coding, debugging & teks | `superpowers`, `karpathy-guidelines`, `humanizer`, `antislop` | masing-masing plugin |

---

## 4. Peta Folder & Verifikasi Kerja

- `Assets/Scripts/Core/` — `DataModels.cs`, `GameDataLoader.cs`, `GameAssetBank.cs`, `GameSessionContext.cs`.
- `Assets/Scripts/Simulation/` — `WorldStateManager.cs`, `GameClock.cs`, `ArmyManager.cs`, `LogisticsManager.cs`, `PublicOrderManager.cs`, `GeneralManager.cs`, `CombatResolver.cs`, `TrenchBattleEngine.cs`.
- `Assets/Scripts/Map/` — `ProvinceLookup.cs`, `MapCameraController.cs`, `MapModeRenderer.cs`, `MapUnitOverlay.cs`.
- `Assets/Scripts/UI/` — `MainMenuUI.cs`, `WorldMapHUD.cs`, `TacticalClashUI.cs`, `UIBuilderHelper.cs`.
- `Assets/Scripts/Modding/` — `ModManager.cs`.
- `Assets/Scripts/Editor/` — `WW1SceneBuilder.cs`, `WW1AssetImportSettings.cs`.

### Standar Sebelum Menyatakan Tugas Selesai
1. Pastikan perubahan hanya menyentuh file yang relevan (tidak mengubah aset/kode di luar ruang lingkup).
2. Jika mengubah skrip C# atau shader, verifikasi kompilasi tanpa error (melalui Unity Editor atau batchmode `Unity.exe -batchmode -quit -projectPath "c:\Users\HP\WW1"` jika Editor tidak sedang mengunci proyek).
3. Jika menambah aset seni/audio, pastikan berlisensi CC0 dan catat sumbernya di `Assets/CREDITS_AND_LICENSES.txt`.
