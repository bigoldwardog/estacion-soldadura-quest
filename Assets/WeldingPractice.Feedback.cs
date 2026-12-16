using UnityEngine;
using UnityEngine.XR;

public sealed partial class WeldingPractice
{
    private AudioSource buzz, notice;
    private AudioClip sparkSound, bell, warning;
    private bool wasOn, previousMask;
    private float pulseAt;
    private TextMesh stats;

    private static AudioClip MakeSound(float frequency, float duration, bool noise = false)
    {
        const int rate = 24000;
        float[] samples = new float[(int)(duration * rate)];
        var random = new System.Random(17);
        for (int i = 0; i < samples.Length; ++i)
        {
            float phase = 2 * Mathf.PI * frequency * i / rate;
            float wave = Mathf.Sin(phase);
            samples[i] = noise ? (.4f + .2f * wave) * (float)(random.NextDouble() - .5) :
                wave * Mathf.Sin(Mathf.PI * i / samples.Length) * .32f;
        }
        AudioClip clip = AudioClip.Create("Señal " + frequency, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private Material shadowInk;
    private readonly Transform[] shadows = new Transform[6];

    private void ContactShadows()
    {
        for (int i = 0; i < shadows.Length; i++)
        {
            Transform obj = i < 4 ? plates[i].Body.transform : i == 4 ? mask : torch;
            Vector3 p = obj.position;
            bool visible = obj.gameObject.activeSelf && IsOverTable(p) && Mathf.Abs(p.y - TopY) < .17f;
            var shadow = shadows[i];
            shadow.gameObject.SetActive(visible);
            if (visible)
                shadow.SetPositionAndRotation(new Vector3(p.x,TopY+.002f,p.z),Quaternion.Euler(90,obj.eulerAngles.y,0));
        }
    }

    private void BuildSignals()
    {
        shadowInk = new Material(Resources.Load<Shader>("TallerHalo"));
        shadowInk.SetColor("_Tint",new Color(.015f,.02f,.03f,.56f));
        for (int i = 0; i < shadows.Length; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "Contacto";
            go.GetComponent<Renderer>().sharedMaterial = shadowInk;
            go.transform.SetParent(transform, false);
            shadows[i] = go.transform;
            shadows[i].localScale = i < 4 ? new Vector3(1.10f,.61f,1) : new Vector3(.38f,.42f,1);
        }
        view.gameObject.AddComponent<AudioListener>();
        buzz = tip.gameObject.AddComponent<AudioSource>();
        buzz.loop = true;
        buzz.spatialBlend = 1;
        buzz.minDistance = .5f;
        buzz.dopplerLevel = 0;
        buzz.clip = sparkSound = MakeSound(95, .4f, true);
        notice = view.gameObject.AddComponent<AudioSource>();
        bell = MakeSound(760, .16f);
        warning = MakeSound(260, .23f);
        stats = Label("", new Vector3(-.432f, 1.731f, 1.153f), .030f, Color.white);
    }

    private void Pulse(Hand hand, float strength = .35f, float duration = .10f)
    {
        if (!xr || hand == null) return;
        var device = InputDevices.GetDeviceAtXRNode(hand.Node);
        if (device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
            device.SendHapticImpulse(0, strength, duration);
    }

    private void Signals(bool on, bool completed)
    {
        ContactShadows();
        if (maskOn != previousMask) notice.PlayOneShot(maskOn ? bell : warning);
        if (on && !maskOn && (!wasOn || previousMask)) notice.PlayOneShot(warning);
        if (on != wasOn)
        {
            if (on) buzz.Play();
            else buzz.Stop();
        }
        if (completed)
        {
            notice.PlayOneShot(displayedPlate.Score.Pass(true) && unprotected == 0 ? bell : warning);
            Pulse(torchHand, .65f, .18f);
        }
        if (xr && on && Time.unscaledTime >= pulseAt)
        {
            var device = InputDevices.GetDeviceAtXRNode(torchHand == left ? XRNode.LeftHand : XRNode.RightHand);
            if (device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0, maskOn ? .18f : .45f, .075f);
            pulseAt = Time.unscaledTime + (maskOn ? .095f : .28f);
        }
        previousMask = maskOn;
        wasOn = on;
        arcDuringWindow |= on;
    }
}
