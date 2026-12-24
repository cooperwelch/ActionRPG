using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntroCutsceneSeq : MonoBehaviour
{

    public CameraShake camShake;
    public ParticleSystem mastBreakParticles;
    public ParticleSystem shipParticles;
    public IntroShipMovement shipMovement;
    public SeaSerpentBossFightDirector bossDirector;

    private bool hasSerpentAppeared = false;

    private void Awake()
    {
        PlayerStats.SetArmor(3, 3);
    }

    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(DoIntroCutsceneSeq());
    }

    void Update()
    {
        // When the ship comes to a complete stop, start the serpent rise.
        if(shipMovement.speed == 0)
        {
            if (!hasSerpentAppeared) {
                hasSerpentAppeared = true;
                bossDirector.StartFight();
            }
        }
    }

    private IEnumerator DoIntroCutsceneSeq()
    {

        yield return new WaitForSeconds(3.0f);

        camShake.ShakeCamera(3.0f, 2f);

        yield return null;

    }

    public void DoSerpentBiteCameraShake()
    {
        camShake.ShakeCamera(.5f, 1.7f);
    }

    public void PlayMastBreakParticles()
    {
        mastBreakParticles.Play();
    }

    public void SlowDownShip()
    {
        StartCoroutine(shipMovement.SlowDownShip(6.0f));
        // also stop water particles here
        shipParticles.GetComponent<IntroShipMovement>().speed = 0;
        shipParticles.Stop();
    }
}
