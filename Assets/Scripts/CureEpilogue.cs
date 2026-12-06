using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CureEpilogue : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private Transform intakeStart;
    [SerializeField] private Transform intakeEnd;
    [SerializeField] private Transform trialStart;
    [SerializeField] private Transform trialEnd;
    [SerializeField] private GameObject greyRig;
    [SerializeField] private GameObject assistantRig;
    [SerializeField] private AnimationClip greyReach;
    [SerializeField] private AnimationClip assistantReach;
    [SerializeField] private GameObject trialLighting;
    [SerializeField] private TMP_Text monitor;
    [SerializeField] private TMP_Text captionTitle;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button skipButton;
    private const float IntakeMoveSeconds = 5.5f;
    private const float ReassuranceSeconds = 6f;
    private const float FindingsSeconds = 9f;
    private const float RestSeconds = 6f;
    private const float TrialMoveSeconds = 7f;
    private const string Reassurance = "Ryder! I honestly thought we were going to lose you back there. I'm glad you made it out alive.";
    private const string Findings = "At least you managed to recover some DNA samples. These findings could be more important than we initially thought. Those mutated specimens are something we've never encountered before.";
    private const string Rest = "We'll need to investigate this further. For now, get some rest. You've done enough.";
    private float startedAt;
    private int debriefLine;
    private bool trialStarted;
    private bool leaving;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        startedAt = Time.time;
        continueButton.gameObject.SetActive(false);
        continueButton.onClick.AddListener(ShowResults);
        skipButton.onClick.AddListener(ShowResults);
        trialLighting.SetActive(false);
        captionTitle.text = "Back at Genesis";
        ShowDebriefLine(Reassurance);
        FrameShot(intakeStart, intakeEnd, 0f);
    }

    private void Update()
    {
        if (leaving || WavePause.BlocksGameplayInput) return;

        float elapsed = Time.time - startedAt;
        const float restStartsAt = ReassuranceSeconds + FindingsSeconds;
        const float trialStartsAt = restStartsAt + RestSeconds;
        if (elapsed < trialStartsAt)
        {
            FrameShot(intakeStart, intakeEnd, elapsed / IntakeMoveSeconds);
            if (elapsed >= restStartsAt && debriefLine < 2)
            {
                debriefLine = 2;
                ShowDebriefLine(Rest);
            }
            else if (elapsed >= ReassuranceSeconds && debriefLine == 0)
            {
                debriefLine = 1;
                ShowDebriefLine(Findings);
            }
            return;
        }

        if (!trialStarted)
        {
            trialStarted = true;
            trialLighting.SetActive(true);
            monitor.text = "TRIAL ACTIVE";
            captionTitle.text = "The first cure trial";
            ShowDebriefLine("Ryder got us the samples we needed. Let's start the first trial.");
        }

        float trialElapsed = elapsed - trialStartsAt;
        FrameShot(trialStart, trialEnd, trialElapsed / TrialMoveSeconds);
        greyReach.SampleAnimation(greyRig, Mathf.Min(trialElapsed, greyReach.length));
        assistantReach.SampleAnimation(assistantRig, Mathf.Min(trialElapsed, assistantReach.length));
        if (trialElapsed >= TrialMoveSeconds)
        {
            continueButton.gameObject.SetActive(true);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                ShowResults();
            }
        }
    }

    private void ShowDebriefLine(string line)
    {
        caption.text = "<b>Dr. Grey:</b>  " + line;
    }

    private void FrameShot(Transform start, Transform end, float progress)
    {
        float ease = Mathf.SmoothStep(0f, 1f, progress);
        view.transform.SetPositionAndRotation(
            Vector3.Lerp(start.position, end.position, ease),
            Quaternion.Slerp(start.rotation, end.rotation, ease));
    }

    private void ShowResults()
    {
        if (leaving || WavePause.BlocksGameplayInput)
        {
            return;
        }

        leaving = true;
        SceneManager.LoadScene("Winner");
    }
}
