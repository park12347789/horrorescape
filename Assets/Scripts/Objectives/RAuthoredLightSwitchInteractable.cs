using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RAuthoredLightSwitchInteractable : PlayerInteractable2D
{
    [SerializeField] private GameObject[] linkedLightObjects = Array.Empty<GameObject>();
    [SerializeField] private bool startsOn = true;

    private bool isOn;

    public bool IsOn => isOn;

    private void Awake()
    {
        ResetToInitialState();
    }

    public override void Interact(WasdPlayerController playerController)
    {
        SetLightsOn(!isOn);
    }

    public override string GetInteractionPrompt(WasdPlayerController playerController)
    {
        return isOn ? "E Turn Lights Off" : "E Turn Lights On";
    }

    public void ResetToInitialState()
    {
        SetLightsOn(startsOn);
    }

    private void SetLightsOn(bool lightsOn)
    {
        isOn = lightsOn;

        for (int index = 0; index < linkedLightObjects.Length; index++)
        {
            GameObject linkedLightObject = linkedLightObjects[index];

            if (linkedLightObject != null && linkedLightObject != gameObject)
            {
                linkedLightObject.SetActive(lightsOn);
            }
        }
    }
}
