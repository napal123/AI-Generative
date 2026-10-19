using UnityEngine;

/// <summary>
/// Antarmuka standar untuk semua objek atau karakter yang dapat diinteraksi oleh pemain.
/// Mengizinkan custom prompt, aksi khusus, dan ikon kustom di atas pemain.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Menentukan apakah objek/karakter saat ini siap menerima interaksi dari pemain.
    /// </summary>
    bool CanInteract();

    /// <summary>
    /// Eksekusi interaksi ketika pemain menekan tombol [E] / tombol aksi.
    /// </summary>
    void Interact();

    /// <summary>
    /// Teks label aksi kontekstual (misal: "Bicara", "Periksa Koper", "Ambil Gunting", "Pindah Gerbong").
    /// </summary>
    string GetActionPrompt();

    /// <summary>
    /// Ikon sprite kustom untuk ditampilkan di atas kepala pemain (null untuk menggunakan ikon default badge [E]).
    /// </summary>
    Sprite GetCustomPromptIcon();
}
