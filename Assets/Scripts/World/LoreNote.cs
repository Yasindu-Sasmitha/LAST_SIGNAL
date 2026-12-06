using UnityEngine;
using TMPro;

// A survivor's note. Needs a trigger collider. Press F to read.
[RequireComponent(typeof(Collider))]
public class LoreNote : MonoBehaviour
{
    [SerializeField] private GameObject notePanel;
    [SerializeField] private TMP_Text noteText;
    [SerializeField] private GameObject hint;
    [TextArea(4, 10)]
    [SerializeField] private string content;

    private bool inRange;
    private bool open;

    private void Start()
    {
        if (notePanel != null) notePanel.SetActive(false);
        if (hint != null) hint.SetActive(false);
    }

    private void Update()
    {
        if (inRange && Time.timeScale > 0f && Input.GetKeyDown(KeyCode.F))
            Show(!open);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        inRange = true;
        if (hint != null) hint.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.isTrigger || other.GetComponentInParent<PlayerController>() == null)
            return;

        inRange = false;
        if (hint != null) hint.SetActive(false);
        if (open) Show(false);
    }

    private void Show(bool value)
    {
        open = value;
        if (value && noteText != null) noteText.text = content;
        if (notePanel != null) notePanel.SetActive(value);
    }
}
