using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class FieldWatchMessage : MonoBehaviour
{
    private const float ObjectiveDisplaySeconds = 5f;
    private const float OpeningDisplaySeconds = 10f;
    private const float StoryDisplaySeconds = 6f;

    [SerializeField] private GameObject card;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject objectiveCard;
    [SerializeField, TextArea] private string firstSample = "First sample confirmed, Ryder. Keep the canister sealed.";
    [SerializeField, TextArea] private string goliathWarning = "Goliath ahead, Ryder. Back away when it winds up to strike.";

    private readonly Queue<(string Text, float Duration)> pending = new Queue<(string, float)>();
    private string openingText;
    private bool showingOpening;
    private float secondsRemaining;
    private GameObject activeCard;

    private void Awake()
    {
        card.SetActive(false);
        activeCard = card;
        if (objectiveCard != null)
        {
            openingText = messageText.text;
            activeCard = objectiveCard;
            secondsRemaining = ObjectiveDisplaySeconds;
            objectiveCard.SetActive(true);
        }
    }

    public void ShowFirstSample()
    {
        QueueStory(firstSample, StoryDisplaySeconds);
    }

    public void ShowGoliathWarning()
    {
        QueueStory(goliathWarning, StoryDisplaySeconds);
    }

    public void QueueStory(string message, float duration)
    {
        pending.Enqueue((message, duration));
        if (showingOpening)
        {
            secondsRemaining = 0f;
            showingOpening = false;
        }
    }

    private void LateUpdate()
    {
        if (WavePause.BlocksGameplayInput)
        {
            activeCard.SetActive(false);
            return;
        }

        secondsRemaining -= Time.unscaledDeltaTime;
        if (secondsRemaining <= 0f)
        {
            activeCard.SetActive(false);
            activeCard = card;
            showingOpening = false;
            if (pending.Count > 0)
            {
                (messageText.text, secondsRemaining) = pending.Dequeue();
            }
            else if (openingText != null)
            {
                messageText.text = openingText;
                openingText = null;
                showingOpening = true;
                secondsRemaining = OpeningDisplaySeconds;
            }
        }

        activeCard.SetActive(secondsRemaining > 0f);
    }
}
