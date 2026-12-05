using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RescueExtraction : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private Transform helicopter;
    [SerializeField] private Transform mainRotor;
    [SerializeField] private Transform tailRotor;
    [SerializeField] private Transform approachStart;
    [SerializeField] private Transform approachTurn;
    [SerializeField] private Transform hoverPoint;
    [SerializeField] private Transform cameraStart;
    [SerializeField] private Transform cameraEnd;
    [SerializeField] private TMP_Text caption;

    private const float GreySeconds = 4f;
    private const float SceneSeconds = 8f;
    private float startedAt;
    private bool ryderResponded;
    private bool leaving;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        startedAt = Time.unscaledTime;
        caption.text = "<b>Dr. Grey:</b>  Widowmayer is down. The rescue team is at the extraction point.";
        FrameShot(0f);
    }

    private void Update()
    {
        if (leaving) return;

        float elapsed = Time.unscaledTime - startedAt;
        FrameShot(elapsed);
        if (!ryderResponded && elapsed >= GreySeconds)
        {
            ryderResponded = true;
            caption.text = "<b>Ryder:</b>  Copy, Dr. Grey. I have the DNA samples.";
        }

        if (elapsed >= SceneSeconds)
        {
            leaving = true;
            SceneManager.LoadScene("CureEpilogue");
        }
    }

    private void FrameShot(float elapsed)
    {
        float path = Mathf.SmoothStep(0f, 1f, elapsed / 7f);
        Vector3 entry = Vector3.Lerp(approachStart.position, approachTurn.position, path);
        Vector3 exit = Vector3.Lerp(approachTurn.position, hoverPoint.position, path);
        Vector3 position = Vector3.Lerp(entry, exit, path);
        position.y += Mathf.Sin(elapsed * 2.2f) * 0.08f;
        helicopter.SetPositionAndRotation(position, Quaternion.Slerp(approachStart.rotation, hoverPoint.rotation, path));
        mainRotor.localRotation = Quaternion.Euler(0f, elapsed * 1050f, 0f);
        tailRotor.localRotation = Quaternion.Euler(elapsed * 1550f, 0f, 0f);

        float shot = elapsed / SceneSeconds;
        view.transform.position = Vector3.Lerp(cameraStart.position, cameraEnd.position, shot);
        view.transform.LookAt(Vector3.Lerp(hoverPoint.position, position, 0.72f));
    }
}
