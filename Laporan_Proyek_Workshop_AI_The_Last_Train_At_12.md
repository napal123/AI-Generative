# LAPORAN PROYEK MATA KULIAH WORKSHOP
## WORKSHOP KECERDASAN BUATAN GENERATIF UNTUK GAME

### **THE LAST TRAIN AT 12**
**Genre:** 2D Side-Scrolling Mystery Puzzle Adventure (Time-Loop & Stealth) | **Engine:** Unity 2022.3.62f2 (C#, UGUI, TextMeshPro)

> **Key Visual Game:** [`Assets/Resources/UI/UI_MainMenu_Backdrop.jpg`](Assets/Resources/UI/UI_MainMenu_Backdrop.jpg) *(atau sisipkan Logo PENS maks. 4 x 4 cm saat dicetak ke `.docx`)*

| Identitas | Keterangan |
| :--- | :--- |
| **Nama Mahasiswa / Kelompok** | **Keyvalle Kirana Tirta — 5223600035** |
| **Kelas / Semester** | *[Diisi Mahasiswa: Kelas — mis. 4 D4 Teknologi Game / Semester 7]* |
| **Dosen Pengampu** | **Muhammad Fajrul Falah** |
| **Tautan Repositori Utama** | `https://github.com/napal123/AI-Generative.git` |
| **Tanggal Kunci Baseline (Bab 1)** | **14 Oktober 2026** *(Commit awal `e82960f`; logbook inisiasi `12 Oktober 2026`)* |
| **Tanggal Pengumpulan Akhir** | **06 Desember 2026** |

**PROGRAM STUDI SARJANA TERAPAN TEKNOLOGI GAME**  
**POLITEKNIK ELEKTRONIKA NEGERI SURABAYA**  
**2026**

---

## BAB 1. SPESIFIKASI RANCANGAN AWAL (BASELINE SPEC)

### 1.1 Konsep Inti & Genre
*The Last Train at 12* adalah game **2D Side-Scrolling Mystery Puzzle Adventure** dengan mekanik **Time-Loop** berdurasi satu jam waktu permainan (`11:00` hingga `12:00` malam) dan elemen **Stealth** (bersembunyi dari Kondektur saat pemadaman listrik).

* **Core Gameplay Loop:** Pemain berperan sebagai penumpang/detektif yang terbangun di dalam kereta malam misterius yang terus berulang kembali ke pukul `11:00` setiap kali jarum jam menyentuh `12:00`. Untuk memutus kutukan siklus waktu tersebut, pemain harus menjelajahi 4 area kereta (**Gerbong 1 / Kantin**, **Gerbong 2 / Penumpang**, **Ruang Mekanik**, dan **Gerbong 3 / Ruang Masinis**), mengamati rutinitas terjadwal para NPC, mengumpulkan petunjuk dan item kunci, menyelesaikan 3 mini-game berantai secara berurutan, lalu menyusup ke Ruang Masinis untuk memutus kabel jam anomali sebelum pukul `12:00`.
* **Tujuan Pemain:** Menyelamatkan masinis dan menembus batas waktu hingga pukul `00:01` dengan menyelesaikan rantai investigasi: membaca koran petunjuk dari **NPC 1 (Pelayan)** -> mengekstrak kode rute (`852`) -> membuka koper **NPC 2 (Ibu-ibu)** saat ia ke toilet pada rentang waktu kritis (`11:15–11:27`) untuk mengambil **Kunci Masinis** -> menerima **Senter Logam** dari **NPC 3 (Penumpang Berkacamata)** -> mengambil **Gunting** di Gerbong 1 -> memutus beban kabel panel listrik di Ruang Mekanik agar terjadi **Blackout** -> menghindari patroli **Kondektur** dengan bersembunyi dan mematikan senter saat diperlukan -> membuka Pintu Masinis di Gerbong 3.
* **Kondisi Menang (Win Condition):** Pemain berhasil mencapai Pintu Ruang Masinis di Gerbong 3 dalam keadaan membawa Kunci Masinis dan Kondektur sudah terpancing ke Ruang Mekanik, lalu menyelesaikan mini-game penguncian pintu hingga memicu *Ending Cutscene* 4 panel (kereta menembus kabut pada pukul `00:01`).
* **Kondisi Kalah / Reset Loop (Fail State):** Siklus otomatis ter-reset kembali ke pukul `11:00` apabila: (1) waktu permainan mencapai `12:00`, (2) pemain bertanya ke NPC 2 lebih dari 3 kali atau ketahuan belum menutup/membuka koper saat NPC 2 kembali dari toilet, (3) pemain memotong kabel listrik yang salah sebanyak `2` kali (korsleting fatal), atau (4) pemain tertangkap langsung oleh `Vision_Cone` patroli Kondektur.

### 1.2 Batasan Teknis
* **Game Engine & Versi:** `Unity 2022.3.62f2` (`2D Core`, C#, UGUI, TextMeshPro).
* **Target Platform:** `Windows Standalone (.exe)` dan `WebGL` (`1280x720`, `webGLDecompressionFallback: 1`, scene utama `Assets/Scenes/SampleScene.unity`).
* **Ruang Lingkup Aset AI:** AI generatif dan asisten pengodean dimanfaatkan untuk **arsitektur & implementasi kode C#** (`55` skrip runtime + Editor builder), **sintesis audio prosedural** (`SoundtrackGenerator.cs` untuk `BGM_Gameplay.wav`, `BGM_Cutscene.wav`, `SFX_Typewriter.wav`, serta efek suara prosedural di `AudioManager.cs`), serta **skrip ekstraksi/perakitan sprite animasi jalan dan UI menu** (`KarakterWalkAnimationSetup.cs`, `NPC2WalkAnimationSetup.cs`, sprite ekstrak di `Assets/Resources/UI/`). Ilustrasi latar gerbong, objek utama, panel cutscene, serta penyusunan tata letak scene dikerjakan dan dikurasi secara manual oleh mahasiswa.
* **Tautan Bukti Penguncian Baseline:** Commit GitHub pertama `e82960f` (`2026-10-14 23:06:42 +0700`, `Initial commit`) yang mengunci struktur proyek awal berdasarkan spesifikasi GDD (`gdd_detail_spesifikasi_mekanik.md`) dan catatan logbook tanggal `12 Oktober 2026` *(serta `[Diisi jika ada URL checkpoint LMS]`)*.

### 1.3 Daftar Fitur Target (MVP)

| ID Fitur | Nama Fitur | Prioritas (Must / Should) | Kriteria Selesai (Terukur) |
| :--- | :--- | :--- | :--- |
| **F1** | Sistem Pergerakan 2D, Kamera & Transisi 4 Gerbong | Must | Pemain bergerak horizontal responsif (`PlayerController2D`), kamera mengikuti dengan batas per gerbong (`CameraFollow2D`), pintu `CarriageDoor` memicu transisi fade (`ScreenFader`) antar 4 gerbong disertai latar malam bergerak (`MovingTrainBackground`). |
| **F2** | Siklus Waktu (11:00–12:00) & Reset Time-Loop | Must | Jam in-game (`TimerUI`) berjalan mulus dari `11:00` ke `12:00` (default `8` detik nyata per menit game, ditambah fitur percepat `[T]` `1x/4x/8x`). Saat gagal atau mencapai `12:00`, seluruh flag, task, posisi pemain, NPC, dan inventori ter-reset bersih. |
| **F3** | Rutinitas NPC Terjadwal & Dialog Interaktif | Must | `TrainNPC` berpindah kursi & meninggalkan koran, `NPC2Character`/`NPC2Manager` pergi ke toilet pukul `11:15–11:27` dan mengecek status koper saat kembali, serta `NPC3Passenger` memberikan Senter Logam setelah koper terbuka, seluruhnya berdialog melalui `NPCDialogueUI`. |
| **F4** | Rangkaian 3 Mini-Game Investigasi Berantai | Must | (1) `SuitcaseLockUI`: gembok 3-digit beranimasi `DialTumbler` dengan kombinasi `852`; (2) `WireCutMinigameUI`: deduksi memotong tepat `2` kabel pengurang beban voltase panel listrik menjadi `0V`; (3) `EngineLockMinigameUI`: pencarian lubang kunci ruang masinis menggunakan senter. |
| **F5** | Sistem Blackout, Senter `[F]`, AI Kondektur & Stealth | Must | Pemotongan kabel memicu blackout global (`TrainLightingManager`, alpha `0.92f`, tanpa menggelapkan HUD), memancing `ConductorAI` dari `GuardingPost` -> `WalkingToMechanic` -> `InspectingPanel` -> `Patrolling` dengan `Vision_Cone`, serta `StealthHideManager` menyediakan `HideSpot` (`[C]`/`[S]`). |
| **F6** | Buku Detektif, Inventori, Cutscene, Menu & Audio | Should | `DetectiveNotebookUI` menampilkan task berurutan & temuan item, `InventoryUI` menyimpan item kunci, `OpeningCutsceneUI` (3 panel), `GameEndingUI` (4 panel), `MainMenuUI` (Menu Utama, Jeda `[ESC]`, Panduan, Pengaturan Audio WebGL-safe), serta `AudioManager` memutar BGM/SFX. |

### 1.4 Prompt / Dokumen Konteks Awal
Instruksi awal pada sesi pertama (`T001` pada `12 Oktober 2026 08:32:36 WIB`) dimulai dari prototipe mekanik inti side-scrolling, kemudian diikuti dokumen spesifikasi mekanik terstruktur (`gdd_detail_spesifikasi_mekanik.md`) sebagai konteks acuan untuk pengembangan Fase 1–3:

> **Prompt Inisiasi (`T001`, 12/10/2026 08:32 WIB):**  
> `"buatkan script untuk 2d player controller side scrolling"`
>
> **Ringkasan Konteks Arsitektur GDD (`gdd_detail_spesifikasi_mekanik.md`):**  
> Game *2D Side-Scrolling Adventure / Time-Loop Mystery Puzzle* dengan 5 fase berurutan (Orientasi & Loop, Koper & Ibu-ibu pada jendela waktu `11:15–11:27`, Gunting & Pemadaman Listrik, Pengalihan Kondektur via `ConductorAI`, dan Pintu Masinis / Ending). Seluruh state global dipusatkan pada variabel publik `GameProgressionManager`: `currentTime`, `hasReadNPC1Note`, `isSuitcaseUnattended`, `isSuitcaseUnlocked`, `hasEngineKey`, `hasFlashlight`, `hasScissor`, `isPowerCut`, `isConductorLured`, dan `isEngineDoorUnlocked`.

*(Arsip lengkap 106 riwayat prompt fase awal terekam pada `prompt_history_log.md` dan `Logbook_Workshop_AI_The_Last_Train_At_12.docx` di repositori proyek.)*

---

## BAB 2. DESAIN DAN EKSEKUSI WORKFLOW AI

### 2.1 Arsitektur Workflow
Pengembangan dijalankan menggunakan alur kerja berulang (*iterative human-in-the-loop workflow*) dengan pemisahan peran antara **Manusia** (desain GDD, tata letak scene & aset visual, Playtest Unity Editor) dan **AI** (arsitektur kode C#, Editor builder, sintesis audio prosedural, inspeksi skrip/scene, dan verifikasi kompilasi Roslyn):

```text
+-------------------------------------------------------------------------+
| 1. IDEASI & BASELINE SPEC                                               |
|    [Manusia] Menyusun GDD 5 Fase, aturan Time-Loop 11:00-12:00 & Puzzle |
+------------------------------------+------------------------------------+
                                     v
+-------------------------------------------------------------------------+
| 2. ARSITEKTUR STATE & MODULARISASI                                      |
|    [Manusia + AI] Merancang Event Bus (GameProgressionManager) & UI     |
+------------------------------------+------------------------------------+
                                     v
+-------------------------------------------------------------------------+
| 3. GENERASI KODE & EDITOR TOOLS                                         |
|    [AI] Menulis 55 skrip C# Runtime & Editor (Minigame, AI, Audio, UI)  |
+------------------------------------+------------------------------------+
                                     v
+-------------------------------------------------------------------------+
| 4. PENYIAPAN ASET VISUAL & AUDIO                                        |
|    [Manusia] Ilustrasi utama, latar gerbong, panel cutscene, tata UI    |
|    [AI] Generator WAV prosedural (SoundtrackGenerator) & ekstrak animasi|
+------------------------------------+------------------------------------+
                                     v
+-------------------------------------------------------------------------+
| 5. INTEGRASI SCENE & UJI PLAY MODE (SAMPLE SCENE)                       |
|    [Manusia] Menghubungkan SerializeField di Unity Editor & Playtest    |
+------------------------------------+------------------------------------+
                                     v
+-------------------------------------------------------------------------+
| 6. VALIDASI KOMPILASI & DEBUGGING ITERATIF                              |
|    [AI] Uji csc.dll (Editor/Standalone/WebGL) & patch bug lintas-skrip  |
|    [Manusia] Verifikasi visual, kontras teks, & alur gameplay end-to-end|
+-------------------------------------------------------------------------+
```

### 2.2 Inventaris Model & Alat AI

| Tahap Workflow | Alat / Model & Versi | Input yang Diberikan | Output yang Dihasilkan |
| :--- | :--- | :--- | :--- |
| **Ideasi & Arsitektur Sistem** | Google Antigravity (Gemini AI Assistant) + Dokumen GDD `.md` | Konsep game time-loop 4 gerbong & jadwal rutinitas NPC | Rancangan arsitektur event/flag (`GameProgressionManager.cs`) & spesifikasi fase |
| **Implementasi Kode C# & Editor Tools** | Google Antigravity + Unity `2022.3.62f2` | Signature skrip existing, error log Unity Console, kebutuhan mekanik | `55` file C# (`Assets/Scripts/*.cs` & `Assets/Scripts/Editor/*.cs`) |
| **Ekstraksi Sprite UI & Animasi Jalan** | Skrip Python / `System.Drawing` + Unity Animator Setup Scripts | Sprite karakter statis, sprite Ibu-ibu, & mockup desain Main Menu | `KarakterWalkAnimationSetup.cs`, `NPC2WalkAnimationSetup.cs`, 5 aset tombol/panel UI (`Assets/Resources/UI/`) |
| **Pembuatan Audio (BGM & SFX)** | `SoundtrackGenerator.cs` (C# PCM WAV Synth) & `AudioManager.cs` | Kebutuhan suasana musik investigasi, cutscene fajar, ketikan & sirine | `BGM_Gameplay.wav`, `BGM_Cutscene.wav`, `SFX_Typewriter.wav` + SFX klik/error/sirine runtime |
| **Verifikasi Kompilasi & Dokumentasi** | Roslyn `csc.dll` (`Unity 2022.3.62f2`), `compile_check.py`, Node.js + Edge | Seluruh skrip C# untuk target `EDITOR`, `STANDALONE`, `UNITY_WEBGL` | Laporan status kompilasi (`0 error`), `Logbook`, laporan Markdown & PDF |

### 2.3 Strategi Prompting & Manajemen Konteks
* **Dekomposisi Tugas:** Fitur kompleks dipecah secara bertahap agar AI tidak mengalami halusinasi skrip raksasa sekaligus: dimulai dari *controller* dasar (`PlayerController2D`, `CameraFollow2D`), lalu timer (`TimerUI`), mekanik pindah gerbong (`TrainCarriage`, `CarriageDoor`, `ScreenFader`), diikuti NPC 1–3, masing-masing mini-game secara terpisah (`SuitcaseLockUI`, `WireCutMinigameUI`, `EngineLockMinigameUI`), lalu diikat dengan *Stealth*, *Audio*, *Cutscene*, dan *Main Menu*.
* **Manajemen Konteks Proyek:** Setiap prompt baru mengacu pada *single source of truth* berupa `GameProgressionManager.cs` dan dokumen `gdd_detail_spesifikasi_mekanik.md`. Saat terjadi bug pada UI atau Inspector, AI diarahkan membaca isi skrip terkait secara langsung sebelum melakukan penyuntingan agar tidak mematahkan referensi komponen Unity.
* **Validasi Output AI:** Sebelum dianggap selesai, setiap modifikasi skrip diverifikasi dengan dua lapisan: (1) uji kompilasi offline memakai Roslyn `csc.dll` bawaan `Unity 2022.3.62f2` (`compile_check.py`) untuk target `EDITOR`, `STANDALONE`, dan `UNITY_WEBGL`; serta (2) pengujian interaktif oleh mahasiswa langsung di Play Mode Unity Editor.

### 2.4 Log Iterasi Kritis

| ID Fitur | Masalah / Kegagalan Awal | Tindakan Perbaikan (Prompt / Manual) | Status Hasil | Ref. Bukti (Commit / Log) |
| :--- | :--- | :--- | :--- | :--- |
| **F1 / F3** | Error kompilasi `CS0117` (`NPCState.SittingSeatB`), `CS0103` (`standingSprite`), ukuran sprite duduk vs berdiri berbeda, serta NPC terlempar/tidak mengikuti koordinat gerbong saat pindah. | Refactor `enum NPCState`, memusatkan animasi duduk-berdiri-jalan dalam 1 sprite sheet & `Animator`, serta menyelaraskan koordinat parent gerbong. | **Berhasil** | `prompt_history_log.md` (`T012–T019`) & commit `21540ac` (`Pindah gerbong`) |
| **F3 / F6** | Pada pembaruan `PopupUIBuilder.cs`, UI pop-up interaksi rusak total dan ikon barang di `ItemPopupUI` maupun tray inventori gagal tampil (`T053–T056`). | Mengganti pendekatan *one-shot builder* menjadi komponen modular (`InteractableItem.cs`, `ItemPopupUIEditor.cs`) dan menginspeksi hierarki UI aktual di scene. | **Berhasil** | `prompt_history_log.md` (`T053–T056`) & commit `3840eb0` (`npc2`) |
| **F5 / F6** | Lapisan gelap `Blackout_Darkness_Overlay` ikut menggelapkan `GameEndingUI` (`T105`) serta elemen HUD saat lampu padam & patroli berlangsung (banner peringatan, jam, dan HUD stealth). | Memasang `Canvas_Blackout_Overlay` pada `sortingOrder = -50`, memanggil `RestoreNormalLighting()` saat ending/reset, serta memastikan HUD patroli & teks peringatan tetap di atas layer gelap dan fit terhadap kotak banner (`ScreenFader`). | **Berhasil** | `TrainLightingManager.cs`, `ScreenFader.cs`, `prompt_history_log.md` (`T105`) |
| **F2 / F3** | Saat waktu menyentuh `12:00` atau terjadi kegagalan loop, task notebook dan status NPC (`NPC3Passenger` pemberi senter) tidak ter-reset penuh sehingga progres antar-loop bocor (`T102`). | Mengikat seluruh manajer (`NPC2Manager`, `NPC3Passenger`, `DetectiveNotebookUI`, `StealthHideManager`, `TimerUI`) ke event `OnProgressionReset`, sekaligus menambah sistem percepat waktu `[T]` (`1x/4x/8x`) dengan auto-reset di `11:15` & blackout. | **Berhasil** | `TimerUI.cs`, `NPC3Passenger.cs`, `GameProgressionManager.cs`, `prompt_history_log.md` (`T102`) |
| **F4 / Build** | Kontras font di panel beraset (jam fast-forward & kartu menu/ending) kurang terbaca, ada teks ganda di penutup ending, dan aset menu belum aman untuk target `WebGL`. | Mengganti warna teks agar kontras (font hitam pada panel terang & jam fast-forward), menghapus teks penutup redundan di `GameEndingUI`, memindahkan sprite menu ke `Assets/Resources/UI/`, menambahkan guard `#if UNITY_WEBGL` di `MainMenuUI`, dan mengaktifkan `webGLDecompressionFallback: 1`. | **Berhasil (Kompilasi 0 Error; Uji Browser Pending)** | `MainMenuUI.cs`, `GameEndingUI.cs`, `ProjectSettings.asset`, log `compile_check.py` |

---

## BAB 3. EVALUASI KESESUAIAN: RENCANA AWAL VS. HASIL AKHIR

### 3.1 Matriks Ketercapaian Fitur

| ID Fitur | Status Akhir *(Sesuai / Parsial / Berubah / Gagal)* | Estimasi AI : Manual (%) | Alasan Deviasi / Bukti Verifikasi |
| :--- | :--- | :--- | :--- |
| **F1** | **Sesuai** | 75% : 25% | Pergerakan `PlayerController2D`, `CameraFollow2D`, pintu 4 gerbong, dan `MovingTrainBackground` bekerja sesuai rencana; penyesuaian manual pada batas gerak dan penempatan objek di `SampleScene.unity`. |
| **F2** | **Sesuai (Diperkaya)** | 80% : 20% | Siklus waktu `11:00–12:00` dan reset penuh berjalan bersih, ditambah fitur percepat waktu `[T]` (`1x/4x/8x`) agar pemain tidak jenuh menunggu rutinitas NPC. |
| **F3** | **Sesuai** | 75% : 25% | Seluruh jadwal `TrainNPC`, `NPC2Manager` (`11:15–11:27`), dan `NPC3Passenger` berjalan selaras dengan `TimerUI` beserta portrait dialog dan animasi jalan. |
| **F4** | **Berubah (Ditingkatkan)** | 75% : 25% | Mini-game 1 berkembang dari pemotongan 1 kabel statis menjadi puzzle deduksi voltase (`WireCutMinigameUI` potong `2` kabel menuju `0V`); koper memakai kombinasi `852` (`SuitcaseLockUI`); pintu masinis memakai `EngineLockMinigameUI`. |
| **F5** | **Sesuai (Diperkaya)** | 85% : 15% | Tidak hanya mematikan lampu dan memancing `ConductorAI` ke Ruang Mekanik, sistem ditambah fase `Patrolling` dengan `Vision_Cone`, HUD kewaspadaan, senter `[F]`, dan `HideSpot` (`[C]`/`[S]`). |
| **F6** | **Sesuai (Diperkaya)** | 70% : 30% | Selain Notebook 4-slot, Cutscene 3 & 4 panel, dan Audio (`SoundtrackGenerator` + `AudioManager`), ditambahkan `MainMenuUI` (Menu Utama, Pause `[ESC]`, Panduan, Settings Audio) siap WebGL. |

### 3.2 Analisis Kualitas Prototipe
* **Fungsionalitas & Playability:** Seluruh *core gameplay loop* dapat dimainkan secara utuh dari *Main Menu* -> *Opening Cutscene* 3 panel -> investigasi di 4 gerbong -> penyelesaian 3 mini-game + fase *Stealth* -> hingga *Ending Cutscene* 4 panel dan opsi *Main Lagi* / *Eksplorasi*.
* **Stabilitas & Daftar Bug Tersisa:**
  1. Verifikasi kompilasi menggunakan Roslyn `csc.dll` dari `Unity 2022.3.62f2` untuk target `EDITOR`, `STANDALONE`, dan `UNITY_WEBGL` menghasilkan **0 error**, namun menyisakan **3 warning `CS0414`** (variabel dideklarasikan dan diberi nilai awal tetapi belum dibaca: `TrainLightingManager.blackoutFlickerDuration`, `TrainNPC.enableDialogue`, dan `DetectiveNotebookUI.knownNeedsBlackout`).
  2. Build biner akhir **WebGL** dan uji jalan langsung di browser modern masih menunggu proses *Build and Run* dari Unity Editor oleh mahasiswa (verifikasi otomatis yang dijalankan mencakup kompilasi C#, ketersediaan `Assets/Resources/UI/`, dan setting `ProjectSettings.asset`).
  3. Diperlukan satu kali *playtest* penuh pasca-polishing terakhir di `SampleScene.unity` guna memastikan seluruh referensi `SerializeField` pada prefab/scene serta tata letak UI tetap presisi di berbagai rasio layar.
* **Koherensi Kode & Aset:** Arsitektur kode konsisten memakai pola *Singleton + C# Event* (`GameProgressionManager.Instance`), pemisahan folder `Assets/Scripts/` dan `Assets/Scripts/Editor/` yang rapi (`55` file), serta keseragaman palet warna noir-emas, tipografi *Poppins*, dan audio internal.

### 3.3 Verdict Efektivitas Workflow
Secara objektif, workflow *AI-assisted development* yang dirancang **terbukti mempercepat pembuatan prototipe secara signifikan** dibandingkan pengerjaan manual penuh, karena berhasil membangun `55` skrip C#, tool perakitan scene/animasi Editor, synthesizer audio `.wav` (`SoundtrackGenerator.cs`), hingga UI multi-sistem hanya dalam beberapa hari kerja intensif. Namun, peningkatan kecepatan pada tahap penulisan kode tersebut memindahkan beban kerja ke tahap **integrasi scene dan debugging state lintas-skrip**, sebagaimana tercermin pada kasus hilangnya ikon popup (`T053–T056`), kebocoran overlay gelap blackout (`T105`), dan reset loop jam 12:00 yang tidak tuntas di awal (`T102`).

---

## BAB 4. IDENTIFIKASI KENDALA DAN AKAR MASALAH

### 4.1 Kendala Teknis & Model
* **Halusinasi / Ketidakcocokan API & Simbol:** Beberapa iterasi memicu error kompilasi seperti `CS0117` (`TrainNPC.NPCState.SittingSeatB`), `CS0103` (`standingSprite`), `CS1061` (`AnimatorState.position` di `KarakterWalkAnimationSetup.cs`, `GameEndingUI.BuildUIAutomatically`), serta `CS0104` (ambiguitas `Object` di `SoundtrackGenerator.cs`). **Akar Masalah:** AI menghasilkan pemanggilan method atau member C# berdasarkan asumsi sebelum membaca definisi kelas target dan namespace `using` di proyek.
* **Keterbatasan Konteks Lintas-Sesi:** Pada sesi dengan riwayat panjang (`106` turn pada fase awal), model cenderung melupakan efek samping antar-skrip—seperti `Canvas` blackout menimpa *Ending Cutscene* atau flag `NPC3Passenger` tidak ter-reset saat siklus kembali ke `11:00`. **Akar Masalah:** Perubahan pada satu manajer tidak otomatis diperiksa dampaknya terhadap seluruh subscriber event dan hierarchy `SampleScene.unity`.

### 4.2 Kendala Integrasi
* **Konflik Arsitektur Builder Otomatis vs. Scene Hierarchy:** Penggunaan skrip Editor builder yang mencoba menyusun ulang objek UI di scene secara agresif sempat merusak hirarki manual yang sudah ditata mahasiswa (`T053`, ikon item popup & tray inventori hilang). **Akar Masalah:** Ketidakcocokan antara struktur anak GameObject yang diharapkan kode dengan struktur yang sudah disimpan di `.unity` scene.
* **Kesiapan Pipeline Aset WebGL:** Aset menu awal yang berada di `Assets/Aset/UI/` tidak otomatis dimuat secara dinamis ketika game dibangun untuk platform WebGL bila tidak disalin ke `Assets/Resources/UI/` (`Resources.Load`) dan disinkronkan dengan `webGLDecompressionFallback`.

### 4.3 Kendala Pengguna (Human-in-the-loop)
* **Over-reliance pada Nilai Inspector & Spesifikasi Prompt Bertahap:** Pada `T077`, pengguna mengubah nilai waktu pada kode namun saat Play Mode nilainya tetap seperti sebelumnya karena Unity Inspector menyimpan nilai *override* yang sudah ter-serialisasi di scene. Selain itu, penambahan fitur cepat sebelum pengujian regresi *loop reset* membuat beberapa state sisa baru terdeteksi di tahap akhir.

---

## BAB 5. RENCANA PERBAIKAN (WORKFLOW IMPROVEMENT)

### 5.1 Revisi Alur Kerja
* **Pemisahan Kontrak Arsitektur & Penambahan Gerbang Regresi:** Pada proyek berikutnya, diagram alur kerja pada Bab 2.1 akan ditambahkan satu fase wajib sebelum dan sesudah penulisan kode UI: **(1) Fase Kontrak Data/Event** (mengunci nama event, enum, dan `sortingOrder` antar-Canvas sejak awal), serta **(2) Gerbang Pengujian Regresi Reset & Kompilasi** setiap kali satu fitur selesai sebelum berpindah ke fitur berikutnya.

### 5.2 Aturan Main (Guardrails) Baru
* **Standar Eksekusi & Version Control:**
  1. Wajib melakukan `git commit` per **1 fitur lulus uji** (tidak menumpuk ratusan file dalam satu commit besar seperti `e82960f`/`c18af95`).
  2. Wajib menjalankan skrip pemeriksaan kompilasi offline (`compile_check.py`) untuk seluruh target (`EDITOR`, `STANDALONE`, `UNITY_WEBGL`) setiap selesai menyunting C#.
  3. Melarang skrip builder Editor menimpa hierarki GameObject yang sudah dikustomisasi manual oleh desainer; gunakan pola inspeksi read-only terlebih dahulu.
* **Template Prompt / Konteks Baku:** Setiap awal sesi dengan AI wajib menyertakan: versi engine (`Unity 2022.3.62f2`), daftar signature event publik di `GameProgressionManager`, konvensi `sortingOrder` seluruh `Canvas`, serta target platform build (`Win64` + `WebGL`).

### 5.3 Batasan Penggunaan AI di Masa Depan
* **Bagian yang Sebaiknya Dikerjakan Manual:**
  1. **Anchoring UI, Posisi Collider & Waypoint Scene (`SampleScene.unity`):** Penyesuaian visual *pixel-accurate* dan batas ruangan jauh lebih cepat serta aman dilakukan langsung lewat Scene View Unity Editor.
  2. **Balancing Timing Gameplay:** Nilai kecepatan jalan, durasi jendela toilet NPC, dan tingkat kontras akhir sebaiknya di-tuning langsung saat Playtest manual oleh human designer.
  3. **Eksekusi Build Final & Playtest Browser:** Kompilasi Player Unity (`WebGL` / `.exe`) dan verifikasi performa langsung di target device wajib dilakukan manusia sebelum pengumpulan.

---

## LAMPIRAN: INDEKS BUKTI (AUDIT TRAIL)

| Artefak Wajib | Tautan Aktif (URL / Path) | Keterangan Verifikasi |
| :--- | :--- | :--- |
| **1. Bukti Penguncian Baseline** | `https://github.com/napal123/AI-Generative/commit/e82960f` *(serta `gdd_detail_spesifikasi_mekanik.md` / `[URL LMS jika ada]`)* | Timestamp commit: `14/10/2026 23:06 WIB` (pencatatan logbook dimulai `12/10/2026`) |
| **2. Repositori Kode (Git)** | `https://github.com/napal123/AI-Generative.git` | Status akses: `[Sesuaikan: Publik / Dosen diundang]` · Jumlah commit di Git log: `4` (`e82960f`, `21540ac`, `3840eb0`, `c18af95`) + pembaruan polishing lokal siap di-push |
| **3. Arsip Transkrip Prompt** | `Logbook_Workshop_AI_The_Last_Train_At_12.docx` & `prompt_history_log.md` *(`[Unggah ke folder /docs/prompts/ di GitHub atau Google Drive & tempel URL]`)* | Format: `.docx` & `.md` · Mencakup `90` entri logbook (`P1–P90`) & `106` turn forensik (`T001–T106`), meliputi fitur `F1, F2, F3, F4, F5, F6` |
| **4. Video Demonstrasi** | `[Diisi Mahasiswa: URL YouTube Unlisted / Google Drive]` | Durasi: `[01:XX]` (Maks. 2 menit) · Continuous capture: `[Ya]` |
| **5. Build Game Playable** | `[Diisi Mahasiswa: URL Google Drive / itch.io]` | Platform: `WebGL (1280x720) / Win64 (.exe)` |
