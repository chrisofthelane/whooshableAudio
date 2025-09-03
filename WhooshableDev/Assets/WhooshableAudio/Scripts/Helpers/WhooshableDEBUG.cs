using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WhooshableAudio;

public class WhooshableDEBUG : MonoBehaviour
{
    public Whooshable whooshable;
    
    public WhooshableSoundBank bankA;
    public WhooshableSoundBank bankB;

    public bool loadA;
    public bool loadB;

    public bool disableWhooshing;
    public bool enableWhooshing;
    
    private void Update()
    {
        if (loadA)
        {
            loadA = false;
            whooshable.LoadWhooshableSoundBank(bankA);
        }

        if (loadB)
        {
            loadB = false;
            whooshable.LoadWhooshableSoundBank(bankB);
        }

        if (disableWhooshing)
        {
            disableWhooshing = false;
            whooshable.WhooshingAllowed(false);
        }

        if (enableWhooshing)
        {
            enableWhooshing = false;
            whooshable.WhooshingAllowed(true);
        }
        
        
    }
}
