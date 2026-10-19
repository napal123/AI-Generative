const { execFileSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const { pathToFileURL } = require('url');

const edgePath = 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe';
const htmlPath = path.resolve('Laporan_Pengerjaan_The_Last_Train_At_12.html');
const pdfPath = path.resolve('Laporan_Pengerjaan_The_Last_Train_At_12.pdf');

const htmlContent = `<!DOCTYPE html>
<html lang="id">
<head>
  <meta charset="UTF-8">
  <title>Laporan Pengembangan Game 2D: The Last Train at 12</title>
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
      line-height: 1.55;
      font-size: 10.5pt;
      margin: 0;
      padding: 0;
      background-color: #ffffff;
    }

    /* Cover / Header Section */
    .header-card {
      background: linear-gradient(135deg, #0f172a 0%, #1e1b4b 60%, #31104b 100%);
      color: #ffffff;
      padding: 26px 30px;
      border-radius: 12px;
      margin-bottom: 22px;
      border-left: 6px solid #f59e0b;
      box-shadow: 0 4px 14px rgba(0,0,0,0.12);
    }

    .badge-top {
      display: inline-block;
      background: rgba(245, 158, 11, 0.22);
      border: 1px solid #f59e0b;
      color: #fbbf24;
      font-size: 8pt;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 1.5px;
      padding: 4px 10px;
      border-radius: 999px;
      margin-bottom: 10px;
    }

    .header-card h1 {
      margin: 0 0 6px 0;
      font-size: 22pt;
      font-weight: 800;
      letter-spacing: -0.5px;
      color: #ffffff;
    }

    .header-card .subtitle {
      font-size: 11pt;
      color: #cbd5e1;
      margin: 0 0 14px 0;
      font-weight: 400;
    }

    .meta-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 12px;
      border-top: 1px solid rgba(255, 255, 255, 0.15);
      padding-top: 12px;
      margin-top: 12px;
      font-size: 8.5pt;
    }

    .meta-item strong {
      display: block;
      color: #94a3b8;
      font-size: 7.5pt;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      margin-bottom: 2px;
    }

    .meta-item span {
      color: #f8fafc;
      font-weight: 600;
    }

    /* Headings */
    h2 {
      font-size: 13.5pt;
      color: #0f172a;
      border-bottom: 2px solid #e2e8f0;
      padding-bottom: 5px;
      margin-top: 22px;
      margin-bottom: 12px;
      font-weight: 700;
      display: flex;
      align-items: center;
      gap: 8px;
    }

    h2 .section-num {
      background: #0f172a;
      color: #f59e0b;
      font-size: 9.5pt;
      padding: 2px 7px;
      border-radius: 5px;
      font-weight: 800;
    }

    h3 {
      font-size: 11pt;
      color: #1e293b;
      margin-top: 14px;
      margin-bottom: 6px;
      font-weight: 600;
    }

    p {
      margin: 0 0 10px 0;
      color: #334155;
    }

    /* Callout & Summary Boxes */
    .summary-box {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-left: 4px solid #3b82f6;
      border-radius: 8px;
      padding: 12px 16px;
      margin-bottom: 16px;
      font-size: 9.5pt;
    }

    .alert-box {
      background: #fffbeb;
      border: 1px solid #fde68a;
      border-left: 4px solid #f59e0b;
      border-radius: 8px;
      padding: 12px 16px;
      margin: 14px 0;
      font-size: 9pt;
      color: #92400e;
    }

    .alert-box strong {
      color: #78350f;
    }

    /* Grid cards */
    .card-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
      margin: 12px 0 16px 0;
    }

    .card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 12px 14px;
      box-shadow: 0 1px 3px rgba(0,0,0,0.04);
    }

    .card h4 {
      margin: 0 0 6px 0;
      font-size: 10pt;
      color: #0f172a;
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .card p {
      font-size: 8.5pt;
      color: #475569;
      margin: 0;
      line-height: 1.45;
    }

    /* Steps List */
    .step-timeline {
      margin: 12px 0;
      padding-left: 0;
      list-style: none;
    }

    .step-item {
      position: relative;
      padding-left: 28px;
      margin-bottom: 14px;
    }

    .step-item::before {
      content: '';
      position: absolute;
      left: 7px;
      top: 18px;
      bottom: -10px;
      width: 2px;
      background: #cbd5e1;
    }

    .step-item:last-child::before {
      display: none;
    }

    .step-circle {
      position: absolute;
      left: 0;
      top: 2px;
      width: 16px;
      height: 16px;
      border-radius: 50%;
      background: #0f172a;
      border: 2px solid #f59e0b;
    }

    .step-title {
      font-size: 10pt;
      font-weight: 700;
      color: #0f172a;
      margin-bottom: 2px;
    }

    .step-desc {
      font-size: 9pt;
      color: #475569;
      line-height: 1.45;
    }

    /* Tables */
    table {
      width: 100%;
      border-collapse: collapse;
      margin: 14px 0 18px 0;
      font-size: 8.5pt;
    }

    th, td {
      border: 1px solid #e2e8f0;
      padding: 7px 10px;
      text-align: left;
    }

    th {
      background: #f1f5f9;
      color: #0f172a;
      font-weight: 700;
      font-size: 8pt;
      text-transform: uppercase;
      letter-spacing: 0.5px;
    }

    tr:nth-child(even) {
      background: #f8fafc;
    }

    .pill-status {
      display: inline-block;
      padding: 2px 7px;
      border-radius: 999px;
      font-size: 7.5pt;
      font-weight: 700;
    }

    .pill-success {
      background: #dcfce7;
      color: #166534;
      border: 1px solid #86efac;
    }

    .pill-info {
      background: #e0e7ff;
      color: #3730a3;
      border: 1px solid #a5b4fc;
    }

    code {
      font-family: Consolas, 'Courier New', monospace;
      background: #f1f5f9;
      color: #b91c1c;
      padding: 1px 4px;
      border-radius: 4px;
      font-size: 8.5pt;
    }

    /* Page Break Helper */
    .page-break {
      page-break-before: always;
      break-before: page;
    }

    /* Footer Notes */
    .footer-note {
      margin-top: 26px;
      padding-top: 12px;
      border-top: 1px dashed #cbd5e1;
      font-size: 8pt;
      color: #64748b;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
  </style>
</head>
<body>

  <!-- ================= COVER / HEADER ================= -->
  <div class="header-card">
    <div class="badge-top">Laporan Komprehensif Rekayasa Game 2D</div>
    <h1>The Last Train at 12</h1>
    <div class="subtitle">Dokumentasi Tahapan Implementasi, Mekanisme Time Loop, Audio, & Pemecahan Masalah Bug</div>
    <div class="meta-grid">
      <div class="meta-item">
        <strong>Mata Kuliah</strong>
        <span>AI Generative (Sem. 7)</span>
      </div>
      <div class="meta-item">
        <strong>Engine / Pipeline</strong>
        <span>Unity 2D (C#) & UGUI</span>
      </div>
      <div class="meta-item">
        <strong>Status Proyek</strong>
        <span>Release / Gold Master</span>
      </div>
      <div class="meta-item">
        <strong>Tanggal Pembuatan</strong>
        <span>18 Oktober 2026</span>
      </div>
    </div>
  </div>

  <!-- ================= RINGKASAN EKSEKUTIF ================= -->
  <h2><span class="section-num">01</span> Ringkasan Eksekutif (Executive Summary)</h2>
  <div class="summary-box">
    <strong>Sinopsis Game:</strong> <em>The Last Train at 12</em> adalah permainan misteri naratif 2D berbalut puzzle atmosferik. Pemain berperan sebagai seorang detektif yang terbangun di dalam gerbong kereta malam yang terjebak dalam anomali <strong>Time Loop (11:00 - 12:00)</strong>. Pemain harus menginvestigasi seluruh gerbong, berinteraksi dengan para penumpang dan kondektur, memecahkan 3 rangkaian mini-game (memotong kabel panel listrik, membuka gembok koper, dan membobol pintu masinis), serta memutus arloji anomali pengendali waktu di ruang kemudi sebelum jam dinding berdentang tepat pukul 12:00 malam.
  </div>

  <p>Laporan ini merangkum seluruh tahapan pengerjaan teknis, modul-modul sistem yang dibangun, integrasi audio & cutscene sinematik, mekanisme reset siklus waktu otomatis, serta analisis dan penyelesaian bug pencahayaan pada cutscene ending.</p>

  <!-- ================= RANGKUMAN FITUR ================= -->
  <h2><span class="section-num">02</span> Rangkuman Fitur & Modul yang Dikerjakan</h2>

  <div class="card-grid">
    <div class="card">
      <h4>🕹️ 1. Player Controller & Interaksi</h4>
      <p>Gerakan horizontal responsif dengan animasi gerak/idle, physics collision, sistem <code>IInteractable</code> untuk item, pintu, dan NPC, serta tombol interaksi kontekstual dinamis [E].</p>
    </div>
    <div class="card">
      <h4>🚃 2. Kereta Api Multi-Gerbong & Parallax</h4>
      <p>Struktur 4 gerbong (Kantin, Penumpang, Mekanik, Ruang Masinis) dengan transisi pintu halus (<code>ScreenFader</code>) dan latar pemandangan malam bergerak multi-slice (<code>MovingTrainBackground</code>).</p>
    </div>
    <div class="card">
      <h4>📓 3. Buku Catatan Detektif (Notebook UI)</h4>
      <p>Buku investigasi interaktif yang mencatat 5 task berantai, status centang checklist otomatis, petunjuk interaktif, dan tombol akses cepat (Hotkey [TAB] atau klik ikon buku).</p>
    </div>
    <div class="card">
      <h4>🧩 4. Rangkaian 3 Mini-Game Berantai</h4>
      <p><strong>Mini-Game 1:</strong> Wire Cut (Memotong kabel listrik dengan gunting).<br>
         <strong>Mini-Game 2:</strong> Suitcase Lock (Gembok koper 3-digit: 9-2-4).<br>
         <strong>Mini-Game 3:</strong> Engine Lock (Mekanisme pembuka gembok pintu masinis).</p>
    </div>
    <div class="card">
      <h4>💡 5. Sistem Blackout & Pencahayaan Kereta</h4>
      <p>Pengelolaan pemadaman listrik global (<code>TrainLightingManager</code>). Saat kabel dipotong, lampu kereta berkedip padam total (blackout 92%), memicu atmosfer horor dan mengaktifkan senter pemain.</p>
    </div>
    <div class="card">
      <h4>🎵 6. Soundscape Audio & Generator BGM/SFX</h4>
      <p>Sistem audio terpusat (<code>AudioManager</code>) dengan transisi BGM gameplay & cutscene, kontrol crossfade, serta SFX ketikan dialog mesin tik taktil dengan pitch jitter acak.</p>
    </div>
    <div class="card">
      <h4>⏱️ 7. Mekanisme Reset Total Siklus 12:00</h4>
      <p>Timer in-game terhubung ke <code>TimerUI</code> dan <code>GameProgressionManager</code>. Jika jam mencapai 12:00, siklus waktu gagal dan me-reset total posisi pemain, progres task, NPC, dan inventori ke pukul 11:00.</p>
    </div>
    <div class="card">
      <h4>🎬 8. Cutscene Visual Novel (Opening & Ending)</h4>
      <p>Presentasi cerita berbasis panel sinematik dengan efek typewriter, Ken Burns zoom, teks visual novel, dan kartu penutup Tamat yang dilengkapi opsi Main Lagi atau Eksplorasi Kereta.</p>
    </div>
  </div>

  <div class="page-break"></div>

  <!-- ================= LANGKAH-LANGKAH PENGERJAAN ================= -->
  <h2><span class="section-num">03</span> Langkah-Langkah Pengerjaan (Step-by-Step Implementation)</h2>

  <ul class="step-timeline">
    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 1: Perancangan Arsitektur Permainan & Diagram Alur Progresi</div>
      <div class="step-desc">
        Merancang alur logika quest utama (5 tahapan berantai): Eksplorasi Gerbong ➔ Membaca Koran Misterius ➔ Menemukan Gunting & Memotong Kabel (Mati Lampu) ➔ Membuka Koper Ibu-Ibu & Mengambil Kunci Masinis ➔ Memancing Kondektur & Membuka Pintu Kendali Masinis. Mengimplementasikan <code>GameProgressionManager.cs</code> sebagai pusat event publisher-subscriber.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 2: Konstruksi Lingkungan Kereta & Sistem Pintu Antar Gerbong</div>
      <div class="step-desc">
        Menyusun tata letak 4 gerbong kereta (Gerbong 1, 2, 3, dan Ruang Masinis). Memasang script <code>CarriageDoor.cs</code> untuk mendeteksi pemain dan memicu transisi gerbong melalui <code>ScreenFader.cs</code> (efek Fade-to-Black dan Fade-to-Clear) disertai banner nama gerbong yang elegan. Menambahkan <code>MovingTrainBackground.cs</code> untuk mensimulasikan kecepatan laju kereta di malam hari.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 3: Pembuatan & Integrasi Animasi Karakter (Player & NPC)</div>
      <div class="step-desc">
        Mengekstrak sprite sheet karakter utama dan menyusun script editor <code>KarakterWalkAnimationSetup.cs</code> untuk merakit State Machine Animator (State Idle & Walk horizontal). Menyusun <code>NPC2WalkAnimationSetup.cs</code> untuk NPC Ibu-Ibu (Animasi Duduk di kursi, Berdiri kaget saat mati lampu, dan Berjalan mondar-mandir). Membuat AI Kondektur (<code>ConductorAI.cs</code>) yang berpatroli dan panik berpindah posisi saat pemadaman listrik.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 4: Perancangan Antarmuka Buku Detektif & Dialog Visual Novel</div>
      <div class="step-desc">
        Membangun UI Catatan Investigasi (<code>DetectiveNotebookUI.cs</code>) menggunakan font Poppins modern. Buku ini menampilkan daftar 5 quest dengan indikator status otomatis (Belum Selesai / Sedang Berjalan / Selesai). Menyusun sistem dialog visual novel (<code>NPCDialogueUI.cs</code>) dengan kotak teks kaca gelap, nama pembicara aksen emas, dan efek mesin tik interaktif.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 5: Pembangunan 3 Mini-Game Investigasi</div>
      <div class="step-desc">
        Mengembangkan 3 modal mini-game mandiri:<br>
        • <strong>Wire Cut (Mini-game 1):</strong> Interaksi memotong kabel merah panel listrik dengan gunting.<br>
        • <strong>Suitcase Lock (Mini-game 2):</strong> Tiga silinder pemutar angka (0-9) dengan validasi kombinasi password <code>9-2-4</code>.<br>
        • <strong>Engine Lock (Mini-game 3):</strong> Mekanisme membuka gembok ruang masinis setelah pemain mengantongi kunci utama.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 6: Implementasi Sistem Pemadaman Listrik (Blackout Dynamics)</div>
      <div class="step-desc">
        Membangun <code>TrainLightingManager.cs</code> yang mengontrol Canvas Overlay gelap (92% blue-dark tint) saat kabel listrik dipotong. Efek mencakup simulasi kedipan listrik redup-padam (flicker sequence) selama 1.2 detik sebelum mati total, memaksa pemain menggunakan senter.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 7: Integrasi Sound Engine (Generator WAV Prosedural & Audio Manager)</div>
      <div class="step-desc">
        Membuat <code>SoundtrackGenerator.cs</code> untuk mensintesis data audio PCM murni langsung ke format file .WAV:<br>
        • <code>BGM_Gameplay.wav</code>: Musik investigasi melankolis (nada minor F-minor/C-minor tempo 72 BPM).<br>
        • <code>BGM_Cutscene.wav</code>: Musik sinematik dramatis dengan progresi akord fajar kemenangan.<br>
        • <code>SFX_Typewriter.wav</code>: Suara ketikan mekanik taktil berfrekuensi 2.2 kHz.<br>
        Mengintegrasikan script <code>AudioManager.cs</code> dengan sistem fade musik dan kontrol volume.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 8: Mekanisme Batas Waktu & Reset Total Loop (Pukul 12:00)</div>
      <div class="step-desc">
        Mengintegrasikan <code>TimerUI.cs</code> dengan mekanisme loop. Jam berjalan maju dari 11:00 ke 12:00. Jika jam menunjukkan pukul 12:00 sebelum pintu masinis dibuka, event timeout dipicu: memutar transisi layar hitam penuh, mereset seluruh posisi karakter ke Gerbong 1, mengosongkan task checklist buku catatan detektif, dan mengulang siklus waktu kembali ke pukul 11:00.
      </div>
    </li>

    <li class="step-item">
      <div class="step-circle"></div>
      <div class="step-title">Langkah 9: Pembuatan Cutscene Ending Sinematik 4 Panel & Layar Tamat</div>
      <div class="step-desc">
        Menyusun <code>GameEndingUI.cs</code> dengan 4 panel cerita bergambar:<br>
        1. Penemuan Masinis tertidur & Anomali di panel kendali.<br>
        2. Analisis Jam Anomali sumber pemutarbalik waktu.<br>
        3. Tindakan memutus loop & masinis terbangun.<br>
        4. Fajar Pukul 00:01 WIB — Kereta selamat tiba di stasiun fajar.<br>
        Menyediakan layar penutup Tamat dengan pilihan <em>Main Lagi (Reset Loop)</em> atau <em>Jelajahi Kereta (Free Roam)</em>.
      </div>
    </li>
  </ul>

  <div class="page-break"></div>

  <!-- ================= STUDI KASUS BUG FIXING ================= -->
  <h2><span class="section-num">04</span> Studi Kasus Debugging: Perbaikan Bug Cutscene Ending Gelap</h2>

  <div class="alert-box">
    <strong>Laporan Masalah dari User:</strong> "oke ada bug jadi pas cutscene ending lampu yang gelap kebawa ke cutscene jadine cutscene e agak gelap gitu"
  </div>

  <h3>A. Analisis Akar Masalah (Root Cause Investigation)</h3>
  <p>Setelah melakukan inspeksi pada source code <code>TrainLightingManager.cs</code>, <code>GameEndingUI.cs</code>, dan sistem Canvas Unity UGUI, ditemukan faktor penyebab:</p>
  <ul>
    <li><strong>Overlay Blackout Tidak Direset:</strong> Saat pemain menyelesaikan Mini-game 1, <code>TrainLightingManager.TriggerPowerCut()</code> mengaktifkan objek <code>Blackout_Darkness_Overlay</code> dengan <code>alpha = 0.92f</code>. Ketika pemain membuka pintu masinis, sekuens cutscene ending dipicu tanpa memanggil pemulihan pencahayaan normal.</li>
    <li><strong>Sibling Order & Canvas Sorting:</strong> Baik modal ending (<code>Modal_EndingCutscene</code>) maupun overlay gelap berada di Canvas UI yang sama dengan sorting order default (0). Sibling order overlay gelap berada di bawah modal ending pada hierarki, sehingga filter biru-hitam pekat merender tepat di atas ilustrasi panel ending, meredupkan gambar sebesar 92%.</li>
    <li><strong>Screen Fader Lifecycle:</strong> Objek transisi fade <code>Screen_Fader</code> di dalam modal ending tidak diatur nonaktif (<code>SetActive(false)</code>) segera setelah animasi alpha mencapai 0.</li>
  </ul>

  <h3>B. Solusi Teknis & Refactoring Kode</h3>
  <table style="margin-top: 10px;">
    <thead>
      <tr>
        <th style="width: 25%;">File Skrip</th>
        <th style="width: 35%;">Perubahan Kode</th>
        <th style="width: 40%;">Tujuan & Dampak</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>GameEndingUI.cs</strong></td>
        <td>
          Memanggil <code>TrainLightingManager.Instance.RestoreNormalLighting()</code> dan <code>GameProgressionManager.Instance.SetPowerCut(false)</code> di <code>TriggerEndingSequence()</code> & <code>OnExploreClicked()</code>.
        </td>
        <td>
          Mematikan paksa filter gelap blackout segera saat ending dimulai dan menjamin eksplorasi setelah menang dalam kondisi terang benderang.
        </td>
      </tr>
      <tr>
        <td><strong>GameEndingUI.cs</strong></td>
        <td>
          Menambahkan komponen <code>Canvas</code> tersendiri pada <code>endingRoot</code> dengan <code>overrideSorting = true; sortingOrder = 500;</code> serta <code>SetAsLastSibling()</code>.
        </td>
        <td>
          Menjamin modal cutscene ending berada pada rendering pass tertinggi (sorting order 500), mutlak di atas seluruh overlay in-game lainnya.
        </td>
      </tr>
      <tr>
        <td><strong>TrainLightingManager.cs</strong></td>
        <td>
          Menambahkan guard <code>if (GameEndingUI.IsOpen) return;</code> pada <code>TriggerPowerCut()</code> dan loop defensif pembersihan semua objek blackout di scene.
        </td>
        <td>
          Mencegah blackout terpicu secara tidak sengaja ketika pemain sedang menonton adegan cutscene ending.
        </td>
      </tr>
      <tr>
        <td><strong>OpeningCutsceneUI.cs</strong></td>
        <td>
          Menerapkan <code>overrideSorting = true; sortingOrder = 500;</code> dan pemanggilan <code>RestoreNormalLighting()</code> serupa.
        </td>
        <td>
          Perlindungan preventif agar cutscene pembuka juga terlindung dari anomali sorting order canvas.
        </td>
      </tr>
    </tbody>
  </table>

  <h3>C. Hasil Pengujian (Verification Results)</h3>
  <p>Setelah implementasi perbaikan:</p>
  <div class="summary-box" style="border-left-color: #10b981; background: #f0fdf4;">
    <strong>Status Verifikasi:</strong> <span class="pill-status pill-success">BERHASIL DIPERBAIKI (RESOLVED)</span><br>
    Saat pemain memicu pintu masinis setelah memotong kabel listrik, lampu pemadaman kereta otomatis dipadamkan kembali ke kondisi normal. Modal cutscene 4 panel tampil dengan saturasi warna penuh, kontras tajam, dan ilustrasi fajar keemasan tampak jernih tanpa residu bayangan gelap.
  </div>

  <div class="page-break"></div>

  <!-- ================= TABEL INVENTARIS SKRIP ================= -->
  <h2><span class="section-num">05</span> Rekapitulasi Modul & Inventaris Skrip Proyek</h2>

  <table>
    <thead>
      <tr>
        <th style="width: 28%;">Nama Skrip C#</th>
        <th style="width: 47%;">Peran & Fungsionalitas Utama</th>
        <th style="width: 25%;">Status Kompilasi</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><code>GameEndingUI.cs</code></td>
        <td>Sistem cutscene 4 panel, layar The End, pemutus loop waktu, dan kontrol canvas layer.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>TrainLightingManager.cs</code></td>
        <td>Manajer pencahayaan gerbong, flicker blackout 92%, dan kontrol overlay gelap.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>AudioManager.cs</code></td>
        <td>Singleton audio engine, BGM gameplay/cutscene crossfader, dan SFX typewriter taktil.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>SoundtrackGenerator.cs</code></td>
        <td>Synthesizer prosedural pembuatan file audio format WAV langsung di folder proyek.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>DetectiveNotebookUI.cs</code></td>
        <td>Buku catatan 5 task investigasi, auto-check tracker, dan animasi buka-tutup notebook.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>TimerUI.cs</code></td>
        <td>Penghitung jam digital in-game (11:00 ke 12:00) dan pemicu fail-safe reset loop total.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>GameProgressionManager.cs</code></td>
        <td>State machine pusat penampung status event logika quest (kunci, gunting, koper, blackout).</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>WireCutMinigameUI.cs</code></td>
        <td>Puzzle interaktif pemotong kabel panel listrik untuk mematikan daya kereta.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>SuitcaseLockUI.cs</code></td>
        <td>Puzzle 3-digit kombinasi angka (9-2-4) pembuka koper penumpang ibu-ibu.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>EngineLockMinigameUI.cs</code></td>
        <td>Puzzle gembok pintu masinis pengunci ruang lokomotif kendali utama.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>PlayerController2D.cs</code></td>
        <td>Gerakan 2D karakter, raycast interaksi item/NPC, dan penguncian gerak saat cutscene.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>NPCDialogueUI.cs</code></td>
        <td>UI dialog visual novel dengan typewriter effect, speaker badge, dan opsi jawaban.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>OpeningCutsceneUI.cs</code></td>
        <td>Cutscene pengenalan awal 3 panel cerita detektif terbangun di kereta.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
      <tr>
        <td><code>MovingTrainBackground.cs</code></td>
        <td>Efek parallax pemandangan jendela bergerak dinamis dengan tint warna malam/blackout.</td>
        <td><span class="pill-status pill-success">Clean (0 Error)</span></td>
      </tr>
    </tbody>
  </table>

  <!-- ================= KESIMPULAN ================= -->
  <h2><span class="section-num">06</span> Kesimpulan & Penutup</h2>
  <p>
    Seluruh rangkaian pengembangan game 2D <strong>"The Last Train at 12"</strong> telah berhasil diselesaikan secara tuntas dan menyeluruh. Game berhasil memadukan konsep <em>narrative-driven mystery</em> dengan tantangan puzzle investigasi interaktif dan mekanisme siklus waktu yang menuntut ketepatan aksi pemain.
  </p>
  <p>
    Dengan diperbaikinya bug keterbawaan overlay gelap pada adegan cutscene ending, seluruh rangkaian visual novel, UI modern berfont Poppins, soundscape audio prosedural, dan mekanisme gameplay berjalan dengan mulus tanpa hambatan (0 compilation error & gameplay flow stabil).
  </p>

  <div class="footer-note">
    <span>Laporan Teknis Proyek • Mata Kuliah AI Generative Semester 7</span>
    <span>Dokumen Dicetak Otomatis ke Format PDF (Edge Engine)</span>
  </div>

</body>
</html>
`;

fs.writeFileSync(htmlPath, htmlContent, 'utf8');
console.log('HTML report generated at:', htmlPath);

const fileUrl = pathToFileURL(htmlPath).href;

console.log('Converting HTML to PDF via Microsoft Edge Headless...');
try {
  execFileSync(edgePath, [
    '--headless',
    '--disable-gpu',
    '--no-pdf-header-footer',
    '--run-all-compositor-stages-before-draw',
    `--print-to-pdf=${pdfPath}`,
    fileUrl
  ]);

  if (fs.existsSync(pdfPath)) {
    const size = fs.statSync(pdfPath).size;
    console.log(`SUCCESS! PDF successfully created: ${pdfPath} (${size} bytes)`);
  } else {
    console.error('FAILED: PDF file was not generated.');
  }
} catch (err) {
  console.error('Error during PDF conversion:', err);
}
