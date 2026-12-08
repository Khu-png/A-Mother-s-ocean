using System;

public readonly struct TutorialPage
{
    public TutorialPage(string message, TutorialFocusKind focus)
    {
        Message = message;
        Focus = focus;
    }

    public string Message { get; }
    public TutorialFocusKind Focus { get; }
}

// Tap-through intros shown before the first move of the level that brings a new kind of tile.
public static class GameplayIntroPages
{
    public const int MOVE_LEVEL = 1;
    public const int ROCKS_LEVEL = 2;
    public const int PIPES_LEVEL = 3;
    public const int WHIRLPOOL_LEVEL = 4;
    public const int ICE_LEVEL = 7;
    public const int CURRENT_LEVEL = 12;
    public const int TUNNEL_LEVEL = 16;
    private const string NEXT = "\n<size=55%>Tap or swipe to continue</size>";
    private const string START = "\n<size=55%>Tap or swipe to start</size>";

    public static TutorialPage[] For(int level)
    {
        switch (level)
        {
            case MOVE_LEVEL:
                return new[]
                {
                    new TutorialPage("Swipe to move your shark!" + NEXT, TutorialFocusKind.Player),
                    new TutorialPage("Find the baby shark" + NEXT, TutorialFocusKind.Target),
                    new TutorialPage("Then reach the finish line" + START, TutorialFocusKind.Finish)
                };
            case ROCKS_LEVEL:
                return new[]
                {
                    new TutorialPage("You can't pass through these rocks!" + START, TutorialFocusKind.Rock)
                };
            case PIPES_LEVEL:
                return new[]
                {
                    new TutorialPage("Pipes only let you pass one way!" + START, TutorialFocusKind.OneWay)
                };
            case WHIRLPOOL_LEVEL:
                return new[]
                {
                    new TutorialPage("Step on a whirlpool to turn every pipe!" + START, TutorialFocusKind.Whirlpool)
                };
            case ICE_LEVEL:
                return new[]
                {
                    new TutorialPage("Ice traps a baby shark!" + NEXT, TutorialFocusKind.Ice),
                    new TutorialPage("Free as many other babies as the number says to break the ice!" + START,
                        TutorialFocusKind.Ice)
                };
            case CURRENT_LEVEL:
                return new[]
                {
                    new TutorialPage("Currents carry you along!" + NEXT, TutorialFocusKind.Current),
                    new TutorialPage("Step on one and you swim on by yourself, only the way it points!" + START,
                        TutorialFocusKind.Current)
                };
            case TUNNEL_LEVEL:
                return new[]
                {
                    new TutorialPage("Swim into a dark cave..." + NEXT, TutorialFocusKind.TunnelEntrance),
                    new TutorialPage("...and come out of the glowing cave of the same colour!" + START,
                        TutorialFocusKind.TunnelExit)
                };
            default:
                return Array.Empty<TutorialPage>();
        }
    }
}
