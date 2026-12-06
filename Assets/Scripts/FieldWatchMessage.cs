using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class FieldWatchMessage : MonoBehaviour
{
    [Serializable]
    private struct SampleMessage
    {
        [Min(1)] public int sampleCount;
        [TextArea] public string text;
    }

    [SerializeField] private GameObject card;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject objectiveCard;
    [SerializeField, TextArea] private string[] openingMessages = Array.Empty<string>();
    [SerializeField] private SampleMessage[] sampleMessages = Array.Empty<SampleMessage>();

    private readonly Queue<string> pending = new Queue<string>();
    private float secondsRemaining;

    public bool HasPendingMessages => secondsRemaining > 0f || pending.Count > 0;

    private void Awake()
    {
        card.SetActive(false);
        if (objectiveCard != null) objectiveCard.SetActive(false);

        foreach (string message in openingMessages)
        {
            pending.Enqueue(message);
        }
    }

    public void ShowSampleMilestone(int sampleCount)
    {
        foreach (SampleMessage message in sampleMessages)
        {
            if (message.sampleCount == sampleCount)
            {
                pending.Enqueue(message.text);
            }
        }
    }

    public void ShowImmediately(string message)
    {
        messageText.text = message;
        secondsRemaining = Mathf.Max(5f, message.Length / 22f);
    }

    private void LateUpdate()
    {
        if (WavePause.BlocksGameplayInput)
        {
            card.SetActive(false);
            return;
        }

        secondsRemaining = Mathf.Max(0f, secondsRemaining - Time.unscaledDeltaTime);
        if (secondsRemaining <= 0f && pending.Count > 0)
        {
            ShowImmediately(pending.Dequeue());
        }

        card.SetActive(secondsRemaining > 0f);
    }
}
