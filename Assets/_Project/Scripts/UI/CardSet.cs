using UnityEngine;
using TMPro;
public class CardSet : MonoBehaviour
{
    public GameObject Bar;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI tagText;
    public TextMeshProUGUI descText;

    public void Set( string nameT, string desc)
    {
        nameText.text = nameT;
        descText.text = desc;
    }
}
