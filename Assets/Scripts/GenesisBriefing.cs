using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GenesisBriefing : MonoBehaviour
{
    private enum Subject { None, ResearchFile, Doctor, Exit }

    [SerializeField] private Camera view;
    [SerializeField] private WavePause pause;
    [SerializeField] private Collider researchFile;
    [SerializeField] private Collider doctor;
    [SerializeField] private Collider exit;
    [SerializeField] private TMP_Text exitStatus;
    [SerializeField] private Renderer exitIndicator;
    [SerializeField] private Material unlockedIndicator;
    [SerializeField] private TMP_Text checklist;
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private GameObject reticle;
    [SerializeField] private GameObject briefingCard;
    [SerializeField] private TMP_Text cardTitle;
    [SerializeField] private TMP_Text cardBody;
    [SerializeField] private Button acknowledgeButton;
    [SerializeField] private ScrollRect cardScroll;
    [SerializeField] private GameObject doctorDialogueCard;
    [SerializeField] private TMP_Text doctorDialogueBody;
    [SerializeField] private Button doctorAcknowledgeButton;
    [SerializeField] private TMP_Text doctorAcknowledgeLabel;
    [SerializeField] private GameObject fieldWatchPicture;
    [SerializeField, TextArea] private string fieldWatchHandoff;
    [SerializeField] private RectTransform researchGallery;
    [SerializeField] private Sprite[] researchImages = System.Array.Empty<Sprite>();
    [SerializeField, TextArea(4, 8)] private string researchNotes;
    [SerializeField, TextArea(4, 8)] private string missionBrief;

    private FirstPersonLook look;
    private FirstPersonMovement movement;
    private Rigidbody playerBody;
    private Behaviour[] suspendedControls;
    private bool[] wasEnabled;
    private bool wasKinematic;
    private RigidbodyInterpolation bodyInterpolation;
    private Subject cardSubject;
    private GameObject activeCard;
    private int fieldWatchRevealFrame = -1;
    private bool readFile;
    private bool spokeToDoctor;
    private bool leaving;

    private bool Briefed => readFile && spokeToDoctor;

    private void Awake()
    {
        look = view.GetComponent<FirstPersonLook>();
        movement = view.GetComponentInParent<FirstPersonMovement>();
        playerBody = movement.GetComponent<Rigidbody>();
        suspendedControls = new Behaviour[] { pause, look, movement, movement.GetComponentInChildren<Crouch>(),
            movement.GetComponentInChildren<Jump>(), view.GetComponent<Zoom>() };
        wasEnabled = new bool[suspendedControls.Length];
        briefingCard.SetActive(false);
        PopulateResearchGallery();
        acknowledgeButton.onClick.AddListener(Acknowledge);
        if (doctorDialogueCard != null)
        {
            doctorDialogueCard.SetActive(false);
            doctorAcknowledgeButton.onClick.AddListener(Acknowledge);
        }
        SetPrompt(string.Empty);
        UpdateChecklist();
    }

    private void Start()
    {
        Cursor.visible = false;
    }

    private void Update()
    {
        if (cardSubject != Subject.None)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
            {
                Acknowledge();
            }
            return;
        }

        if (WavePause.BlocksGameplayInput || leaving)
        {
            SetPrompt(string.Empty);
            reticle.SetActive(false);
            return;
        }

        reticle.SetActive(true);
        if (Input.GetKeyDown(KeyCode.E))
        {
            TryInteract();
        }
    }

    private void LateUpdate()
    {
        if (cardSubject == Subject.None && !WavePause.BlocksGameplayInput && !leaving)
        {
            SetPrompt(TargetInView() switch
            {
                Subject.ResearchFile => "[E]   Read the research file",
                Subject.Doctor => readFile ? "[E]   Speak to Dr. Grey" : "Read the research file first.",
                Subject.Exit => Briefed ? "[E]   Deploy to Wave 1" : "Field exit locked. Complete the briefing.",
                _ => string.Empty
            });
        }
    }

    private Subject TargetInView()
    {
        const float reach = 3.3f;
        Ray aim = view.ViewportPointToRay(new Vector3(.5f, .5f));
        if (!Physics.Raycast(aim, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            return Subject.None;
        }

        if (hit.collider == researchFile) return Subject.ResearchFile;
        if (hit.collider == doctor) return Subject.Doctor;
        return hit.collider == exit ? Subject.Exit : Subject.None;
    }

    private void TryInteract()
    {
        Subject target = TargetInView();
        if (target == Subject.Exit && Briefed)
        {
            leaving = true;
            SceneManager.LoadScene("MainGame");
        }
        else if (target == Subject.ResearchFile || (target == Subject.Doctor && readFile))
        {
            cardSubject = target;
            OpenBriefingCard(target);
            reticle.SetActive(false);
            SetPrompt(string.Empty);
            SetControlsEnabled(false);
        }
    }

    private void OpenBriefingCard(Subject target)
    {
        if (target == Subject.Doctor && doctorDialogueCard != null)
        {
            activeCard = doctorDialogueCard;
            fieldWatchPicture.SetActive(false);
            doctorDialogueBody.text = fieldWatchHandoff;
            doctorAcknowledgeLabel.text = "Continue  [E]";
            activeCard.SetActive(true);
            EventSystem.current.SetSelectedGameObject(doctorAcknowledgeButton.gameObject);
            return;
        }

        bool isFile = target == Subject.ResearchFile;
        activeCard = briefingCard;
        cardTitle.text = isFile ? "Confidential research file" : "Dr. Edward Grey:";
        cardBody.text = isFile ? researchNotes : missionBrief;
        researchGallery.gameObject.SetActive(isFile && researchGallery.childCount > 0);
        activeCard.SetActive(true);
        Canvas.ForceUpdateCanvases();
        cardScroll.StopMovement();
        cardScroll.verticalNormalizedPosition = 1f;
        EventSystem.current.SetSelectedGameObject(acknowledgeButton.gameObject);
    }

    private void Acknowledge()
    {
        if (cardSubject == Subject.None || Time.frameCount == fieldWatchRevealFrame)
        {
            return;
        }

        if (cardSubject == Subject.Doctor && activeCard == doctorDialogueCard && !fieldWatchPicture.activeSelf)
        {
            // Enter can also submit the selected button in this frame.
            fieldWatchRevealFrame = Time.frameCount;
            fieldWatchPicture.SetActive(true);
            doctorDialogueBody.text = missionBrief;
            doctorAcknowledgeLabel.text = "Done  [E]";
            return;
        }

        readFile |= cardSubject == Subject.ResearchFile;
        spokeToDoctor |= cardSubject == Subject.Doctor;
        cardSubject = Subject.None;
        activeCard.SetActive(false);
        activeCard = null;
        EventSystem.current.SetSelectedGameObject(null);
        SetControlsEnabled(true);
        UpdateChecklist();
    }

    private void SetControlsEnabled(bool enabled)
    {
        if (enabled)
        {
            playerBody.isKinematic = wasKinematic;
            playerBody.interpolation = bodyInterpolation;
        }
        else
        {
            wasKinematic = playerBody.isKinematic;
            bodyInterpolation = playerBody.interpolation;
            if (!wasKinematic)
            {
                playerBody.velocity = Vector3.zero;
                playerBody.angularVelocity = Vector3.zero;
            }
            playerBody.interpolation = RigidbodyInterpolation.None;
            playerBody.isKinematic = true;
        }

        for (int i = 0; i < suspendedControls.Length; i++)
        {
            Behaviour control = suspendedControls[i];
            if (control == null) continue;
            if (!enabled) wasEnabled[i] = control.enabled;
            control.enabled = enabled && wasEnabled[i];
        }

        look.DiscardLookInput();
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }

    private void PopulateResearchGallery()
    {
        foreach (Sprite sprite in researchImages)
        {
            if (sprite == null) continue;

            var entry = new GameObject(sprite.name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            entry.layer = researchGallery.gameObject.layer;
            entry.transform.SetParent(researchGallery, false);
            Image image = entry.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            entry.GetComponent<LayoutElement>().preferredHeight = 340f;
        }
    }

    private void SetPrompt(string value)
    {
        prompt.text = value;
        promptPanel.SetActive(value.Length > 0);
    }

    private void UpdateChecklist()
    {
        if (Briefed)
        {
            checklist.text = "<color=#79E5C5>BRIEFING COMPLETE</color>\nFollow the floor stripe to the field exit.";
            exitStatus.text = "READY FOR DEPLOYMENT";
            exitStatus.color = new Color(.49f, .91f, .78f);
            exitIndicator.sharedMaterial = unlockedIndicator;
            return;
        }

        checklist.text = readFile
            ? "<color=#79E5C5>DONE</color>   Research file\nSpeak to Dr. Grey at the right station"
            : "Read the research file at the left desk";
    }
}
