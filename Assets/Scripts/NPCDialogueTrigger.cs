using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Komponen Modular Universal untuk memicu dialog pada NPC mana pun!
/// Cukup pasang script ini ke NPC mana saja (NPC 1, NPC 2, Kondektur, dll.),
/// isi nama dan kalimat dialog di Inspector, dan pemain bisa langsung berinteraksi dengan tombol [E]!
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NPCDialogueTrigger : MonoBehaviour
{
    [Header("Identitas Pembicara")]
    [Tooltip("Nama yang tampil di plat nama dialog (misal: 'Pelayan Kereta', 'Bapak Penumpang', dll.)")]
    [SerializeField] private string speakerName = "Bapak Penumpang";

    [Tooltip("Gambar/Foto portrait karakter di sebelah kiri kotak dialog")]
    [SerializeField] private Sprite characterPortrait;

    [Tooltip("Gambar item di awan pikiran karakter (opsional)")]
    [SerializeField] private Sprite thoughtItemSprite;

    [Header("Isi Percakapan")]
    [TextArea(2, 5)]
    [Tooltip("Rentetan kalimat dialog yang akan diucapkan oleh karakter ini")]
    [SerializeField] private string[] dialogueSentences = new string[]
    {
        "Halo, Mas. Sedang mencari sesuatu di kereta ini?",
        "Perjalanan masih cukup panjang, santai saja dulu."
    };

    [Header("Pengaturan Interaksi")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool requireButtonPress = true;

    [Tooltip("Petunjuk visual tombol melayang di atas kepala NPC (misal: '[E] Bicara')")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.4f, 0f);

    [Header("Event Tambahan (Opsional)")]
    [Tooltip("Aksi yang dipanggil tepat setelah seluruh dialog selesai dibaca")]
    public UnityEvent onDialogueCompleted;

    private bool isPlayerNearby = false;

    private void Awake()
    {
        // Pastikan Collider2D menjadi sensor trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        // Jika portrait belum diisi di Inspector, otomatis ambil dari SpriteRenderer NPC ini
        if (characterPortrait == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                characterPortrait = sr.sprite;
            }
        }

        // Buat prompt teks melayang otomatis jika belum ada
        EnsureInteractionPrompt();
    }

    private void Update()
    {
        if (!isPlayerNearby) return;

        // Cegah interaksi jika pop-up lain atau dialog sedang terbuka
        if (NPCDialogueUI.IsOpen || ItemPopupUI.IsOpen || SuitcaseLockUI.IsOpen) return;

        if (requireButtonPress && Input.GetKeyDown(interactKey))
        {
            TriggerDialogue();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = true;
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }

            if (!requireButtonPress)
            {
                TriggerDialogue();
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isPlayerNearby = false;
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Membuka UI Dialog modular dengan data dari komponen ini
    /// </summary>
    public void TriggerDialogue()
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        // Ambil portrait fallback jika masih null
        Sprite portrait = characterPortrait;
        if (portrait == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) portrait = sr.sprite;
        }

        // Panggil Dialog System Modular
        NPCDialogueUI.Show(
            speakerName,
            dialogueSentences,
            portrait,
            thoughtItemSprite,
            () =>
            {
                onDialogueCompleted?.Invoke();
                if (isPlayerNearby && interactionPrompt != null)
                {
                    interactionPrompt.SetActive(true);
                }
            }
        );
    }

    /// <summary>
    /// Ubah isi kalimat dialog secara dinamis dari skrip lain
    /// </summary>
    public void SetDialogueLines(string[] newSentences)
    {
        this.dialogueSentences = newSentences;
    }

    public void SetSpeaker(string name, Sprite portrait = null)
    {
        this.speakerName = name;
        if (portrait != null) this.characterPortrait = portrait;
    }

    private void EnsureInteractionPrompt()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
            return;
        }

        Transform existingPrompt = transform.Find("Prompt_Bicara");
        if (existingPrompt != null)
        {
            interactionPrompt = existingPrompt.gameObject;
            interactionPrompt.SetActive(false);
            return;
        }

        // Buat objek teks 3D World Space sederhana di atas kepala
        GameObject pObj = new GameObject("Prompt_Bicara");
        pObj.transform.SetParent(transform, false);
        pObj.transform.localPosition = promptOffset;

        TextMeshPro tmp = pObj.AddComponent<TextMeshPro>();
        tmp.text = "[E] Bicara";
        tmp.fontSize = 3.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.9f, 0.35f, 1f); // Kuning keemasan

        MeshRenderer mr = pObj.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 15;

        interactionPrompt = pObj;
        interactionPrompt.SetActive(false);
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || col.GetComponent<PlayerController2D>() != null;
    }
}
