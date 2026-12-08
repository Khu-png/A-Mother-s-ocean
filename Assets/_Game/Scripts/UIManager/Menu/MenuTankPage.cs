using UnityEngine;

// Joins the tank page to the rest of the menu: collecting coins updates the header's coin bar.
public sealed class MenuTankPage : MonoBehaviour
{
    [SerializeField] private TankView view;
    [SerializeField] private Mainmenu menu;

    void Awake()
    {
        view.Connect(menu.ShowCoins);
    }
}
