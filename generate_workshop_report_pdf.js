const { execFileSync } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { pathToFileURL } = require('url');

const edgePath = 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe';
const htmlPath = path.resolve('Laporan_Proyek_Workshop_AI_The_Last_Train_At_12.html');
const pdfPath = path.resolve('Laporan_Proyek_Workshop_AI_The_Last_Train_At_12.pdf');
const keyVisualPath = pathToFileURL(path.resolve('Assets/Resources/UI/UI_MainMenu_Backdrop.jpg')).href;

const htmlContent = `<!DOCTYPE html>
<html lang="id">
<head>
  <meta charset="UTF-8">
  <title>Laporan Proyek Workshop AI — The Last Train at 12</title>
  <style>
    @page {
      size: A4;
      margin: 18mm 16mm 18mm 16mm;
    }

    * {
      box-sizing: border-box;
      -webkit-print-color-adjust: exact;
      print-color-adjust: exact;
    }

    body {
      font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, Helvetica, Arial, sans-serif;
      color: #1e293b;
      line-height: 1.52;
      font-size: 9.8pt;
      margin: 0;
      padding: 0;
      background: #ffffff;
    }

    .cover-page {
      border: 1.5px solid #cbd5e1;
      border-radius: 10px;
      padding: 24px 26px;
      background: linear-gradient(180deg, #f8fafc 0%, #ffffff 35%);
      margin-bottom: 18px;
    }

    .cover-top {
      background: linear-gradient(135deg, #0f172a 0%, #1e1b4b 65%, #31104b 100%);
      color: #ffffff;
      padding: 20px 24px;
      border-radius: 8px;
      border-left: 6px solid #f59e0b;
      margin-bottom: 18px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 16px;
    }

    .cover-top-text {
      flex: 1;
    }

    .badge-course {
      display: inline-block;
      background: rgba(245, 158, 11, 0.22);
      border: 1px solid #f59e0b;
      color: #fbbf24;
      font-size: 7.5pt;
      font-weight: 700;
      letter-spacing: 1px;
      text-transform: uppercase;
      padding: 3px 9px;
      border-radius: 999px;
      margin-bottom: 8px;
    }

    .cover-top h1 {
      margin: 0 0 4px 0;
      font-size: 20pt;
      font-weight: 800;
      color: #ffffff;
    }

    .cover-top .subtitle {
      margin: 0;
      font-size: 9.5pt;
      color: #e2e8f0;
    }

    .key-visual {
      width: 118px;
      height: 118px;
      object-fit: cover;
      border-radius: 8px;
      border: 2px solid #f59e0b;
      flex-shrink: 0;
    }

    .inst-footer {
      text-align: center;
      font-weight: 700;
      font-size: 9.5pt;
      color: #0f172a;
      margin-top: 14px;
      padding-top: 10px;
      border-top: 2px solid #0f172a;
      letter-spacing: 0.4px;
    }

    h2 {
      font-size: 13pt;
      font-weight: 800;
      color: #0f172a;
      border-bottom: 2px solid #f59e0b;
      padding-bottom: 4px;
      margin: 18px 0 10px 0;
      text-transform: uppercase;
      letter-spacing: 0.3px;
    }

    h3 {
      font-size: 10.5pt;
      font-weight: 700;
      color: #1e293b;
      margin: 12px 0 5px 0;
    }

    p {
      margin: 0 0 8px 0;
      text-align: justify;
    }

    ul, ol {
      margin: 4px 0 10px 18px;
      padding: 0;
    }

    li {
      margin-bottom: 4px;
    }

    table {
      width: 100%;
      border-collapse: collapse;
      margin: 8px 0 14px 0;
      font-size: 8.6pt;
    }

    th, td {
      border: 1px solid #cbd5e1;
      padding: 6px 8px;
      text-align: left;
      vertical-align: top;
    }

    th {
      background: #0f172a;
      color: #ffffff;
      font-weight: 700;
      font-size: 8pt;
      letter-spacing: 0.3px;
    }

    tr:nth-child(even) td {
      background: #f8fafc;
    }

    .meta-table th {
      width: 34%;
      background: #f1f5f9;
      color: #0f172a;
    }

    code {
      font-family: Consolas, 'Courier New', monospace;
      background: #f1f5f9;
      color: #991b1b;
      padding: 1px 4px;
      border-radius: 3px;
      font-size: 8.4pt;
    }

    .quote-box {
      background: #f8fafc;
      border-left: 4px solid #3b82f6;
      padding: 9px 12px;
      border-radius: 4px;
      margin: 8px 0 12px 0;
      font-size: 9pt;
    }

    .todo-pill {
      display: inline-block;
      background: #fef3c7;
      color: #92400e;
      border: 1px solid #f59e0b;
      padding: 1px 6px;
      border-radius: 4px;
      font-weight: 600;
      font-size: 8.4pt;
    }

    .pill-ok {
      display: inline-block;
      background: #dcfce7;
      color: #166534;
      border: 1px solid #86efac;
      padding: 1px 6px;
      border-radius: 999px;
      font-weight: 700;
      font-size: 7.8pt;
    }

    .pill-warn {
      display: inline-block;
      background: #fef9c3;
      color: #854d0e;
      border: 1px solid #fde047;
      padding: 1px 6px;
      border-radius: 999px;
      font-weight: 700;
      font-size: 7.8pt;
    }

    .diagram-card {
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      padding: 10px;
      background: #f8fafc;
      margin: 8px 0 14px 0;
      text-align: center;
    }

    .page-break {
      page-break-before: always;
      break-before: page;
    }
  </style>
</head>
<body>

  <!-- SAMPUL & IDENTITAS -->
  <div class="cover-page">
    <div style="text-align:center; margin-bottom:14px;">
      <div style="font-size:11.5pt; font-weight:800; color:#0f172a; letter-spacing:0.6px;">LAPORAN PROYEK MATA KULIAH WORKSHOP</div>
      <div style="font-size:10pt; font-weight:700; color:#475569;">WORKSHOP KECERDASAN BUATAN GENERATIF UNTUK GAME</div>
    </div>

    <div class="cover-top">
      <div class="cover-top-text">
        <span class="badge-course">Prototipe Game • PENS 2026</span>
        <h1>The Last Train at 12</h1>
        <p class="subtitle"><strong>Genre:</strong> 2D Side-Scrolling Mystery Puzzle Adventure (Time-Loop &amp; Stealth)<br>
        <strong>Engine:</strong> Unity 2022.3.62f2 (C#, UGUI, TextMeshPro)</p>
      </div>
      <img class="key-visual" src="${keyVisualPath}" alt="Key Visual The Last Train at 12" />
    </div>

    <table class="meta-table">
      <tr>
        <th>Nama Mahasiswa / Kelompok</th>
        <td><strong>Keyvalle Kirana Tirta — 5223600035</strong></td>
      </tr>
      <tr>
        <th>Kelas / Semester</th>
        <td><span class="todo-pill">[Diisi Mahasiswa: Kelas — mis. 4 D4 Teknologi Game / Semester 7]</span></td>
      </tr>
      <tr>
        <th>Dosen Pengampu</th>
        <td><strong>Muhammad Fajrul Falah</strong></td>
      </tr>
      <tr>
        <th>Tautan Repositori Utama</th>
        <td><code>https://github.com/napal123/AI-Generative.git</code></td>
      </tr>
      <tr>
        <th>Tanggal Kunci Baseline (Bab 1)</th>
        <td><strong>14 Oktober 2026</strong> (Commit awal <code>e82960f</code>; catatan logbook <code>12 Oktober 2026</code>)</td>
      </tr>
      <tr>
        <th>Tanggal Pengumpulan Akhir</th>
        <td><strong>30 November 2026</strong></td>
      </tr>
    </table>

    <div class="inst-footer">
      PROGRAM STUDI SARJANA TERAPAN TEKNOLOGI GAME<br>
      POLITEKNIK ELEKTRONIKA NEGERI SURABAYA • 2026
    </div>
  </div>

  <!-- BAB 1 -->
  <h2>BAB 1. SPESIFIKASI RANCANGAN AWAL (BASELINE SPEC)</h2>

  <h3>1.1 Konsep Inti &amp; Genre</h3>
  <p>
    <strong>The Last Train at 12</strong> adalah game <strong>2D Side-Scrolling Mystery Puzzle Adventure</strong> yang memadukan mekanik <strong>Time-Loop</strong> (siklus waktu pukul <code>11:00</code> hingga <code>12:00</code> malam) dan elemen <strong>Stealth</strong>.
  </p>
  <ul>
    <li><strong>Core Gameplay Loop:</strong> Pemain terbangun di kereta malam misterius yang selalu memutar ulang waktu kembali ke pukul <code>11:00</code> saat jarum jam menyentuh <code>12:00</code>. Pemain menjelajahi 4 gerbong (<em>Gerbong 1 / Kantin</em>, <em>Gerbong 2 / Penumpang</em>, <em>Ruang Mekanik</em>, dan <em>Gerbong 3 / Ruang Masinis</em>), mengamati rutinitas terjadwal NPC, mengumpulkan petunjuk &amp; item kunci, memecahkan 3 mini-game berantai, lalu menyusup ke Ruang Masinis sebelum pukul <code>12:00</code>.</li>
    <li><strong>Tujuan Pemain:</strong> Memutus siklus waktu hingga mencapai pukul <code>00:01</code> lewat rantai progresi: membaca koran dari <strong>NPC 1</strong> -> mencari kode rute (<code>852</code>) -> membuka koper <strong>NPC 2</strong> pada jendela ke toilet (<code>11:15–11:27</code>) untuk meraih <strong>Kunci Masinis</strong> -> memperoleh <strong>Senter Logam</strong> dari <strong>NPC 3</strong> -> mengambil <strong>Gunting</strong> -> memotong panel listrik agar terjadi <strong>Blackout</strong> -> bersembunyi dari patroli <strong>Kondektur</strong> -> membuka Pintu Masinis.</li>
    <li><strong>Kondisi Menang &amp; Kalah:</strong> Menang jika pintu Ruang Masinis dibuka saat membawa kunci &amp; kondektur terpancing hingga memicu <em>Ending Cutscene</em> 4 panel. Siklus gagal/reset ke <code>11:00</code> jika jam mencapai <code>12:00</code>, NPC 2 memergoki koper / ditanya &gt; 3 kali, salah potong kabel listrik 2 kali, atau tertangkap <code>Vision_Cone</code> Kondektur.</li>
  </ul>

  <h3>1.2 Batasan Teknis</h3>
  <ul>
    <li><strong>Game Engine &amp; Versi:</strong> <code>Unity 2022.3.62f2</code> (C#, Unity 2D, UGUI, TextMeshPro).</li>
    <li><strong>Target Platform:</strong> <code>Windows Standalone (.exe)</code> &amp; <code>WebGL</code> (<code>1280x720</code>, <code>webGLDecompressionFallback: 1</code>, scene utama <code>Assets/Scenes/SampleScene.unity</code>).</li>
    <li><strong>Ruang Lingkup Aset AI:</strong> AI digunakan untuk <strong>kode &amp; arsitektur sistem C#</strong> (<code>55</code> skrip runtime &amp; Editor), <strong>generator audio prosedural</strong> (<code>SoundtrackGenerator.cs</code> -> <code>BGM_Gameplay.wav</code>, <code>BGM_Cutscene.wav</code>, <code>SFX_Typewriter.wav</code> + SFX sintetis runtime di <code>AudioManager.cs</code>), serta <strong>ekstraksi/perakitan sprite animasi &amp; tombol UI menu</strong>. Aset ilustrasi utama, latar gerbong, panel cutscene, serta penataan scene dikerjakan manual oleh mahasiswa.</li>
    <li><strong>Tautan Bukti Penguncian Baseline:</strong> Commit awal <code>e82960f</code> (<code>14 Oktober 2026 23:06:42 +0700</code>) berbasis GDD <code>gdd_detail_spesifikasi_mekanik.md</code> &amp; logbook <code>12 Oktober 2026</code> <span class="todo-pill">[+ URL LMS jika ada]</span>.</li>
  </ul>

  <h3>1.3 Daftar Fitur Target (MVP)</h3>
  <table>
    <thead>
      <tr>
        <th style="width:9%;">ID</th>
        <th style="width:27%;">Nama Fitur</th>
        <th style="width:12%;">Prioritas</th>
        <th>Kriteria Selesai (Terukur)</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>F1</strong></td>
        <td>Pergerakan 2D, Kamera &amp; Transisi 4 Gerbong</td>
        <td>Must</td>
        <td>Pemain bergerak mulus (<code>PlayerController2D</code>), kamera terkunci pada batas gerbong (<code>CameraFollow2D</code>), transisi pintu antar 4 gerbong via <code>ScreenFader</code> + latar bergerak <code>MovingTrainBackground</code>.</td>
      </tr>
      <tr>
        <td><strong>F2</strong></td>
        <td>Siklus Waktu 11:00–12:00 &amp; Reset Time-Loop</td>
        <td>Must</td>
        <td><code>TimerUI</code> berjalan <code>11:00</code> ke <code>12:00</code> (default <code>8</code> dtk/menit + percepat <code>[T]</code> <code>1x/4x/8x</code>); saat gagal atau pukul <code>12:00</code> seluruh progres, posisi, NPC, task, dan inventori kembali bersih ke kondisi awal.</td>
      </tr>
      <tr>
        <td><strong>F3</strong></td>
        <td>Rutinitas NPC Terjadwal &amp; Dialog Interaktif</td>
        <td>Must</td>
        <td><code>TrainNPC</code> pindah kursi &amp; tinggalkan koran, <code>NPC2Manager</code> ke toilet <code>11:15–11:27</code> &amp; cek koper saat kembali, <code>NPC3Passenger</code> memberi Senter Logam, terhubung ke <code>NPCDialogueUI</code>.</td>
      </tr>
      <tr>
        <td><strong>F4</strong></td>
        <td>Rangkaian 3 Mini-Game Investigasi Berantai</td>
        <td>Must</td>
        <td><code>SuitcaseLockUI</code> gembok 3-digit (<code>852</code>), <code>WireCutMinigameUI</code> deduksi potong tepat <code>2</code> kabel pengurang voltase ke <code>0V</code>, dan <code>EngineLockMinigameUI</code> pencarian lubang kunci pintu masinis.</td>
      </tr>
      <tr>
        <td><strong>F5</strong></td>
        <td>Blackout, Senter <code>[F]</code>, AI Kondektur &amp; Stealth</td>
        <td>Must</td>
        <td>Pemotongan kabel memicu blackout global (<code>TrainLightingManager</code>, tanpa menggelapkan HUD), memancing <code>ConductorAI</code> ke Ruang Mekanik lalu berpatroli dengan <code>Vision_Cone</code>, serta <code>HideSpot</code> (<code>[C]/[S]</code>).</td>
      </tr>
      <tr>
        <td><strong>F6</strong></td>
        <td>Notebook, Inventori, Cutscene, Menu &amp; Audio</td>
        <td>Should</td>
        <td><code>DetectiveNotebookUI</code>, <code>InventoryUI</code>, <code>OpeningCutsceneUI</code> (3 panel), <code>GameEndingUI</code> (4 panel), <code>MainMenuUI</code> (Menu/Pause/Panduan/Audio siap WebGL), serta <code>AudioManager</code>.</td>
      </tr>
    </tbody>
  </table>

  <h3>1.4 Prompt / Dokumen Konteks Awal</h3>
  <div class="quote-box">
    <strong>Salinan Prompt Awal (<code>T001</code>, 12 Oktober 2026 08:32:36 WIB):</strong><br>
    <code>"buatkan script untuk 2d player controller side scrolling"</code><br><br>
    <strong>Ringkasan Dokumen Konteks GDD (<code>gdd_detail_spesifikasi_mekanik.md</code>):</strong><br>
    Spesifikasi 5 fase berurutan untuk game <em>2D Side-Scrolling Adventure / Time-Loop Mystery Puzzle</em> dengan state terpusat di <code>GameProgressionManager</code>: <code>currentTime</code>, <code>hasReadNPC1Note</code>, <code>isSuitcaseUnattended</code>, <code>isSuitcaseUnlocked</code>, <code>hasEngineKey</code>, <code>hasFlashlight</code>, <code>hasScissor</code>, <code>isPowerCut</code>, <code>isConductorLured</code>, dan <code>isEngineDoorUnlocked</code>. *(Arsip lengkap tersedia pada <code>Logbook_Workshop_AI_The_Last_Train_At_12.docx</code> &amp; <code>prompt_history_log.md</code>).*
  </div>

  <div class="page-break"></div>

  <!-- BAB 2 -->
  <h2>BAB 2. DESAIN DAN EKSEKUSI WORKFLOW AI</h2>

  <h3>2.1 Arsitektur Workflow (Human-in-the-Loop Pipeline)</h3>
  <div class="diagram-card">
    <svg viewBox="0 0 760 190" width="100%" height="175" xmlns="http://www.w3.org/2000/svg">
      <defs>
        <marker id="arrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse">
          <path d="M 0 1 L 10 5 L 0 9 z" fill="#475569"/>
        </marker>
      </defs>
      <!-- Legend -->
      <rect x="14" y="6" width="14" height="14" rx="3" fill="#dbeafe" stroke="#2563eb"/>
      <text x="34" y="17" font-size="10" font-family="Segoe UI" fill="#1e293b">Peran Manusia</text>
      <rect x="135" y="6" width="14" height="14" rx="3" fill="#fef3c7" stroke="#d97706"/>
      <text x="155" y="17" font-size="10" font-family="Segoe UI" fill="#1e293b">Peran AI</text>
      <rect x="235" y="6" width="14" height="14" rx="3" fill="#dcfce7" stroke="#16a34a"/>
      <text x="255" y="17" font-size="10" font-family="Segoe UI" fill="#1e293b">Kolaborasi Manusia + AI</text>

      <!-- Step 1 -->
      <rect x="14" y="34" width="110" height="62" rx="8" fill="#dbeafe" stroke="#2563eb" stroke-width="1.5"/>
      <text x="69" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#1e3a8a">1. Ideasi &amp; GDD</text>
      <text x="69" y="70" text-anchor="middle" font-size="9" fill="#1e40af">[Manusia]</text>
      <text x="69" y="83" text-anchor="middle" font-size="8.5" fill="#334155">5 Fase, Time-Loop</text>
      <line x1="124" y1="65" x2="142" y2="65" stroke="#475569" stroke-width="1.5" marker-end="url(#arrow)"/>

      <!-- Step 2 -->
      <rect x="144" y="34" width="112" height="62" rx="8" fill="#dcfce7" stroke="#16a34a" stroke-width="1.5"/>
      <text x="200" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#14532d">2. Arsitektur</text>
      <text x="200" y="70" text-anchor="middle" font-size="9" fill="#166534">[Manusia + AI]</text>
      <text x="200" y="83" text-anchor="middle" font-size="8.5" fill="#334155">Flag &amp; Event Bus</text>
      <line x1="256" y1="65" x2="274" y2="65" stroke="#475569" stroke-width="1.5" marker-end="url(#arrow)"/>

      <!-- Step 3 -->
      <rect x="276" y="34" width="114" height="62" rx="8" fill="#fef3c7" stroke="#d97706" stroke-width="1.5"/>
      <text x="333" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#78350f">3. Kode C#</text>
      <text x="333" y="70" text-anchor="middle" font-size="9" fill="#92400e">[AI]</text>
      <text x="333" y="83" text-anchor="middle" font-size="8.5" fill="#334155">55 Skrip &amp; Tools</text>
      <line x1="390" y1="65" x2="408" y2="65" stroke="#475569" stroke-width="1.5" marker-end="url(#arrow)"/>

      <!-- Step 4 -->
      <rect x="410" y="34" width="114" height="62" rx="8" fill="#dcfce7" stroke="#16a34a" stroke-width="1.5"/>
      <text x="467" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#14532d">4. Aset &amp; Audio</text>
      <text x="467" y="70" text-anchor="middle" font-size="9" fill="#166534">[Manusia + AI]</text>
      <text x="467" y="83" text-anchor="middle" font-size="8.5" fill="#334155">Sprite, UI, WAV</text>
      <line x1="524" y1="65" x2="542" y2="65" stroke="#475569" stroke-width="1.5" marker-end="url(#arrow)"/>

      <!-- Step 5 -->
      <rect x="544" y="34" width="100" height="62" rx="8" fill="#dbeafe" stroke="#2563eb" stroke-width="1.5"/>
      <text x="594" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#1e3a8a">5. Integrasi</text>
      <text x="594" y="70" text-anchor="middle" font-size="9" fill="#1e40af">[Manusia]</text>
      <text x="594" y="83" text-anchor="middle" font-size="8.5" fill="#334155">Scene &amp; Playtest</text>
      <line x1="644" y1="65" x2="660" y2="65" stroke="#475569" stroke-width="1.5" marker-end="url(#arrow)"/>

      <!-- Step 6 -->
      <rect x="662" y="34" width="84" height="62" rx="8" fill="#dcfce7" stroke="#16a34a" stroke-width="1.5"/>
      <text x="704" y="54" text-anchor="middle" font-size="10.5" font-weight="bold" fill="#14532d">6. Debug</text>
      <text x="704" y="70" text-anchor="middle" font-size="9" fill="#166534">[Mns + AI]</text>
      <text x="704" y="83" text-anchor="middle" font-size="8.5" fill="#334155">csc.dll &amp; Fix</text>

      <!-- Feedback Loop -->
      <path d="M 704 96 L 704 132 L 333 132 L 333 102" fill="none" stroke="#dc2626" stroke-width="1.5" stroke-dasharray="4 3" marker-end="url(#arrow)"/>
      <rect x="430" y="119" width="215" height="22" rx="4" fill="#fee2e2" stroke="#ef4444"/>
      <text x="537" y="134" text-anchor="middle" font-size="9" font-weight="600" fill="#991b1b">Iterasi Bug Loop Reset, Overlay &amp; WebGL</text>

      <rect x="14" y="152" width="732" height="28" rx="6" fill="#f1f5f9" stroke="#cbd5e1"/>
      <text x="380" y="170" text-anchor="middle" font-size="9.5" font-weight="600" fill="#0f172a">Target Release: Windows Standalone (.exe) &amp; WebGL 1280x720 (Kompilasi Roslyn C# 0 Error)</text>
    </svg>
  </div>

  <h3>2.2 Inventaris Model &amp; Alat AI</h3>
  <table>
    <thead>
      <tr>
        <th style="width:20%;">Tahap Workflow</th>
        <th style="width:25%;">Alat / Model &amp; Versi</th>
        <th style="width:27%;">Input yang Diberikan</th>
        <th style="width:28%;">Output yang Dihasilkan</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td>Ideasi &amp; Arsitektur</td>
        <td>Google Antigravity (Gemini AI Assistant)</td>
        <td>GDD 5 fase, sistem jadwal NPC &amp; loop waktu <code>11:00–12:00</code></td>
        <td>Skema state &amp; event bus di <code>GameProgressionManager.cs</code></td>
      </tr>
      <tr>
        <td>Implementasi Kode C#</td>
        <td>Google Antigravity + Unity <code>2022.3.62f2</code></td>
        <td>Kontrak skrip, error Unity Console, spesifikasi puzzle</td>
        <td><code>55</code> skrip C# runtime &amp; Editor (<code>Assets/Scripts/</code>)</td>
      </tr>
      <tr>
        <td>Aset UI &amp; Animasi Sprite</td>
        <td>Python / <code>System.Drawing</code> + Unity Animator Builder</td>
        <td>Mockup Main Menu, sprite karakter statis &amp; NPC 2</td>
        <td>5 sprite UI di <code>Assets/Resources/UI/</code> + klip animasi jalan</td>
      </tr>
      <tr>
        <td>Audio &amp; Soundscape</td>
        <td><code>SoundtrackGenerator.cs</code> + <code>AudioManager.cs</code></td>
        <td>Mood misteri kereta, adegan fajar, efek mesin tik</td>
        <td><code>BGM_Gameplay.wav</code>, <code>BGM_Cutscene.wav</code>, <code>SFX_Typewriter.wav</code></td>
      </tr>
      <tr>
        <td>Verifikasi &amp; Pelaporan</td>
        <td>Roslyn <code>csc.dll</code> (<code>compile_check.py</code>), Node.js &amp; Edge</td>
        <td>Seluruh skrip C# untuk Editor, Standalone, WebGL</td>
        <td>Hasil kompilasi <code>0 error</code>, <code>Logbook</code>, Laporan MD &amp; PDF</td>
      </tr>
    </tbody>
  </table>

  <h3>2.3 Strategi Prompting &amp; Manajemen Konteks</h3>
  <ul>
    <li><strong>Dekomposisi Tugas:</strong> Pembangunan dipecah bertahap per modul kecil—mulai dari <code>PlayerController2D</code>, kamera, timer, pintu gerbong, rutinitas tiap NPC, masing-masing mini-game secara terpisah, hingga integrasi <em>Stealth</em>, audio, cutscene, dan menu utama—untuk mencegah halusinasi dalam satu prompt raksasa.</li>
    <li><strong>Manajemen Konteks Proyek:</strong> Seluruh fitur baru disambungkan ke <em>single source of truth</em> <code>GameProgressionManager.cs</code> dan mengacu pada <code>gdd_detail_spesifikasi_mekanik.md</code>, disertai pembacaan berkas skrip terkait sebelum mengubah API publik.</li>
    <li><strong>Validasi Output AI:</strong> Setiap batch perubahan diuji dengan kompilasi Roslyn multi-platform (<code>EDITOR</code>, <code>STANDALONE</code>, <code>UNITY_WEBGL</code>) menggunakan <code>compile_check.py</code> sebelum diuji oleh mahasiswa di Play Mode Unity Editor.</li>
  </ul>

  <h3>2.4 Log Iterasi Kritis (5 Entri Nyata)</h3>
  <table>
    <thead>
      <tr>
        <th style="width:9%;">ID</th>
        <th style="width:27%;">Masalah / Kegagalan Awal</th>
        <th style="width:31%;">Tindakan Perbaikan (Prompt / Manual)</th>
        <th style="width:13%;">Hasil</th>
        <th style="width:20%;">Ref. Bukti</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>F1 / F3</strong></td>
        <td>Error <code>CS0117</code> (<code>SittingSeatB</code>), <code>CS0103</code> (<code>standingSprite</code>), ukuran sprite duduk-berdiri beda &amp; NPC lepas dari gerbong.</td>
        <td>Refactor enum state, menyatukan animasi duduk-berdiri-jalan di Animator + menyelaraskan parent koordinat gerbong.</td>
        <td><span class="pill-ok">Berhasil</span></td>
        <td><code>prompt_history_log</code> (<code>T012–T019</code>) &amp; commit <code>21540ac</code></td>
      </tr>
      <tr>
        <td><strong>F3 / F6</strong></td>
        <td>Skrip builder <code>PopupUIBuilder.cs</code> merusak hierarki scene sehingga pop-up &amp; ikon barang gagal muncul (<code>T053–T056</code>).</td>
        <td>Beralih ke skrip modular (<code>InteractableItem</code>, <code>ItemPopupUIEditor</code>) &amp; inspeksi hierarki scene sebelum patch.</td>
        <td><span class="pill-ok">Berhasil</span></td>
        <td><code>prompt_history_log</code> (<code>T053–T056</code>) &amp; commit <code>3840eb0</code></td>
      </tr>
      <tr>
        <td><strong>F5 / F6</strong></td>
        <td><code>Blackout_Darkness_Overlay</code> menggelapkan <code>GameEndingUI</code> (<code>T105</code>) &amp; HUD saat lampu padam/patroli; teks banner peringatan kepanjangan.</td>
        <td>Memasang <code>Canvas_Blackout_Overlay</code> di <code>sortingOrder = -50</code>, <code>RestoreNormalLighting()</code> di ending, &amp; auto-fit teks banner.</td>
        <td><span class="pill-ok">Berhasil</span></td>
        <td><code>TrainLightingManager.cs</code>, <code>ScreenFader.cs</code>, <code>T105</code></td>
      </tr>
      <tr>
        <td><strong>F2 / F3</strong></td>
        <td>Saat pukul <code>12:00</code> atau loop reset, task notebook &amp; state <code>NPC3Passenger</code> tidak ter-reset penuh (<code>T102</code>).</td>
        <td>Mengikat seluruh manajer/NPC ke <code>OnProgressionReset</code> &amp; menambah percepat waktu <code>[T]</code> (<code>1x/4x/8x</code>) dengan auto-reset di <code>11:15</code>.</td>
        <td><span class="pill-ok">Berhasil</span></td>
        <td><code>TimerUI.cs</code>, <code>NPC3Passenger.cs</code>, <code>T102</code></td>
      </tr>
      <tr>
        <td><strong>F4 / Build</strong></td>
        <td>Kontras teks pada panel beraset &amp; jam fast-forward kurang terbaca, teks tamat ganda, serta kesiapan <code>WebGL</code>.</td>
        <td>Mengubah font menjadi hitam pada panel terang &amp; jam fast-forward, menghapus teks redundan, memindah UI menu ke <code>Resources/UI/</code>, guard <code>#if UNITY_WEBGL</code>, &amp; fallback dekompresi.</td>
        <td><span class="pill-warn">Kompilasi 0 Error; Uji Browser Pending</span></td>
        <td><code>MainMenuUI.cs</code>, <code>ProjectSettings.asset</code>, <code>compile_check.py</code></td>
      </tr>
    </tbody>
  </table>

  <div class="page-break"></div>

  <!-- BAB 3 -->
  <h2>BAB 3. EVALUASI KESESUAIAN: RENCANA AWAL VS. HASIL AKHIR</h2>

  <h3>3.1 Matriks Ketercapaian Fitur</h3>
  <table>
    <thead>
      <tr>
        <th style="width:10%;">ID Fitur</th>
        <th style="width:20%;">Status Akhir</th>
        <th style="width:16%;">AI : Manual (%)</th>
        <th>Alasan Deviasi / Bukti Verifikasi</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>F1</strong></td>
        <td><span class="pill-ok">Sesuai</span></td>
        <td>75% : 25%</td>
        <td><code>PlayerController2D</code>, <code>CameraFollow2D</code>, <code>CarriageDoor</code>, &amp; <code>MovingTrainBackground</code> berjalan lengkap; batas collider disesuaikan manual di <code>SampleScene.unity</code>.</td>
      </tr>
      <tr>
        <td><strong>F2</strong></td>
        <td><span class="pill-ok">Sesuai (Diperkaya)</span></td>
        <td>80% : 20%</td>
        <td>Siklus <code>11:00–12:00</code> &amp; reset loop penuh tercapai, diperkaya fitur percepat waktu <code>[T]</code> (<code>1x/4x/8x</code>) untuk efisiensi uji dan gameplay.</td>
      </tr>
      <tr>
        <td><strong>F3</strong></td>
        <td><span class="pill-ok">Sesuai</span></td>
        <td>75% : 25%</td>
        <td><code>TrainNPC</code>, <code>NPC2Manager</code> (toilet <code>11:15–11:27</code>), &amp; <code>NPC3Passenger</code> tersinkron dengan <code>TimerUI</code>, lengkap dengan animasi jalan &amp; dialog ber-portrait.</td>
      </tr>
      <tr>
        <td><strong>F4</strong></td>
        <td><span class="pill-ok">Berubah (Ditingkatkan)</span></td>
        <td>75% : 25%</td>
        <td>Mini-game 1 berkembang dari memotong 1 kabel statis menjadi puzzle deduksi voltase (<code>WireCutMinigameUI</code> potong 2 kabel ke <code>0V</code>); gembok koper <code>852</code> (<code>SuitcaseLockUI</code>); pintu <code>EngineLockMinigameUI</code>.</td>
      </tr>
      <tr>
        <td><strong>F5</strong></td>
        <td><span class="pill-ok">Sesuai (Diperkaya)</span></td>
        <td>85% : 15%</td>
        <td>Selain blackout (alpha <code>0.92f</code>) &amp; umpan Kondektur ke Ruang Mekanik, ditambah AI patroli dengan <code>Vision_Cone</code>, HUD patroli, senter <code>[F]</code>, dan <code>HideSpot</code> (<code>[C]/[S]</code>).</td>
      </tr>
      <tr>
        <td><strong>F6</strong></td>
        <td><span class="pill-ok">Sesuai (Diperkaya)</span></td>
        <td>70% : 30%</td>
        <td>Mencakup Notebook 4-slot, Inventori, Cutscene 3 &amp; 4 panel, audio prosedural <code>SoundtrackGenerator</code> + <code>AudioManager</code>, serta <code>MainMenuUI</code> (Menu/Pause/Panduan/Settings).</td>
      </tr>
    </tbody>
  </table>

  <h3>3.2 Analisis Kualitas Prototipe</h3>
  <ul>
    <li><strong>Fungsionalitas &amp; Playability:</strong> Seluruh <em>core gameplay loop</em> dari Main Menu -> Opening Cutscene -> eksplorasi 4 gerbong -> penyelesaian 3 puzzle &amp; stealth -> Ending Cutscene telah terimplementasi utuh dalam <code>55</code> skrip C#.</li>
    <li><strong>Stabilitas &amp; Daftar Bug Tersisa:</strong> (1) Hasil uji compiler Roslyn <code>csc.dll</code> (<code>Unity 2022.3.62f2</code>) untuk target <code>EDITOR</code>, <code>STANDALONE</code>, dan <code>UNITY_WEBGL</code> menunjukkan <strong>0 error</strong>, dengan <strong>3 warning <code>CS0414</code></strong> (field tidak terpakai pada <code>TrainLightingManager.blackoutFlickerDuration</code>, <code>TrainNPC.enableDialogue</code>, dan <code>DetectiveNotebookUI.knownNeedsBlackout</code>); (2) Ekspor final biner <strong>WebGL</strong> dan uji langsung pada browser menunggu proses Build oleh mahasiswa di Unity Editor; (3) Diperlukan satu kali <em>playtest</em> akhir pasca-polishing UI di <code>SampleScene.unity</code> untuk memastikan referensi serialized dan layout rasio non-16:9 bebas tumpang tindih.</li>
    <li><strong>Koherensi Kode &amp; Aset:</strong> Kode modular mengikuti arsitektur terpusat <code>GameProgressionManager.Instance</code> dengan pemisahan skrip Runtime vs Editor serta gaya visual noir-emas, font <em>Poppins</em>, dan audio terpadu.</li>
  </ul>

  <h3>3.3 Verdict Efektivitas Workflow</h3>
  <p>
    Workflow AI yang dirancang <strong>terbukti mempercepat pembuatan prototipe secara signifikan</strong> dibandingkan pengerjaan manual murni, karena mampu menghasilkan <code>55</code> skrip C#, tool perakitan Editor, generator audio <code>.wav</code> prosedural, serta fitur polishing kompleks (<em>Stealth AI</em>, <em>Fast-Forward</em>, dan kesiapan <em>WebGL</em>) dalam waktu singkat. Namun, beban waktu berpindah dari penulisan kode ke tahap <strong>integrasi scene dan debugging ketergantungan antar-skrip</strong> (seperti pada kasus <code>T053</code> UI builder, <code>T102</code> reset loop, dan <code>T105</code> layer blackout).
  </p>

  <!-- BAB 4 -->
  <h2>BAB 4. IDENTIFIKASI KENDALA DAN AKAR MASALAH</h2>

  <h3>4.1 Kendala Teknis &amp; Model</h3>
  <ul>
    <li><strong>Halusinasi / Ketidakcocokan Versi &amp; Simbol:</strong> Terjadi error kompilasi seperti <code>CS0117</code> (<code>SittingSeatB</code>), <code>CS0103</code> (<code>standingSprite</code>), <code>CS1061</code> (<code>AnimatorState.position</code>, <code>GameEndingUI.BuildUIAutomatically</code>), dan <code>CS0104</code> (ambiguitas <code>Object</code> di <code>SoundtrackGenerator.cs</code>) karena AI menebak signature API sebelum memverifikasi definisi kelas aktual.</li>
    <li><strong>Keterbatasan Konteks Lintas-Sesi:</strong> Pada percakapan panjang (<code>106</code> turn awal), perubahan di satu skrip sering melupakan efek samping di sistem lain (misal <code>Blackout_Darkness_Overlay</code> menutupi Ending dan flag <code>NPC3Passenger</code> tidak kembali awal saat reset waktu).</li>
  </ul>

  <h3>4.2 Kendala Integrasi</h3>
  <ul>
    <li><strong>Konflik Arsitektur Builder Otomatis vs. Scene Hierarchy:</strong> Skrip Editor builder yang merombak hierarki objek scene secara langsung bertabrakan dengan penataan manual mahasiswa sehingga ikon pop-up menghilang (<code>T053–T056</code>).</li>
    <li><strong>Kesiapan Pipeline Aset WebGL:</strong> Sprite tombol menu di <code>Assets/Aset/UI/</code> tidak otomatis terbawa ke runtime build sebelum dipindahkan ke <code>Assets/Resources/UI/</code> dan disetel fallback dekompresinya pada <code>ProjectSettings.asset</code>.</li>
  </ul>

  <h3>4.3 Kendala Pengguna (Human-in-the-loop)</h3>
  <ul>
    <li><strong>Nilai Serialized Inspector &amp; Pengujian Bertahap:</strong> Pada <code>T077</code>, perubahan angka timer di skrip tidak berdampak saat Play Mode karena nilai lama sudah tersimpan sebagai override pada Inspector scene; selain itu, permintaan fitur beruntun sebelum regresi penuh menunda penemuan celah reset loop.</li>
  </ul>

  <div class="page-break"></div>

  <!-- BAB 5 -->
  <h2>BAB 5. RENCANA PERBAIKAN (WORKFLOW IMPROVEMENT)</h2>

  <h3>5.1 Revisi Alur Kerja</h3>
  <ul>
    <li><strong>Pemisahan Fase Kontrak &amp; Gerbang Regresi:</strong> Menyisipkan tahap penguncian kontrak event, enum, dan <code>sortingOrder</code> Canvas sebelum penulisan skrip UI, serta mewajibkan <strong>uji regresi siklus penuh (Loop Reset + Kompilasi Multi-Platform)</strong> setiap selesai 1 fitur sebelum lanjut ke fitur berikutnya.</li>
  </ul>

  <h3>5.2 Aturan Main (Guardrails) Baru</h3>
  <ul>
    <li><strong>Standar Eksekusi &amp; Version Control:</strong> (1) Wajib <code>git commit</code> setiap 1 fitur lulus uji agar riwayat tidak menumpuk ratusan file sekaligus; (2) Menjalankan <code>compile_check.py</code> (Editor, Standalone, WebGL) di akhir setiap modifikasi kode; (3) Menggunakan <code>Resources.Load</code> untuk aset runtime yang dibentuk secara dinamis.</li>
    <li><strong>Template Prompt / Konteks Baku:</strong> Awal sesi selalu mencantumkan versi engine (<code>Unity 2022.3.62f2</code>), daftar event publik <code>GameProgressionManager</code>, peta layer <code>Canvas</code>, serta batasan skrip yang boleh disentuh.</li>
  </ul>

  <h3>5.3 Batasan Penggunaan AI di Masa Depan</h3>
  <ul>
    <li><strong>Bagian yang Sebaiknya Manual:</strong> (1) Anchoring UI kompleks, penempatan collider, dan posisi waypoint di Scene View Unity Editor; (2) Penyeimbangan akhir angka gameplay/timing dan kontras visual lewat Playtest langsung; (3) Proses Build Unity Player (WebGL/.exe) serta verifikasi di perangkat/browser target.</li>
  </ul>

  <!-- LAMPIRAN -->
  <h2>LAMPIRAN: INDEKS BUKTI (AUDIT TRAIL)</h2>
  <table>
    <thead>
      <tr>
        <th style="width:24%;">Artefak Wajib</th>
        <th style="width:41%;">Tautan Aktif (URL / Path)</th>
        <th style="width:35%;">Keterangan Verifikasi</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>1. Bukti Penguncian Baseline</strong></td>
        <td><code>https://github.com/napal123/AI-Generative/commit/e82960f</code><br>*(+ <code>gdd_detail_spesifikasi_mekanik.md</code>)*</td>
        <td>Timestamp: <code>14/10/2026 23:06 WIB</code> (inisiasi logbook tercatat <code>12/10/2026</code>) <span class="todo-pill">[+ URL LMS jika ada]</span></td>
      </tr>
      <tr>
        <td><strong>2. Repositori Kode (Git)</strong></td>
        <td><code>https://github.com/napal123/AI-Generative.git</code></td>
        <td>Status: <span class="todo-pill">[Publik / Dosen diundang]</span><br>Commit tercatat: <code>4</code> (<code>e82960f</code>, <code>21540ac</code>, <code>3840eb0</code>, <code>c18af95</code>) + update lokal siap push</td>
      </tr>
      <tr>
        <td><strong>3. Arsip Transkrip Prompt</strong></td>
        <td><code>Logbook_Workshop_AI_The_Last_Train_At_12.docx</code> &amp; <code>prompt_history_log.md</code><br><span class="todo-pill">[Unggah ke /docs/prompts/ atau Drive]</span></td>
        <td>Format: <code>.docx</code> &amp; <code>.md</code> (<code>P1–P90</code> &amp; <code>T001–T106</code>)<br>Mencakup ID: <code>F1, F2, F3, F4, F5, F6</code></td>
      </tr>
      <tr>
        <td><strong>4. Video Demonstrasi</strong></td>
        <td><span class="todo-pill">[Diisi Mahasiswa: URL YouTube Unlisted / Drive]</span></td>
        <td>Durasi: <span class="todo-pill">[01:XX]</span> (Maks. 2 menit) • Continuous capture: <span class="todo-pill">[Ya]</span></td>
      </tr>
      <tr>
        <td><strong>5. Build Game Playable</strong></td>
        <td><span class="todo-pill">[Diisi Mahasiswa: URL Google Drive / itch.io]</span></td>
        <td>Platform: <code>WebGL (1280x720) / Win64 (.exe)</code></td>
      </tr>
    </tbody>
  </table>

</body>
</html>
`;

fs.writeFileSync(htmlPath, htmlContent, 'utf8');
console.log('HTML generated:', htmlPath);

const edgeProfileDir = path.join(os.tmpdir(), 'edge_pdf_profile_' + process.pid);
fs.mkdirSync(edgeProfileDir, { recursive: true });

try {
  execFileSync(edgePath, [
    '--headless',
    `--user-data-dir=${edgeProfileDir}`,
    '--disable-gpu',
    '--no-first-run',
    '--no-pdf-header-footer',
    '--run-all-compositor-stages-before-draw',
    `--print-to-pdf=${pdfPath}`,
    pathToFileURL(htmlPath).href
  ], { timeout: 25000 });
} finally {
  fs.rmSync(edgeProfileDir, { recursive: true, force: true });
}

if (fs.existsSync(pdfPath)) {
  const size = fs.statSync(pdfPath).size;
  console.log(`SUCCESS! PDF generated: ${pdfPath} (${size} bytes)`);
} else {
  console.error('FAILED to generate PDF');
  process.exit(1);
}

