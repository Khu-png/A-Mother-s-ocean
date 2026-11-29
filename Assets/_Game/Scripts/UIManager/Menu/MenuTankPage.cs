using UnityEngine;

// Joins the tank page to the rest of the menu: collected coins fly to the header's coin bar.
public sealed class MenuTankPage : MonoBehaviour
{
    [SerializeField] private TankView view;
    [SerializeField] private RectTransform coinTarget;
    [SerializeField] private Mainmenu menu;

    void Awake()
    {
        view.Connect(coinTarget, menu.ShowCoins);
    }
}
