using TMPro;
using UnityEngine;

// Shown once every level is beaten: after the last win is claimed, and whenever Play is
// pressed with nothing left to play. More levels arrive with a later update.
public sealed class AllClear : UICanvas
{
    [SerializeField] private TMP_Text levelCountText;
    [SerializeField] private AllClearShow show;

    public override void Open()
    {
        base.Open();
        // Above the win screen or the menu, whichever it was opened from.
        transform.SetAsLastSibling();
        levelCountText.text = $"ALL {LevelManager.Ins.LevelCount} LEVELS COMPLETE";
        show.Play();
    }

    public override void BackKey()
    {
        OnClickMainMenu();
    }

    // From the menu the screen only has to close; after the last level the menu is loaded.
    public void OnClickMainMenu()
    {
        SoundManager.Ins.PlayButtonSound();
        if (GameManager.IsState(GameState.MainMenu)) CloseDirectly();
        else GameManager.Ins.OnInit();
    }
}
