using TMPro;
using UnityEngine;

// The "something went wrong" screen. It has its own canvas above everything else, the loading
// cover included, so it shows even when the rest of the UI is stuck. The ErrorHandler owns it.
public sealed class ErrorScreen : MonoBehaviour
{
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private TMP_Text copyLabel;

    public bool IsOpen => gameObject.activeSelf;

    public void Open(string code)
    {
        codeText.text = $"Error code {code}";
        copyLabel.text = "COPY DETAILS";
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void OnClickContinue()
    {
        SoundManager.Ins.PlayButtonSound();
        ErrorHandler.Ins.Continue();
    }

    public void OnClickMainMenu()
    {
        SoundManager.Ins.PlayButtonSound();
        ErrorHandler.Ins.ReturnToMenu();
    }

    public void OnClickCopy()
    {
        SoundManager.Ins.PlayButtonSound();
        ErrorHandler.Ins.CopyDetails();
        copyLabel.text = "COPIED!";
    }
}
