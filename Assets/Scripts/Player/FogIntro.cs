using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FogIntro : MonoBehaviour
{

    public Light2D _fogLight;
    public float animTime;
    public float fogLightProgress;

    void Start()
    {
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        fogLightProgress += Time.deltaTime * 1/animTime;
        _fogLight.intensity = Mathf.Lerp(0f, 0.1f, fogLightProgress);
    }
}
