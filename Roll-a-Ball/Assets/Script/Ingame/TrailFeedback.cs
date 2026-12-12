using Roll_a_Ball.OutGame;
using UnityEngine;

public sealed class TrailFeedback : MonoBehaviour
{
    [SerializeField] private AudioSource chime;
    [SerializeField] private AudioClip pickup;
    [SerializeField] private AudioClip bonus;
    private GameManager manager;
    private int previousAmount;
    private float lastPickup;
    private int streak;

    private void OnEnable()
    {
        manager = GameManager.instance;
        if (manager == null)
        {
            return;
        }

        previousAmount = manager.CollectedCoins;
        lastPickup = -10f;
        manager.CollectedCoinsChanged += PlayChime;
    }

    private void OnDisable()
    {
        if (manager != null)
        {
            manager.CollectedCoinsChanged -= PlayChime;
        }
    }

    private void PlayChime()
    {
        int amount = manager.CollectedCoins - previousAmount;
        previousAmount = manager.CollectedCoins;
        streak = Time.time - lastPickup < 2.35f ? Mathf.Min(3, streak + 1) : 0;
        lastPickup = Time.time;
        chime.pitch = amount >= 50 ? 1f : Mathf.Pow(2f, streak * 2f / 12f);
        chime.PlayOneShot(amount >= 50 ? bonus : pickup, GameSettings.SeVolume);
        if (manager.HasFullCollection)
        {
            StartCoroutine(CompleteChord());
        }
    }

    private System.Collections.IEnumerator CompleteChord()
    {
        yield return new WaitForSeconds(.18f);
        chime.pitch = 1.26f;
        chime.PlayOneShot(pickup, GameSettings.SeVolume * .68f);
        yield return new WaitForSeconds(.16f);
        chime.pitch = 1.5f;
        chime.PlayOneShot(bonus, GameSettings.SeVolume * .72f);
    }
}
