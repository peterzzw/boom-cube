using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillBu : MonoBehaviour
{
    public int index;
    public SkillManager selector;

    public void OnClick()
    {
        selector.useSkill();
    }
    public void OnPointerEnter(){
        selector.SetSelected(index);
    }
}
