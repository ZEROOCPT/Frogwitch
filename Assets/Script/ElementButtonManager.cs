using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class ElementButtonManager : MonoBehaviour
{
    [Header("Buttons")]
    public Button fireButton;
    public Button waterButton;
    public Button airButton;
    public Button woodButton;
    public Button lightningButton;

    [Header("Player Reference")]
    public PlayerController player;

    [Header("Cooldown Settings")]
    public float buttonCooldown = 0.5f; // detik cooldown tiap tombol

    [Header("Sound Effect")]
    public AudioSource audioSource;   // AudioSource component
    public AudioClip buttonSFX;       // Sound effect for button click

    private List<CombinedEnemyController> activeEnemies = new List<CombinedEnemyController>();

    void Start()
    {
        // Assign button click events
        fireButton.onClick.AddListener(() => OnButtonClick(fireButton, "Fire"));
        waterButton.onClick.AddListener(() => OnButtonClick(waterButton, "Water"));
        airButton.onClick.AddListener(() => OnButtonClick(airButton, "Air"));
        woodButton.onClick.AddListener(() => OnButtonClick(woodButton, "Wood"));
        lightningButton.onClick.AddListener(() => OnButtonClick(lightningButton, "Lightning"));
    }

    void Update()
    {
        // Update active enemy list every frame
        activeEnemies.Clear();
        foreach (CombinedEnemyController e in FindObjectsOfType<CombinedEnemyController>())
            activeEnemies.Add(e);
    }

    void OnButtonClick(Button button, string element)
    {
        // Play the button sound effect
        if (audioSource != null && buttonSFX != null)
            audioSource.PlayOneShot(buttonSFX);

        // Send input to all active enemies
        foreach (CombinedEnemyController enemy in activeEnemies)
        {
            enemy.CheckInput(element);
        }

        // Trigger player elemental frame
        if (player != null)
            player.PlayElementFrame(element);

        // Start cooldown coroutine
        StartCoroutine(ButtonCooldown(button));
    }

    IEnumerator ButtonCooldown(Button button)
    {
        button.interactable = false;            // Disable button
        yield return new WaitForSeconds(buttonCooldown);
        button.interactable = true;             // Enable button
    }
}
