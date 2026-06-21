using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class GuideTest : MonoBehaviour
{
    public GuideHighlight guide;

    void Start()
    {
        // guide.SwitchTarget();
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Y))
        {
            guide.SwitchTarget();
        }
    }
}