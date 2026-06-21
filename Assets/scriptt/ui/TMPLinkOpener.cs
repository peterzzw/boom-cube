using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class TMPLinkOpener :
    MonoBehaviour,
    IPointerClickHandler
{
    public TMP_Text text;

    public void OnPointerClick(PointerEventData eventData)
    {
        int linkIndex =
            TMP_TextUtilities.FindIntersectingLink(
                text,
                Input.mousePosition,
                null
            );

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo =
                text.textInfo.linkInfo[linkIndex];

            string linkID =
                linkInfo.GetLinkID();

            if (linkID == "steam")
            {
                Application.OpenURL(
                    "https://store.steampowered.com/app/3687010/Boom_Cube?utm_source=demo"
                );
            }
        }
    }
}