using System.Collections;
using Game.Core;
using Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Pergamino de una sala secreta: con E enseña un hechizo exclusivo (o da EXP si ya se tenía).</summary>
public class SpellScroll : MonoBehaviour
{
    [SerializeField] private ElementData spell;
    [Tooltip("EXP que da si el hechizo ya estaba aprendido")]
    [SerializeField] private int experienceIfKnown = 60;
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private float bobHeight = 0.12f;

    private Vector3 basePosition;
    private bool playerInRange;
    private bool taken;

    private void Start()
    {
        basePosition = transform.position;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    private void Update()
    {
        if (taken) return;

        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * bobHeight);

        if (playerInRange && !PlayerControlLock.IsLocked && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Read();
        }
    }

    private void Read()
    {
        taken = true;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
        GameAudio.Play("scroll_read", 1f, 0f);
        Fx.Burst(transform.position, new Color(1f, 0.6f, 0.15f), 20, 4f, 0.16f, 0.8f);

        if (spell != null && GameState.UnlockSpell(spell.elementType))
        {
            PlayerHUD.Notify($"¡Aprendiste {spell.elementName}! Elegilo con la tecla {(int)spell.elementType + 1}");
        }
        else
        {
            GameState.AddExperience(experienceIfKnown);
            GameState.Save();
            PlayerHUD.Notify($"Ya conocías este hechizo: +{experienceIfKnown} EXP");
        }

        StartCoroutine(Vanish());
    }

    private IEnumerator Vanish()
    {
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float p = t / 0.5f;
            transform.localScale = Vector3.one * (1f + p);
            if (sprite != null) sprite.color = new Color(1f, 1f, 1f, 1f - p);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        playerInRange = true;
        if (interactionPrompt != null) interactionPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }
}
