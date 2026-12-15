using UnityEngine;

[RequireComponent(typeof(Light))]
public class Headlamp : MonoBehaviour
{
    [Header("Glavni snop (blizu, sirok)")]
    [SerializeField] private float range = 25f;
    [SerializeField] private float spotAngle = 80f;
    [SerializeField] private float innerSpotAngle = 40f;
    [SerializeField] private float intensity = 80f;
    [SerializeField] private Color color = new Color(1f, 0.95f, 0.8f);
    [SerializeField] private float downTilt = 5f;
    [SerializeField] private LightShadows shadows = LightShadows.Soft;

    //[Header("Dalekometni snop (daleko, uzak, jak)")]
    //[SerializeField] private bool useFocusLight = true;
    //[SerializeField] private float focusRange = 80f;
    //[SerializeField] private float focusAngle = 20f;
    //[SerializeField] private float focusInnerAngle = 8f;
    //[SerializeField] private float focusIntensity = 400f;

    [Header("Fill svetlo oko igraca (point)")]
    [SerializeField] private bool useFillLight = true;
    [SerializeField] private float fillRange = 10f;
    [SerializeField] private float fillIntensity = 6f;

    [Header("Kontrole")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    [SerializeField] private bool startsOn = true;

    private Light lamp;
    private Light focusLight;
    private Light fillLight;

    private void Awake()
    {
        lamp = GetComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.range = range;
        lamp.spotAngle = spotAngle;
        lamp.innerSpotAngle = innerSpotAngle;
        lamp.intensity = intensity;
        lamp.color = color;
        lamp.shadows = shadows;

        transform.localRotation = Quaternion.Euler(downTilt, 0f, 0f);

        //if (useFocusLight)
        //{
        //    GameObject focusObject = new GameObject("HeadlampFocus");
        //    focusObject.transform.SetParent(transform, false);
        //    focusObject.transform.localPosition = Vector3.zero;
        //    focusObject.transform.localRotation = Quaternion.identity;

        //    focusLight = focusObject.AddComponent<Light>();
        //    focusLight.type = LightType.Spot;
        //    focusLight.range = focusRange;
        //    focusLight.spotAngle = focusAngle;
        //    focusLight.innerSpotAngle = focusInnerAngle;
        //    focusLight.intensity = focusIntensity;
        //    focusLight.color = color;
        //    focusLight.shadows = LightShadows.None;
        //}

        if (useFillLight)
        {
            GameObject fillObject = new GameObject("HeadlampFill");
            fillObject.transform.SetParent(transform, false);
            fillObject.transform.localPosition = Vector3.zero;

            fillLight = fillObject.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = fillRange;
            fillLight.intensity = fillIntensity;
            fillLight.color = color;
            fillLight.shadows = LightShadows.None;
        }

        SetLampState(startsOn);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            SetLampState(!lamp.enabled);
        }
    }

    private void SetLampState(bool on)
    {
        lamp.enabled = on;

        //if (focusLight != null)
        //{
        //    focusLight.enabled = on;
        //}
        if (fillLight != null)
        {
            fillLight.enabled = on;
        }
    }
}