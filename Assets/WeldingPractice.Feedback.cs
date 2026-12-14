using UnityEngine;
using UnityEngine.XR;

public sealed partial class WeldingPractice
{
    private AudioSource buzz, notice;
    private AudioClip sparkSound, bell, warning;
    private bool wasOn, previousMask;
    private float pulseAt, frameTime, minimum = float.PositiveInfinity;
    private int frames;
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

    private void BuildSignals()
    {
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
        stats = Label("", new Vector3(-.54f, 1.706f, 1.166f), .020f, Color.white);
    }

    private void Signals(bool on, bool completed)
    {
        if (maskOn != previousMask) notice.PlayOneShot(maskOn ? bell : warning);
        if (on && !maskOn && (!wasOn || previousMask)) notice.PlayOneShot(warning);
        if (on != wasOn)
        {
            if (on) buzz.Play();
            else buzz.Stop();
        }
        if (completed) notice.PlayOneShot(displayedPlate.Score.Pass(true) && unprotected == 0 ? bell : warning);
        if (xr && on && Time.unscaledTime >= pulseAt)
        {
            var device = InputDevices.GetDeviceAtXRNode(torchHand == left ? XRNode.LeftHand : XRNode.RightHand);
            if (device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0, maskOn ? .18f : .45f, .075f);
            pulseAt = Time.unscaledTime + (maskOn ? .095f : .28f);
        }
        previousMask = maskOn;
        wasOn = on;
        frames++;
        frameTime += Time.unscaledDeltaTime;
        if (frameTime < 1) return;
        float fps = frames / frameTime;
        minimum = Mathf.Min(minimum, fps);
        stats.text = $"{fps:F0} FPS";
        stats.color = fps > 72 ? Mint : Amber;
        Debug.Log($"[Taller] fps={fps:F1} min={minimum:F1} arco={on} placa={displayedPlate.Name}");
        frames = 0;
        frameTime = 0;
    }
}
